using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using USMS.Core.Common;
using USMS.Core.DTOs.Appointments;
using USMS.Core.Entities;
using USMS.Core.Interfaces;
using USMS.Infrastructure.Persistence;

namespace USMS.Infrastructure.Services
{
    /// <summary>
    /// Implements slot management, booking, cancellation and attendance recording.
    /// All times are stored and compared in UTC.
    /// </summary>
    public class AppointmentService : IAppointmentService
    {
        private static readonly TimeSpan CancelWindow = TimeSpan.FromHours(6);
        private readonly ApplicationDbContext _db;

        /// <summary>Creates the service.</summary>
        /// <param name="db">The application database context.</param>
        public AppointmentService(ApplicationDbContext db)
        {
            _db = db;
        }

        private sealed class SlotRow
        {
            public int Id { get; set; }
            public int ServiceId { get; set; }
            public string ServiceName { get; set; } = string.Empty;
            public DateTime StartTime { get; set; }
            public DateTime EndTime { get; set; }
            public int Capacity { get; set; }
            public int Booked { get; set; }
        }

        private static SlotDto ToDto(SlotRow r) => new SlotDto
        {
            Id = r.Id,
            ServiceId = r.ServiceId,
            ServiceName = r.ServiceName,
            StartTime = r.StartTime,
            EndTime = r.EndTime,
            Capacity = r.Capacity,
            BookedCount = r.Booked,
            Remaining = Math.Max(0, r.Capacity - r.Booked)
        };

        private IQueryable<SlotRow> SlotRows() =>
            _db.AppointmentSlots.AsNoTracking().Select(s => new SlotRow
            {
                Id = s.Id,
                ServiceId = s.ServiceId,
                ServiceName = s.Service.Name,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                Capacity = s.Capacity,
                Booked = s.Appointments.Count(a => a.Status != AppointmentStatuses.Cancelled)
            });

        private static IQueryable<AppointmentDto> Project(IQueryable<Appointment> q) =>
            q.Select(a => new AppointmentDto
            {
                Id = a.Id,
                SlotId = a.AppointmentSlotId,
                ServiceId = a.AppointmentSlot.ServiceId,
                ServiceName = a.AppointmentSlot.Service.Name,
                StudentName = a.Student.FullName,
                StartTime = a.AppointmentSlot.StartTime,
                EndTime = a.AppointmentSlot.EndTime,
                Status = a.Status,
                BookedAt = a.BookedAt
            });

        private static DateTime ToUtc(DateTime d) =>
            d.Kind == DateTimeKind.Local ? d.ToUniversalTime() : DateTime.SpecifyKind(d, DateTimeKind.Utc);

        /// <inheritdoc />
        public async Task<IEnumerable<SlotDto>> GetAvailableSlotsAsync(int? serviceId)
        {
            var now = DateTime.UtcNow;
            var rows = await SlotRows()
                .Where(r => r.StartTime > now)
                .Where(r => serviceId == null || r.ServiceId == serviceId)
                .ToListAsync();

            // Only services that are active and support appointments expose slots (FR-009, FR-030).
            var allowed = await _db.Services.AsNoTracking()
                .Where(s => s.IsActive && s.SupportsAppointments)
                .Select(s => s.Id)
                .ToListAsync();

            return rows
                .Where(r => allowed.Contains(r.ServiceId) && r.Booked < r.Capacity)
                .OrderBy(r => r.StartTime)
                .Select(ToDto)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<Result<SlotDto>> CreateSlotAsync(CreateSlotDto dto)
        {
            var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == dto.ServiceId);
            if (service == null)
                return Result<SlotDto>.Fail(ErrorKind.NotFound, "Service not found.");
            if (!service.IsActive || !service.SupportsAppointments)
                return Result<SlotDto>.Fail(ErrorKind.Validation, "This service does not accept appointments.");

            var start = ToUtc(dto.StartTime);
            var end = ToUtc(dto.EndTime);
            if (end <= start)
                return Result<SlotDto>.Fail(ErrorKind.Validation, "The end time must be after the start time.");
            if (start <= DateTime.UtcNow)
                return Result<SlotDto>.Fail(ErrorKind.Validation, "Slots cannot be created in the past.");

            var slot = new AppointmentSlot
            {
                ServiceId = dto.ServiceId,
                StartTime = start,
                EndTime = end,
                Capacity = dto.Capacity
            };
            _db.AppointmentSlots.Add(slot);
            await _db.SaveChangesAsync();

            var row = await SlotRows().FirstAsync(r => r.Id == slot.Id);
            return Result<SlotDto>.Ok(ToDto(row));
        }

        /// <inheritdoc />
        public async Task<Result<SlotDto>> UpdateCapacityAsync(int slotId, int capacity)
        {
            var slot = await _db.AppointmentSlots.FirstOrDefaultAsync(s => s.Id == slotId);
            if (slot == null)
                return Result<SlotDto>.Fail(ErrorKind.NotFound, "Slot not found.");

            int booked = await _db.Appointments.CountAsync(a =>
                a.AppointmentSlotId == slotId && a.Status != AppointmentStatuses.Cancelled);
            if (capacity < booked)
                return Result<SlotDto>.Fail(ErrorKind.Conflict,
                    $"Capacity cannot be lower than the {booked} active bookings.");

            slot.Capacity = capacity;
            await _db.SaveChangesAsync();

            var row = await SlotRows().FirstAsync(r => r.Id == slotId);
            return Result<SlotDto>.Ok(ToDto(row));
        }

        /// <inheritdoc />
        public async Task<Result<AppointmentDto>> BookAsync(int studentId, int slotId)
        {
            var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == studentId);
            if (student == null)
                return Result<AppointmentDto>.Fail(ErrorKind.Forbidden, "Only students can book appointments.");

            // A serializable transaction stops two concurrent bookings from taking the last place (FR-040).
            // The in-memory provider used by unit tests has no transactions, so it is skipped there.
            IDbContextTransaction? tx = null;
            if (_db.Database.IsRelational())
                tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                var slot = await _db.AppointmentSlots
                    .Include(s => s.Service)
                    .FirstOrDefaultAsync(s => s.Id == slotId);
                if (slot == null)
                    return Result<AppointmentDto>.Fail(ErrorKind.NotFound, "Slot not found.");
                if (!slot.Service.IsActive || !slot.Service.SupportsAppointments)
                    return Result<AppointmentDto>.Fail(ErrorKind.Validation, "This service is not available for booking.");
                if (slot.StartTime <= DateTime.UtcNow)
                    return Result<AppointmentDto>.Fail(ErrorKind.Validation, "You cannot book a slot that has already started.");

                bool alreadyBooked = await _db.Appointments.AnyAsync(a =>
                    a.AppointmentSlotId == slotId &&
                    a.StudentId == studentId &&
                    a.Status != AppointmentStatuses.Cancelled);
                if (alreadyBooked)
                    return Result<AppointmentDto>.Fail(ErrorKind.Conflict, "You already have a booking in this slot.");

                int booked = await _db.Appointments.CountAsync(a =>
                    a.AppointmentSlotId == slotId && a.Status != AppointmentStatuses.Cancelled);
                if (booked >= slot.Capacity)
                    return Result<AppointmentDto>.Fail(ErrorKind.Conflict, "This slot is full.");

                var appointment = new Appointment
                {
                    AppointmentSlotId = slotId,
                    StudentId = studentId,
                    Status = AppointmentStatuses.Booked,
                    BookedAt = DateTime.UtcNow
                };
                _db.Appointments.Add(appointment);
                _db.Notifications.Add(NotificationFactory.Create(
                    student.UserId,
                    "Appointment confirmed",
                    $"Your appointment for {slot.Service.Name} on {slot.StartTime:yyyy-MM-dd HH:mm} (UTC) is booked.",
                    NotificationTypes.Appointment));
                await _db.SaveChangesAsync();

                if (tx != null)
                    await tx.CommitAsync();

                var dto = await Project(_db.Appointments.AsNoTracking().Where(a => a.Id == appointment.Id)).FirstAsync();
                return Result<AppointmentDto>.Ok(dto);
            }
            finally
            {
                if (tx != null)
                    await tx.DisposeAsync();
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<AppointmentDto>> GetMyAppointmentsAsync(int studentId)
        {
            return await Project(_db.Appointments.AsNoTracking().Where(a => a.StudentId == studentId))
                .OrderByDescending(a => a.StartTime)
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<Result<AppointmentDto>> CancelAsync(int studentId, int appointmentId)
        {
            var appointment = await _db.Appointments
                .Include(a => a.AppointmentSlot).ThenInclude(s => s.Service)
                .Include(a => a.Student)
                .FirstOrDefaultAsync(a => a.Id == appointmentId && a.StudentId == studentId);

            // NotFound is returned for other students' appointments too, so their existence is not revealed.
            if (appointment == null)
                return Result<AppointmentDto>.Fail(ErrorKind.NotFound, "Appointment not found.");
            if (appointment.Status != AppointmentStatuses.Booked)
                return Result<AppointmentDto>.Fail(ErrorKind.Conflict, "This appointment cannot be cancelled in its current status.");
            if (appointment.AppointmentSlot.StartTime - DateTime.UtcNow < CancelWindow)
                return Result<AppointmentDto>.Fail(ErrorKind.Validation,
                    "Appointments can only be cancelled at least 6 hours before they start.");

            appointment.Status = AppointmentStatuses.Cancelled;
            _db.Notifications.Add(NotificationFactory.Create(
                appointment.Student.UserId,
                "Appointment cancelled",
                $"Your appointment for {appointment.AppointmentSlot.Service.Name} was cancelled.",
                NotificationTypes.Appointment));
            await _db.SaveChangesAsync();

            var dto = await Project(_db.Appointments.AsNoTracking().Where(a => a.Id == appointmentId)).FirstAsync();
            return Result<AppointmentDto>.Ok(dto);
        }

        /// <inheritdoc />
        public async Task<IEnumerable<AppointmentDto>> GetDepartmentAppointmentsAsync(int departmentId)
        {
            return await Project(_db.Appointments.AsNoTracking()
                    .Where(a => a.AppointmentSlot.Service.DepartmentId == departmentId))
                .OrderByDescending(a => a.StartTime)
                .Take(200)
                .ToListAsync();
        }

        private Task<Appointment?> LoadForDepartmentAsync(int departmentId, int appointmentId) =>
            _db.Appointments
                .Include(a => a.AppointmentSlot)
                .FirstOrDefaultAsync(a => a.Id == appointmentId &&
                                          a.AppointmentSlot.Service.DepartmentId == departmentId);

        private async Task<Result<AppointmentDto>> SaveAndReturnAsync(int appointmentId)
        {
            await _db.SaveChangesAsync();
            var dto = await Project(_db.Appointments.AsNoTracking().Where(a => a.Id == appointmentId)).FirstAsync();
            return Result<AppointmentDto>.Ok(dto);
        }

        /// <inheritdoc />
        public async Task<Result<AppointmentDto>> CheckInAsync(int departmentId, int appointmentId)
        {
            var appointment = await LoadForDepartmentAsync(departmentId, appointmentId);
            if (appointment == null)
                return Result<AppointmentDto>.Fail(ErrorKind.NotFound, "Appointment not found in your department.");
            if (appointment.Status != AppointmentStatuses.Booked)
                return Result<AppointmentDto>.Fail(ErrorKind.Conflict, "Only booked appointments can be checked in.");
            if (DateTime.UtcNow > appointment.AppointmentSlot.EndTime)
                return Result<AppointmentDto>.Fail(ErrorKind.Validation, "The appointment window has already ended.");

            appointment.Status = AppointmentStatuses.CheckedIn;
            return await SaveAndReturnAsync(appointmentId);
        }

        /// <inheritdoc />
        public async Task<Result<AppointmentDto>> MarkNoShowAsync(int departmentId, int appointmentId)
        {
            var appointment = await LoadForDepartmentAsync(departmentId, appointmentId);
            if (appointment == null)
                return Result<AppointmentDto>.Fail(ErrorKind.NotFound, "Appointment not found in your department.");
            if (appointment.Status != AppointmentStatuses.Booked)
                return Result<AppointmentDto>.Fail(ErrorKind.Conflict, "Only booked appointments can be marked as no-show.");
            if (DateTime.UtcNow < appointment.AppointmentSlot.EndTime)
                return Result<AppointmentDto>.Fail(ErrorKind.Validation,
                    "No-show can only be recorded after the appointment window has ended.");

            appointment.Status = AppointmentStatuses.NoShow;
            return await SaveAndReturnAsync(appointmentId);
        }

        /// <inheritdoc />
        public async Task<Result<AppointmentDto>> CompleteAsync(int departmentId, int appointmentId)
        {
            var appointment = await LoadForDepartmentAsync(departmentId, appointmentId);
            if (appointment == null)
                return Result<AppointmentDto>.Fail(ErrorKind.NotFound, "Appointment not found in your department.");
            if (appointment.Status != AppointmentStatuses.CheckedIn)
                return Result<AppointmentDto>.Fail(ErrorKind.Conflict, "Only checked-in appointments can be completed.");

            appointment.Status = AppointmentStatuses.Completed;
            return await SaveAndReturnAsync(appointmentId);
        }
    }
}
