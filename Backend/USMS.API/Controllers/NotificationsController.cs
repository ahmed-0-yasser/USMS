using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using USMS.Core.Interfaces;

namespace USMS.API.Controllers
{
    /// <summary>
    /// In-app notifications of the signed-in user (SRS section 4.7).
    /// </summary>
    [Route("api/notifications")]
    [Authorize]
    public class NotificationsController : ApiControllerBase
    {
        private readonly INotificationService _notifications;

        /// <summary>Creates the controller.</summary>
        /// <param name="notifications">The notification service.</param>
        public NotificationsController(INotificationService notifications)
        {
            _notifications = notifications;
        }

        /// <summary>Lists the signed-in user's notifications, newest first.</summary>
        [HttpGet("my")]
        public async Task<IActionResult> GetMine() =>
            Ok(await _notifications.GetMyNotificationsAsync(CurrentUserId!));

        /// <summary>Marks one notification as read.</summary>
        /// <param name="id">The notification id.</param>
        [HttpPut("{id:int}/read")]
        public async Task<IActionResult> MarkRead(int id) =>
            ToResponse(await _notifications.MarkReadAsync(CurrentUserId!, id));

        /// <summary>Marks all notifications as read.</summary>
        [HttpPut("read-all")]
        public async Task<IActionResult> MarkAllRead() =>
            ToResponse(await _notifications.MarkAllReadAsync(CurrentUserId!));
    }
}
