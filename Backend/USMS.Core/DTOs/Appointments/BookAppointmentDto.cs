using System.ComponentModel.DataAnnotations;

namespace USMS.Core.DTOs.Appointments;

/// <summary>
/// Data transfer object for booking an appointment slot by a student.
/// </summary>
public class BookAppointmentDto
{
    /// <summary>Gets or sets the identifier of the appointment slot to book.</summary>
    [Required]
    public int AppointmentSlotId { get; set; }
}
