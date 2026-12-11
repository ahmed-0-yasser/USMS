using USMS.Core.Entities;

namespace USMS.Infrastructure.Services
{
    /// <summary>
    /// Builds notification records so every service creates them in the same way (FR-049, FR-050).
    /// </summary>
    internal static class NotificationFactory
    {
        /// <summary>Creates an unread notification addressed to a user.</summary>
        public static Notification Create(string userId, string title, string message, string type) =>
            new Notification
            {
                UserId = userId,
                Title = title,
                Message = message,
                Type = type,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
    }
}
