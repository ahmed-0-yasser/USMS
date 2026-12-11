using Microsoft.EntityFrameworkCore;
using USMS.Core.Common;
using USMS.Core.DTOs.Notifications;
using USMS.Core.Interfaces;
using USMS.Infrastructure.Persistence;

namespace USMS.Infrastructure.Services
{
    /// <summary>
    /// Lets a user read their own notifications and mark them as read. A user can never reach
    /// another user's notifications because every query is filtered by the authenticated user id (FR-052).
    /// </summary>
    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _db;

        /// <summary>Creates the service.</summary>
        /// <param name="db">The application database context.</param>
        public NotificationService(ApplicationDbContext db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<IEnumerable<NotificationDto>> GetMyNotificationsAsync(string userId)
        {
            return await _db.Notifications.AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new NotificationDto
                {
                    Id = n.Id,
                    Title = n.Title,
                    Message = n.Message,
                    Type = n.Type,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt
                })
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<Result> MarkReadAsync(string userId, int notificationId)
        {
            var notification = await _db.Notifications
                .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);
            if (notification == null)
                return Result.Fail(ErrorKind.NotFound, "Notification not found.");

            notification.IsRead = true;
            await _db.SaveChangesAsync();
            return Result.Ok();
        }

        /// <inheritdoc />
        public async Task<Result> MarkAllReadAsync(string userId)
        {
            var unread = await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
            foreach (var n in unread)
                n.IsRead = true;
            await _db.SaveChangesAsync();
            return Result.Ok();
        }
    }
}
