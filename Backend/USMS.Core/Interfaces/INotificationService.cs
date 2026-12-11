using USMS.Core.Common;
using USMS.Core.DTOs.Notifications;

namespace USMS.Core.Interfaces
{
    /// <summary>
    /// Reading in-app notifications (SRS section 4.7). Notifications are created by the services
    /// that own the related events.
    /// </summary>
    public interface INotificationService
    {
        /// <summary>Lists the user's own notifications, newest first (FR-051).</summary>
        Task<IEnumerable<NotificationDto>> GetMyNotificationsAsync(string userId);

        /// <summary>Marks one of the user's notifications as read (FR-051, FR-052).</summary>
        Task<Result> MarkReadAsync(string userId, int notificationId);

        /// <summary>Marks all of the user's notifications as read.</summary>
        Task<Result> MarkAllReadAsync(string userId);
    }
}
