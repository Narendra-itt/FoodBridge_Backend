using System.Security.Cryptography;
using System.Text;
using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Authentication;

public sealed class AuthService : IAuthService
{
    private const int RefreshTokenLifetimeDays = 7;
    private const int OtpLifetimeMinutes = 10;

    private readonly IUserRepository _userRepository;
    private readonly IDonorRepository _donorRepository;
    private readonly IRecipientRepository _recipientRepository;
    private readonly ILocationRepository _locationRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly INotificationService _notificationService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailOtpRepository? _emailOtpRepository;
    private readonly IEmailService? _emailService;

    public AuthService(
        IUserRepository userRepository,
        IDonorRepository donorRepository,
        IRecipientRepository recipientRepository,
        ILocationRepository locationRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        INotificationService notificationService,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork,
        IEmailOtpRepository? emailOtpRepository = null,
        IEmailService? emailService = null)
    {
        _userRepository = userRepository;
        _donorRepository = donorRepository;
        _recipientRepository = recipientRepository;
        _locationRepository = locationRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _notificationService = notificationService;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
        _emailOtpRepository = emailOtpRepository;
        _emailService = emailService;
    }

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRegistration(request);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _userRepository.EmailExistsAsync(normalizedEmail, cancellationToken))
            throw new ConflictException($"An account with email '{normalizedEmail}' already exists.");

        var utcNow = _dateTimeProvider.UtcNow;
        if (_emailOtpRepository is not null)
        {
            var verified = await _emailOtpRepository.HasVerifiedOtpAsync(
                normalizedEmail,
                "Registration",
                utcNow.AddMinutes(-30),
                cancellationToken);
            if (!verified)
                throw new ValidationException("Email address must be verified with an OTP before registration.");
        }
        var userId = Guid.NewGuid();
        var passwordHash = _passwordHasher.Hash(request.Password);

        var user = new User(
            userId,
            request.Name,
            normalizedEmail,
            passwordHash,
            request.Role,
            AccountStatus.PendingVerification,
            utcNow);

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _userRepository.AddAsync(user, ct);
            await CreateRoleProfileAsync(userId, request, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            userId,
            NotificationType.AccountVerification,
            "Registration successful. Your account is pending administrator verification."),
            cancellationToken);

        return new RegisterResponse(user.UserId, user.Email, user.Role, user.AccountStatus);
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            throw new ValidationException("Email and password are required.");

        var user = await _userRepository.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), cancellationToken);
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

        EnsureAccountCanAuthenticate(user);

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            throw new ValidationException("Refresh token is required.");

        var tokenHash = _jwtTokenGenerator.HashRefreshToken(request.RefreshToken);
        var storedToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);
        var utcNow = _dateTimeProvider.UtcNow;

        if (storedToken is null || !storedToken.IsActive(utcNow))
            throw new UnauthorizedException("Invalid or expired refresh token.");

        var user = await _userRepository.GetByIdAsync(storedToken.UserId, cancellationToken)
            ?? throw new UnauthorizedException("User account no longer exists.");

        EnsureAccountCanAuthenticate(user);

        storedToken.Revoke(utcNow);
        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task LogoutAsync(
        Guid userId,
        LogoutRequest? request,
        CancellationToken cancellationToken = default)
    {
        var utcNow = _dateTimeProvider.UtcNow;

        if (!string.IsNullOrWhiteSpace(request?.RefreshToken))
        {
            var tokenHash = _jwtTokenGenerator.HashRefreshToken(request.RefreshToken);
            var storedToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);
            if (storedToken is not null && storedToken.UserId == userId)
                storedToken.Revoke(utcNow);
        }
        else
        {
            var activeTokens = await _refreshTokenRepository.GetActiveByUserIdAsync(userId, utcNow, cancellationToken);
            foreach (var token in activeTokens)
                token.Revoke(utcNow);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task CreateRoleProfileAsync(
        Guid userId,
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Role == UserRole.Donor)
        {
            var donor = new Donor(Guid.NewGuid(), userId, request.OrganizationOrBusinessName);
            await _donorRepository.AddAsync(donor, cancellationToken);
            await AddOptionalLocationAsync(LocationOwnerType.Donor, donor.DonorId, request, cancellationToken);
            return;
        }

        if (request.Role == UserRole.RecipientOrganization)
        {
            var recipient = new RecipientOrganization(
                Guid.NewGuid(),
                userId,
                request.OrganizationOrBusinessName,
                request.Capacity!.Value,
                request.ServiceRadiusKm!.Value,
                request.CollectionCapability ?? "SelfPickup");

            await _recipientRepository.AddAsync(recipient, cancellationToken);
            await AddOptionalLocationAsync(LocationOwnerType.RecipientOrganization, recipient.RecipientId, request, cancellationToken);
        }
    }

    private async Task AddOptionalLocationAsync(
        LocationOwnerType ownerType,
        Guid ownerId,
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Address) || !request.Latitude.HasValue || !request.Longitude.HasValue)
            return;

        var location = new Location(
            Guid.NewGuid(),
            ownerType,
            ownerId,
            request.Address,
            request.Latitude.Value,
            request.Longitude.Value);

        await _locationRepository.AddAsync(location, cancellationToken);
    }

    private async Task<AuthResponse> IssueTokensAsync(User user, CancellationToken cancellationToken)
    {
        var utcNow = _dateTimeProvider.UtcNow;
        var (accessToken, expiresAt) = _jwtTokenGenerator.GenerateAccessToken(user);
        var rawRefreshToken = _jwtTokenGenerator.GenerateRefreshToken();
        var refreshTokenHash = _jwtTokenGenerator.HashRefreshToken(rawRefreshToken);

        var refreshToken = new RefreshToken(
            Guid.NewGuid(),
            user.UserId,
            refreshTokenHash,
            utcNow.AddDays(RefreshTokenLifetimeDays),
            utcNow);

        await _refreshTokenRepository.AddAsync(refreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            user.UserId,
            user.Name,
            user.Email,
            user.Role,
            user.AccountStatus,
            accessToken,
            expiresAt,
            rawRefreshToken);
    }

    private static void EnsureAccountCanAuthenticate(User user)
    {
        if (user.AccountStatus == AccountStatus.Suspended)
            throw new ForbiddenException("Your account is suspended. Please contact support.");
        if (user.AccountStatus == AccountStatus.Rejected)
            throw new ForbiddenException("Your account verification was rejected.");
    }

    private static void ValidateRegistration(RegisterRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Name))
            errors["Name"] = ["Name is required."];
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
            errors["Email"] = ["A valid email address is required."];
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            errors["Password"] = ["Password must be at least 8 characters long."];
        if (request.Role is not (UserRole.Donor or UserRole.RecipientOrganization))
            errors["Role"] = ["Self-registration is allowed only for Donor or RecipientOrganization roles."];
        if (string.IsNullOrWhiteSpace(request.OrganizationOrBusinessName))
            errors["OrganizationOrBusinessName"] = ["Business or organization name is required."];

        if (request.Role == UserRole.RecipientOrganization)
        {
            if (!request.Capacity.HasValue || request.Capacity.Value <= 0)
                errors["Capacity"] = ["Capacity must be greater than zero for recipient organizations."];
            if (!request.ServiceRadiusKm.HasValue || request.ServiceRadiusKm.Value <= 0)
                errors["ServiceRadiusKm"] = ["Service radius (km) must be greater than zero."];
        }

        if (errors.Count > 0)
            throw new ValidationException(errors);
    }

    public async Task<SendOtpResponse> SendOtpAsync(
        SendOtpRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
            throw new ValidationException("A valid email address is required.");

        if (_emailOtpRepository is null)
            throw new InvalidOperationException("Email OTP repository is not configured.");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var purpose = string.IsNullOrWhiteSpace(request.Purpose) ? "Registration" : request.Purpose.Trim();
        var utcNow = _dateTimeProvider.UtcNow;
        var expiresAt = utcNow.AddMinutes(OtpLifetimeMinutes);

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var codeHash = HashOtp(code);

        var otp = new EmailOtp(
            Guid.NewGuid(),
            normalizedEmail,
            codeHash,
            purpose,
            expiresAt,
            utcNow);

        await _emailOtpRepository.AddAsync(otp, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var emailDispatched = false;
        if (_emailService is not null)
        {
            var html = $"""
                <div style="font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;border:1px solid #e2e8f0;border-radius:12px;overflow:hidden;">
                  <div style="background:#1b4d3e;color:#ffffff;padding:18px 24px;">
                    <h2 style="margin:0;font-size:18px;">FoodBridge Email Verification</h2>
                  </div>
                  <div style="padding:24px;background:#ffffff;color:#0f172a;">
                    <p style="margin:0 0 12px;">Use the verification code below to verify your email address:</p>
                    <div style="font-size:28px;font-weight:700;letter-spacing:6px;color:#1b4d3e;background:#ecfdf5;border:1px solid #a7f3d0;padding:14px 20px;border-radius:10px;display:inline-block;margin:8px 0 16px;">
                      {code}
                    </div>
                    <p style="margin:0;font-size:13px;color:#64748b;">This code expires in {OtpLifetimeMinutes} minutes.</p>
                  </div>
                </div>
                """;
            emailDispatched = await _emailService.SendEmailAsync(
                new EmailDispatchRequest(normalizedEmail, normalizedEmail, "FoodBridge — Your Verification OTP Code", html),
                cancellationToken);
        }

        return new SendOtpResponse(normalizedEmail, expiresAt, emailDispatched);
    }

    public async Task<VerifyOtpResponse> VerifyOtpAsync(
        VerifyOtpRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
            throw new ValidationException("A valid email address is required.");
        if (string.IsNullOrWhiteSpace(request.Code))
            throw new ValidationException("Verification code is required.");

        if (_emailOtpRepository is null)
            throw new InvalidOperationException("Email OTP repository is not configured.");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var purpose = string.IsNullOrWhiteSpace(request.Purpose) ? "Registration" : request.Purpose.Trim();
        var utcNow = _dateTimeProvider.UtcNow;

        var otp = await _emailOtpRepository.GetLatestValidAsync(normalizedEmail, purpose, utcNow, cancellationToken);
        if (otp is null || !otp.IsValid(utcNow) || !string.Equals(otp.CodeHash, HashOtp(request.Code.Trim()), StringComparison.Ordinal))
            throw new ValidationException("Invalid or expired verification code.");

        otp.MarkUsed();
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new VerifyOtpResponse(true, "Email verified successfully.");
    }

    private static string HashOtp(string code)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(code));
        return Convert.ToHexString(bytes);
    }
}
