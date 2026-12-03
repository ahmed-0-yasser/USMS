namespace USMS.Core.DTOs.Appointments;

/// <summary>
/// Represents detailed information about a booked student appointment.
/// </summary>
public class AppointmentResponseDto
{
    /// <summary>Gets or sets the unique appointment identifier.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the booked slot identifier.</summary>
    public int AppointmentSlotId { get; set; }

    /// <summary>Gets or sets the service identifier.</summary>
    public int ServiceId { get; set; }

    /// <summary>Gets or sets the name of the booked service.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Gets or sets the department name responsible for the service.</summary>
    public string DepartmentName { get; set; } = string.Empty;

    /// <summary>Gets or sets the student identifier.</summary>
    public int StudentId { get; set; }

    /// <summary>Gets or sets the student's full name.</summary>
    public string StudentName { get; set; } = string.Empty;

    /// <summary>Gets or sets the student's university number.</summary>
    public string StudentNumber { get; set; } = string.Empty;

    /// <summary>Gets or sets the slot UTC start time.</summary>
    public DateTime StartTime { get; set; }

    /// <summary>Gets or sets the slot UTC end time.</summary>
    public DateTime EndTime { get; set; }

    /// <summary>Gets or sets the UTC timestamp when the booking was created.</summary>
    public DateTime BookedAt { get; set; }

    /// <summary>Gets or sets the current status of the appointment (Pending, CheckedIn, NoShow, Cancelled).</summary>
    public string Status { get; set; } = string.Empty;
}
