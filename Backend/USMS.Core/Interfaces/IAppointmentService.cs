using USMS.Core.Common;
using USMS.Core.DTOs.Appointments;

namespace USMS.Core.Interfaces
{
    /// <summary>
    /// Appointment slots, booking, cancellation and attendance (SRS section 4.5).
    /// </summary>
    public interface IAppointmentService
    {
        /// <summary>Lists future slots with free capacity for services that support appointments (FR-030).</summary>
        Task<IEnumerable<SlotDto>> GetAvailableSlotsAsync(int? serviceId);

        /// <summary>Creates a slot (Admin).</summary>
        Task<Result<SlotDto>> CreateSlotAsync(CreateSlotDto dto);

        /// <summary>Changes the capacity of a slot (Admin, FR-032).</summary>
        Task<Result<SlotDto>> UpdateCapacityAsync(int slotId, int capacity);

        /// <summary>Books a slot for a student, enforcing capacity and duplicate rules (FR-033, FR-040, FR-041).</summary>
        Task<Result<AppointmentDto>> BookAsync(int studentId, int slotId);

        /// <summary>Lists the student's own appointments.</summary>
        Task<IEnumerable<AppointmentDto>> GetMyAppointmentsAsync(int studentId);

        /// <summary>Cancels the student's appointment if at least six hours remain (FR-037).</summary>
        Task<Result<AppointmentDto>> CancelAsync(int studentId, int appointmentId);

        /// <summary>Lists appointments of services owned by a department.</summary>
        Task<IEnumerable<AppointmentDto>> GetDepartmentAppointmentsAsync(int departmentId);

        /// <summary>Records attendance (Employee, FR-039).</summary>
        Task<Result<AppointmentDto>> CheckInAsync(int departmentId, int appointmentId);

        /// <summary>Marks a no-show after the appointment window ended (Employee, FR-039).</summary>
        Task<Result<AppointmentDto>> MarkNoShowAsync(int departmentId, int appointmentId);

        /// <summary>Marks a checked-in appointment as completed (Employee).</summary>
        Task<Result<AppointmentDto>> CompleteAsync(int departmentId, int appointmentId);
    }
}
