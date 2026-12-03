using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using USMS.Core.Constants;
using USMS.Core.DTOs.Appointments;
using USMS.Core.Interfaces;

namespace USMS.API.Controllers;

/// <summary>
/// Handles HTTP endpoints for viewing appointment slots, booking, cancelling, and staff check-in operations.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppointmentsController"/> class.
    /// </summary>
    /// <param name="appointmentService">The appointment management service.</param>
    public AppointmentsController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    /// <summary>
    /// Retrieves upcoming available appointment slots, optionally filtered by service ID.
    /// </summary>
    /// <param name="serviceId">Optional service identifier filter.</param>
    /// <returns>A list of available appointment time slots.</returns>
    [HttpGet("slots")]
    [AllowAnonymous]
    public async Task<IActionResult> GetAvailableSlots([FromQuery] int? serviceId)
    {
        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId);
        return Ok(result.Data);
    }

    /// <summary>
    /// Creates a new appointment time slot for a service (Admin or Manager only).
    /// </summary>
    /// <param name="dto">The appointment slot creation details.</param>
    /// <returns>The newly created appointment slot.</returns>
    [HttpPost("slots")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> CreateSlot([FromBody] CreateAppointmentSlotDto dto)
    {
        var result = await _appointmentService.CreateSlotAsync(dto);
        if (!result.Success)
        {
            return StatusCode(result.StatusCode, new { message = result.Message });
        }

        return StatusCode(201, result.Data);
    }

    /// <summary>
    /// Books an appointment slot for the currently authenticated student.
    /// </summary>
    /// <param name="dto">The booking request containing the target slot ID.</param>
    /// <returns>The created appointment details.</returns>
    [HttpPost]
    [Authorize(Roles = AppRoles.Student)]
    public async Task<IActionResult> BookAppointment([FromBody] BookAppointmentDto dto)
    {
        var result = await _appointmentService.BookAppointmentAsync(dto);
        if (!result.Success)
        {
            return StatusCode(result.StatusCode, new { message = result.Message });
        }

        return CreatedAtAction(nameof(GetAppointmentById), new { id = result.Data!.Id }, result.Data);
    }

    /// <summary>
    /// Retrieves all appointments booked by the currently authenticated student.
    /// </summary>
    /// <returns>A list of the student's appointments.</returns>
    [HttpGet("my")]
    [Authorize(Roles = AppRoles.Student)]
    public async Task<IActionResult> GetMyAppointments()
    {
        var result = await _appointmentService.GetMyAppointmentsAsync();
        if (!result.Success)
        {
            return StatusCode(result.StatusCode, new { message = result.Message });
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Retrieves details of a specific appointment by its identifier.
    /// </summary>
    /// <param name="id">The appointment identifier.</param>
    /// <returns>The requested appointment details.</returns>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetAppointmentById(int id)
    {
        var result = await _appointmentService.GetAppointmentByIdAsync(id);
        if (!result.Success)
        {
            return StatusCode(result.StatusCode, new { message = result.Message });
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Cancels a pending appointment if requested at least 6 hours prior to the start time.
    /// </summary>
    /// <param name="id">The appointment identifier.</param>
    /// <returns>The updated cancelled appointment details.</returns>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = AppRoles.Student)]
    public async Task<IActionResult> CancelAppointment(int id)
    {
        var result = await _appointmentService.CancelAppointmentAsync(id);
        if (!result.Success)
        {
            return StatusCode(result.StatusCode, new { message = result.Message });
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Retrieves appointments within the authenticated staff member's department scope.
    /// </summary>
    /// <param name="serviceId">Optional service identifier filter.</param>
    /// <param name="status">Optional status filter (Pending, CheckedIn, NoShow, Cancelled).</param>
    /// <returns>A list of matching appointments.</returns>
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager},{AppRoles.Employee}")]
    public async Task<IActionResult> GetDepartmentAppointments([FromQuery] int? serviceId, [FromQuery] string? status)
    {
        var result = await _appointmentService.GetDepartmentAppointmentsAsync(serviceId, status);
        if (!result.Success)
        {
            return StatusCode(result.StatusCode, new { message = result.Message });
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Marks a pending appointment as CheckedIn when the student arrives.
    /// </summary>
    /// <param name="id">The appointment identifier.</param>
    /// <returns>The updated appointment details.</returns>
    [HttpPatch("{id:int}/check-in")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager},{AppRoles.Employee}")]
    public async Task<IActionResult> CheckIn(int id)
    {
        var result = await _appointmentService.CheckInAppointmentAsync(id);
        if (!result.Success)
        {
            return StatusCode(result.StatusCode, new { message = result.Message });
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Marks a pending appointment as NoShow if the student fails to attend.
    /// </summary>
    /// <param name="id">The appointment identifier.</param>
    /// <returns>The updated appointment details.</returns>
    [HttpPatch("{id:int}/no-show")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager},{AppRoles.Employee}")]
    public async Task<IActionResult> MarkNoShow(int id)
    {
        var result = await _appointmentService.MarkNoShowAsync(id);
        if (!result.Success)
        {
            return StatusCode(result.StatusCode, new { message = result.Message });
        }

        return Ok(result.Data);
    }
}
