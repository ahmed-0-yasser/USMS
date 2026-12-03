using USMS.Core.DTOs.Appointments;

namespace USMS.Core.Interfaces;

/// <summary>
/// Defines business operations for managing appointment time slots and student bookings.
/// </summary>
public interface IAppointmentService
{
    /// <summary>
    /// Retrieves upcoming available appointment slots, optionally filtered by service.
    /// </summary>
    /// <param name="serviceId">Optional service identifier filter.</param>
    /// <returns>A tuple containing operation result, HTTP status code, message, and list of available slots.</returns>
    Task<(bool Success, int StatusCode, string Message, List<AppointmentSlotDto> Data)> GetAvailableSlotsAsync(int? serviceId = null);

    /// <summary>
    /// Creates a new appointment time slot for an active appointment-enabled service.
    /// </summary>
    /// <param name="dto">The slot creation payload.</param>
    /// <returns>A tuple containing operation result, HTTP status code, message, and the created slot details.</returns>
    Task<(bool Success, int StatusCode, string Message, AppointmentSlotDto? Data)> CreateSlotAsync(CreateAppointmentSlotDto dto);

    /// <summary>
    /// Books an appointment slot for the currently authenticated student while enforcing capacity and double-booking rules.
    /// </summary>
    /// <param name="dto">The booking request payload.</param>
    /// <returns>A tuple containing operation result, HTTP status code, message, and the booked appointment details.</returns>
    Task<(bool Success, int StatusCode, string Message, AppointmentResponseDto? Data)> BookAppointmentAsync(BookAppointmentDto dto);

    /// <summary>
    /// Retrieves all appointments belonging to the currently authenticated student.
    /// </summary>
    /// <returns>A tuple containing operation result, HTTP status code, message, and the student's appointments.</returns>
    Task<(bool Success, int StatusCode, string Message, List<AppointmentResponseDto> Data)> GetMyAppointmentsAsync();

    /// <summary>
    /// Retrieves details of a specific appointment if the current user owns it or belongs to the authorized department.
    /// </summary>
    /// <param name="id">The appointment identifier.</param>
    /// <returns>A tuple containing operation result, HTTP status code, message, and the appointment details.</returns>
    Task<(bool Success, int StatusCode, string Message, AppointmentResponseDto? Data)> GetAppointmentByIdAsync(int id);

    /// <summary>
    /// Cancels a pending student appointment if requested at least 6 hours before the slot start time.
    /// </summary>
    /// <param name="id">The appointment identifier.</param>
    /// <returns>A tuple containing operation result, HTTP status code, message, and updated appointment details.</returns>
    Task<(bool Success, int StatusCode, string Message, AppointmentResponseDto? Data)> CancelAppointmentAsync(int id);

    /// <summary>
    /// Retrieves appointments within the authorized employee/manager department scope (or all appointments for Admin).
    /// </summary>
    /// <param name="serviceId">Optional service identifier filter.</param>
    /// <param name="status">Optional appointment status filter.</param>
    /// <returns>A tuple containing operation result, HTTP status code, message, and matching appointments.</returns>
    Task<(bool Success, int StatusCode, string Message, List<AppointmentResponseDto> Data)> GetDepartmentAppointmentsAsync(int? serviceId = null, string? status = null);

    /// <summary>
    /// Marks a pending appointment as CheckedIn by an authorized staff member.
    /// </summary>
    /// <param name="id">The appointment identifier.</param>
    /// <returns>A tuple containing operation result, HTTP status code, message, and updated appointment details.</returns>
    Task<(bool Success, int StatusCode, string Message, AppointmentResponseDto? Data)> CheckInAppointmentAsync(int id);

    /// <summary>
    /// Marks a pending appointment as NoShow by an authorized staff member.
    /// </summary>
    /// <param name="id">The appointment identifier.</param>
    /// <returns>A tuple containing operation result, HTTP status code, message, and updated appointment details.</returns>
    Task<(bool Success, int StatusCode, string Message, AppointmentResponseDto? Data)> MarkNoShowAsync(int id);
}
