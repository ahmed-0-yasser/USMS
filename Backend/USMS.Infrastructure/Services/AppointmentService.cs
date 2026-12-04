using Microsoft.EntityFrameworkCore;
using USMS.Core.Constants;
using USMS.Core.DTOs.Appointments;
using USMS.Core.Entities;
using USMS.Core.Interfaces;
using USMS.Infrastructure.Persistence;

namespace USMS.Infrastructure.Services;

/// <summary>
/// Implements appointment slot management, student booking, cancellation cutoffs, and staff check-in workflows.
/// </summary>
public class AppointmentService : IAppointmentService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppointmentService"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="currentUserService">Service providing authenticated user claims.</param>
    public AppointmentService(ApplicationDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    /// <inheritdoc />
    public async Task<(bool Success, int StatusCode, string Message, List<AppointmentSlotDto> Data)> GetAvailableSlotsAsync(int? serviceId = null)
    {
        var now = DateTime.UtcNow;

        var query = _context.AppointmentSlots
            .AsNoTracking()
            .Include(s => s.Service)
            .Include(s => s.Appointments)
            .Where(s => s.StartTime > now && s.Service.IsActive && s.Service.SupportsAppointments);

        if (serviceId.HasValue)
        {
            query = query.Where(s => s.ServiceId == serviceId.Value);
        }

        var slots = await query
            .OrderBy(s => s.StartTime)
            .Select(s => new AppointmentSlotDto
            {
                Id = s.Id,
                ServiceId = s.ServiceId,
                ServiceName = s.Service.Name,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                Capacity = s.Capacity,
                BookedCount = s.Appointments.Count(a => a.Status != "Cancelled"),
                AvailableSpots = s.Capacity - s.Appointments.Count(a => a.Status != "Cancelled")
            })
            .ToListAsync();

        return (true, 200, "Available slots retrieved successfully.", slots);
    }

    /// <inheritdoc />
    public async Task<(bool Success, int StatusCode, string Message, AppointmentSlotDto? Data)> CreateSlotAsync(CreateAppointmentSlotDto dto)
    {
        if (dto.StartTime <= DateTime.UtcNow)
        {
            return (false, 400, "Slot start time must be in the future.", null);
        }

        if (dto.EndTime <= dto.StartTime)
        {
            return (false, 400, "Slot end time must be after start time.", null);
        }

        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == dto.ServiceId);

        if (service == null)
        {
            return (false, 404, "Service not found.", null);
        }

        if (!service.IsActive)
        {
            return (false, 400, "Cannot create appointment slots for an inactive service.", null);
        }

        if (!service.SupportsAppointments)
        {
            return (false, 400, "This service does not support appointments.", null);
        }

        var duplicateExists = await _context.AppointmentSlots
            .AnyAsync(s => s.ServiceId == dto.ServiceId
                        && s.StartTime == dto.StartTime
                        && s.EndTime == dto.EndTime);

        if (duplicateExists)
        {
            return (false, 400, "An identical appointment slot already exists for this service.", null);
        }

        var slot = new AppointmentSlot
        {
            ServiceId = dto.ServiceId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Capacity = dto.Capacity
        };

        _context.AppointmentSlots.Add(slot);
        await _context.SaveChangesAsync();

        var resultDto = new AppointmentSlotDto
        {
            Id = slot.Id,
            ServiceId = slot.ServiceId,
            ServiceName = service.Name,
            StartTime = slot.StartTime,
            EndTime = slot.EndTime,
            Capacity = slot.Capacity,
            BookedCount = 0,
            AvailableSpots = slot.Capacity
        };

        return (true, 201, "Appointment slot created successfully.", resultDto);
    }

    /// <inheritdoc />
    public async Task<(bool Success, int StatusCode, string Message, AppointmentResponseDto? Data)> BookAppointmentAsync(BookAppointmentDto dto)
    {
        var userId = _currentUserService.UserId;
        if (string.IsNullOrEmpty(userId))
        {
            return (false, 401, "User is not authenticated.", null);
        }

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.UserId == userId);

        if (student == null)
        {
            return (false, 403, "Only registered students can book appointments.", null);
        }

        var slot = await _context.AppointmentSlots
            .Include(s => s.Service)
                .ThenInclude(srv => srv.Department)
            .Include(s => s.Appointments)
            .FirstOrDefaultAsync(s => s.Id == dto.AppointmentSlotId);

        if (slot == null)
        {
            return (false, 404, "Appointment slot not found.", null);
        }

        if (!slot.Service.IsActive || !slot.Service.SupportsAppointments)
        {
            return (false, 400, "This service is currently unavailable for appointments.", null);
        }

        if (slot.StartTime <= DateTime.UtcNow)
        {
            return (false, 400, "Cannot book an appointment slot in the past.", null);
        }

        // 1. Prevent duplicate booking in the same slot
        var alreadyBookedSameSlot = slot.Appointments
            .Any(a => a.StudentId == student.Id && a.Status != "Cancelled");

        if (alreadyBookedSameSlot)
        {
            return (false, 400, "You have already booked this appointment slot.", null);
        }

        // 2. Prevent overlapping active appointments for the same service
        var hasOverlappingSameService = await _context.Appointments
            .Include(a => a.AppointmentSlot)
            .AnyAsync(a => a.StudentId == student.Id
                        && a.Status != "Cancelled"
                        && a.AppointmentSlot.ServiceId == slot.ServiceId
                        && a.AppointmentSlot.StartTime < slot.EndTime
                        && a.AppointmentSlot.EndTime > slot.StartTime);

        if (hasOverlappingSameService)
        {
            return (false, 400, "You already have an overlapping appointment for this service.", null);
        }

        // 3. Enforce slot capacity
        var activeBookingsCount = slot.Appointments.Count(a => a.Status != "Cancelled");
        if (activeBookingsCount >= slot.Capacity)
        {
            return (false, 400, "This appointment slot has reached its maximum capacity.", null);
        }

        var appointment = new Appointment
        {
            AppointmentSlotId = slot.Id,
            StudentId = student.Id,
            BookedAt = DateTime.UtcNow,
            Status = "Pending"
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var response = MapToResponseDto(appointment, slot, student);
        return (true, 201, "Appointment booked successfully.", response);
    }

    /// <inheritdoc />
    public async Task<(bool Success, int StatusCode, string Message, List<AppointmentResponseDto> Data)> GetMyAppointmentsAsync()
    {
        var userId = _currentUserService.UserId;
        if (string.IsNullOrEmpty(userId))
        {
            return (false, 401, "User is not authenticated.", new List<AppointmentResponseDto>());
        }

        var student = await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId);

        if (student == null)
        {
            return (false, 403, "Student profile not found.", new List<AppointmentResponseDto>());
        }

        var appointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Student)
            .Include(a => a.AppointmentSlot)
                .ThenInclude(slot => slot.Service)
                    .ThenInclude(srv => srv.Department)
            .Where(a => a.StudentId == student.Id)
            .OrderByDescending(a => a.AppointmentSlot.StartTime)
            .ToListAsync();

        var result = appointments
            .Select(a => MapToResponseDto(a, a.AppointmentSlot, a.Student))
            .ToList();

        return (true, 200, "Student appointments retrieved successfully.", result);
    }

    /// <inheritdoc />
    public async Task<(bool Success, int StatusCode, string Message, AppointmentResponseDto? Data)> GetAppointmentByIdAsync(int id)
    {
        var userId = _currentUserService.UserId;
        if (string.IsNullOrEmpty(userId))
        {
            return (false, 401, "User is not authenticated.", null);
        }

        var appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Student)
            .Include(a => a.AppointmentSlot)
                .ThenInclude(slot => slot.Service)
                    .ThenInclude(srv => srv.Department)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return (false, 404, "Appointment not found.", null);
        }

        if (_currentUserService.IsInRole(AppRoles.Admin))
        {
            return (true, 200, "Appointment retrieved successfully.", MapToResponseDto(appointment, appointment.AppointmentSlot, appointment.Student));
        }

        if (_currentUserService.IsInRole(AppRoles.Student))
        {
            if (appointment.Student.UserId != userId)
            {
                return (false, 403, "You are not authorized to view this appointment.", null);
            }

            return (true, 200, "Appointment retrieved successfully.", MapToResponseDto(appointment, appointment.AppointmentSlot, appointment.Student));
        }

        var employee = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == userId);

        if (employee == null || employee.DepartmentId != appointment.AppointmentSlot.Service.DepartmentId)
        {
            return (false, 403, "You are not authorized to view appointments outside your department.", null);
        }

        return (true, 200, "Appointment retrieved successfully.", MapToResponseDto(appointment, appointment.AppointmentSlot, appointment.Student));
    }

    /// <inheritdoc />
    public async Task<(bool Success, int StatusCode, string Message, AppointmentResponseDto? Data)> CancelAppointmentAsync(int id)
    {
        var userId = _currentUserService.UserId;
        if (string.IsNullOrEmpty(userId))
        {
            return (false, 401, "User is not authenticated.", null);
        }

        var appointment = await _context.Appointments
            .Include(a => a.Student)
            .Include(a => a.AppointmentSlot)
                .ThenInclude(slot => slot.Service)
                    .ThenInclude(srv => srv.Department)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return (false, 404, "Appointment not found.", null);
        }

        if (appointment.Student.UserId != userId)
        {
            return (false, 403, "You can only cancel your own appointments.", null);
        }

        if (appointment.Status != "Pending")
        {
            return (false, 400, $"Cannot cancel an appointment with status '{appointment.Status}'.", null);
        }

        // Enforce 6-hour cancellation cutoff
        if (appointment.AppointmentSlot.StartTime <= DateTime.UtcNow.AddHours(6))
        {
            return (false, 400, "Appointments can only be cancelled at least 6 hours before the scheduled start time.", null);
        }

        appointment.Status = "Cancelled";
        await _context.SaveChangesAsync();

        var response = MapToResponseDto(appointment, appointment.AppointmentSlot, appointment.Student);
        return (true, 200, "Appointment cancelled successfully.", response);
    }

    /// <inheritdoc />
    public async Task<(bool Success, int StatusCode, string Message, List<AppointmentResponseDto> Data)> GetDepartmentAppointmentsAsync(int? serviceId = null, string? status = null)
    {
        var userId = _currentUserService.UserId;
        if (string.IsNullOrEmpty(userId))
        {
            return (false, 401, "User is not authenticated.", new List<AppointmentResponseDto>());
        }

        var query = _context.Appointments
            .AsNoTracking()
            .Include(a => a.Student)
            .Include(a => a.AppointmentSlot)
                .ThenInclude(slot => slot.Service)
                    .ThenInclude(srv => srv.Department)
            .AsQueryable();

        if (!_currentUserService.IsInRole(AppRoles.Admin))
        {
            var employee = await _context.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
            {
                return (false, 403, "Employee profile not found.", new List<AppointmentResponseDto>());
            }

            query = query.Where(a => a.AppointmentSlot.Service.DepartmentId == employee.DepartmentId);
        }

        if (serviceId.HasValue)
        {
            query = query.Where(a => a.AppointmentSlot.ServiceId == serviceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(a => a.Status == status);
        }

        var appointments = await query
            .OrderBy(a => a.AppointmentSlot.StartTime)
            .ToListAsync();

        var result = appointments
            .Select(a => MapToResponseDto(a, a.AppointmentSlot, a.Student))
            .ToList();

        return (true, 200, "Appointments retrieved successfully.", result);
    }

    /// <inheritdoc />
    public async Task<(bool Success, int StatusCode, string Message, AppointmentResponseDto? Data)> CheckInAppointmentAsync(int id)
    {
        return await UpdateStaffAppointmentStatusAsync(id, "CheckedIn", "Student checked in successfully.");
    }

    /// <inheritdoc />
    public async Task<(bool Success, int StatusCode, string Message, AppointmentResponseDto? Data)> MarkNoShowAsync(int id)
    {
        return await UpdateStaffAppointmentStatusAsync(id, "NoShow", "Appointment marked as NoShow.");
    }

    private async Task<(bool Success, int StatusCode, string Message, AppointmentResponseDto? Data)> UpdateStaffAppointmentStatusAsync(
        int id,
        string newStatus,
        string successMessage)
    {
        var userId = _currentUserService.UserId;
        if (string.IsNullOrEmpty(userId))
        {
            return (false, 401, "User is not authenticated.", null);
        }

        var appointment = await _context.Appointments
            .Include(a => a.Student)
            .Include(a => a.AppointmentSlot)
                .ThenInclude(slot => slot.Service)
                    .ThenInclude(srv => srv.Department)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return (false, 404, "Appointment not found.", null);
        }

        if (!_currentUserService.IsInRole(AppRoles.Admin))
        {
            var employee = await _context.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null || employee.DepartmentId != appointment.AppointmentSlot.Service.DepartmentId)
            {
                return (false, 403, "You are not authorized to update appointments outside your department.", null);
            }
        }

        if (appointment.Status != "Pending")
        {
            return (false, 400, $"Cannot update appointment status from '{appointment.Status}' to '{newStatus}'.", null);
        }

        appointment.Status = newStatus;
        await _context.SaveChangesAsync();

        var response = MapToResponseDto(appointment, appointment.AppointmentSlot, appointment.Student);
        return (true, 200, successMessage, response);
    }

    private static AppointmentResponseDto MapToResponseDto(Appointment appointment, AppointmentSlot slot, Student student)
    {
        return new AppointmentResponseDto
        {
            Id = appointment.Id,
            AppointmentSlotId = slot.Id,
            ServiceId = slot.ServiceId,
            ServiceName = slot.Service?.Name ?? string.Empty,
            DepartmentName = slot.Service?.Department?.Name ?? string.Empty,
            StudentId = student.Id,
            StudentName = student.FullName,
            StudentNumber = student.StudentNumber,
            StartTime = slot.StartTime,
            EndTime = slot.EndTime,
            BookedAt = appointment.BookedAt,
            Status = appointment.Status
        };
    }
}
