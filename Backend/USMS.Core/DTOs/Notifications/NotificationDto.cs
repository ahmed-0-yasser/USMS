namespace USMS.Core.DTOs.Notifications
{
    /// <summary>An in-app notification (FR-050).</summary>
    public class NotificationDto
    {
        /// <summary>The notification identifier.</summary>
        public int Id { get; set; }
        /// <summary>A short title.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>The message text.</summary>
        public string Message { get; set; } = string.Empty;
        /// <summary>Request, Appointment, Complaint or General.</summary>
        public string Type { get; set; } = string.Empty;
        /// <summary>Whether the user has read it.</summary>
        public bool IsRead { get; set; }
        /// <summary>Creation time (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }
}
