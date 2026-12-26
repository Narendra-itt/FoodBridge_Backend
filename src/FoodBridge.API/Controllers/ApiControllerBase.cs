using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces;
using FoodBridge.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    private readonly ICurrentUserService _currentUserService;

    protected ApiControllerBase(ICurrentUserService currentUserService)
    {
        _currentUserService = currentUserService;
    }

    protected Guid CurrentUserId =>
        _currentUserService.UserId ?? throw new UnauthorizedException("User identity is missing.");

    protected UserRole CurrentUserRole =>
        _currentUserService.Role ?? throw new UnauthorizedException("User role claim is missing.");
}
