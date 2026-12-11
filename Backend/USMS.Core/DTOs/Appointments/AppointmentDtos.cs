using System.ComponentModel.DataAnnotations;

namespace USMS.Core.DTOs.Appointments
{
    /// <summary>A time slot with its remaining capacity.</summary>
    public class SlotDto
    {
        /// <summary>The slot identifier.</summary>
        public int Id { get; set; }
        /// <summary>The service the slot belongs to.</summary>
        public int ServiceId { get; set; }
        /// <summary>The service name.</summary>
        public string ServiceName { get; set; } = string.Empty;
        /// <summary>Start of the slot (UTC).</summary>
        public DateTime StartTime { get; set; }
        /// <summary>End of the slot (UTC).</summary>
        public DateTime EndTime { get; set; }
        /// <summary>Maximum number of bookings.</summary>
        public int Capacity { get; set; }
        /// <summary>Active (non-cancelled) bookings.</summary>
        public int BookedCount { get; set; }
        /// <summary>Capacity minus active bookings.</summary>
        public int Remaining { get; set; }
    }

    /// <summary>Data used by an Admin to create a time slot.</summary>
    public class CreateSlotDto
    {
        /// <summary>The service the slot belongs to.</summary>
        [Range(1, int.MaxValue)]
        public int ServiceId { get; set; }
        /// <summary>Start of the slot (UTC).</summary>
        public DateTime StartTime { get; set; }
        /// <summary>End of the slot (UTC).</summary>
        public DateTime EndTime { get; set; }
        /// <summary>Maximum bookings. Defaults to 10 (FR-032).</summary>
        [Range(1, 1000)]
        public int Capacity { get; set; } = 10;
    }

    /// <summary>Data used by an Admin to change slot capacity (FR-032).</summary>
    public class UpdateSlotCapacityDto
    {
        /// <summary>The new capacity.</summary>
        [Range(1, 1000)]
        public int Capacity { get; set; }
    }

    /// <summary>Data used by a student to book a slot.</summary>
    public class BookAppointmentDto
    {
        /// <summary>The slot to book.</summary>
        [Range(1, int.MaxValue)]
        public int SlotId { get; set; }
    }

    /// <summary>An appointment as returned by the API.</summary>
    public class AppointmentDto
    {
        /// <summary>The appointment identifier.</summary>
        public int Id { get; set; }
        /// <summary>The booked slot.</summary>
        public int SlotId { get; set; }
        /// <summary>The service identifier.</summary>
        public int ServiceId { get; set; }
        /// <summary>The service name.</summary>
        public string ServiceName { get; set; } = string.Empty;
        /// <summary>The student's name.</summary>
        public string StudentName { get; set; } = string.Empty;
        /// <summary>Start of the appointment (UTC).</summary>
        public DateTime StartTime { get; set; }
        /// <summary>End of the appointment (UTC).</summary>
        public DateTime EndTime { get; set; }
        /// <summary>Booked, CheckedIn, Completed, Cancelled or NoShow.</summary>
        public string Status { get; set; } = string.Empty;
        /// <summary>When the booking was made (UTC).</summary>
        public DateTime BookedAt { get; set; }
    }
}
