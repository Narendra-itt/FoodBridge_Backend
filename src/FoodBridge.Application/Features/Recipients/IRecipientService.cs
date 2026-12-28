namespace FoodBridge.Application.Features.Recipients;

public interface IRecipientService
{
    Task<RecipientProfileDto> CreateProfileAsync(Guid userId, CreateRecipientProfileRequest request, CancellationToken cancellationToken = default);
    Task<RecipientProfileDto> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<RecipientProfileDto> UpdateMyProfileAsync(Guid userId, UpdateRecipientProfileRequest request, CancellationToken cancellationToken = default);
}
