using System.ComponentModel.DataAnnotations;

namespace USMS.Core.DTOs.Appointments;

/// <summary>
/// Data transfer object for creating a new appointment time slot.
/// </summary>
public class CreateAppointmentSlotDto
{
    /// <summary>Gets or sets the identifier of the service that offers this slot.</summary>
    [Required]
    public int ServiceId { get; set; }

    /// <summary>Gets or sets the UTC start date and time of the slot.</summary>
    [Required]
    public DateTime StartTime { get; set; }

    /// <summary>Gets or sets the UTC end date and time of the slot.</summary>
    [Required]
    public DateTime EndTime { get; set; }

    /// <summary>Gets or sets the maximum booking capacity for this slot (defaults to 10).</summary>
    [Range(1, 500, ErrorMessage = "Capacity must be at least 1.")]
    public int Capacity { get; set; } = 10;
}
