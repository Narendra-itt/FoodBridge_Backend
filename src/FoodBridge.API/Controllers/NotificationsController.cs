using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Notifications;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize]
[Route("api/notifications")]
public sealed class NotificationsController : ApiControllerBase
{
    private readonly INotificationQueryService _notificationQueryService;

    public NotificationsController(
        INotificationQueryService notificationQueryService,
        ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _notificationQueryService = notificationQueryService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<NotificationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine([FromQuery] PagedRequest paging, CancellationToken cancellationToken)
    {
        var result = await _notificationQueryService.GetMyNotificationsAsync(CurrentUserId, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<NotificationDto>>.Ok(result));
    }

    [HttpPost("{notificationId:guid}/read")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAsRead(Guid notificationId, CancellationToken cancellationToken)
    {
        await _notificationQueryService.MarkAsReadAsync(CurrentUserId, notificationId, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Notification marked as read."));
    }
}
