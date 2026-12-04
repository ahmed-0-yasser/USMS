namespace USMS.Core.DTOs.Appointments;

/// <summary>
/// Represents an available appointment time slot with remaining capacity details.
/// </summary>
public class AppointmentSlotDto
{
    /// <summary>Gets or sets the unique slot identifier.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the associated service identifier.</summary>
    public int ServiceId { get; set; }

    /// <summary>Gets or sets the name of the associated service.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Gets or sets the UTC start time of the slot.</summary>
    public DateTime StartTime { get; set; }

    /// <summary>Gets or sets the UTC end time of the slot.</summary>
    public DateTime EndTime { get; set; }

    /// <summary>Gets or sets the maximum capacity of the slot.</summary>
    public int Capacity { get; set; }

    /// <summary>Gets or sets the number of currently active bookings in this slot.</summary>
    public int BookedCount { get; set; }

    /// <summary>Gets or sets the number of remaining available spots.</summary>
    public int AvailableSpots { get; set; }
}
