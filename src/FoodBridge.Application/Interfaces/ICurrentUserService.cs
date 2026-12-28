using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Interfaces;

/// <summary>
/// Provides identity information for the currently authenticated HTTP request user.
/// </summary>
public interface ICurrentUserService
{
    Guid? UserId { get; }
    UserRole? Role { get; }
    bool IsAuthenticated { get; }
}
