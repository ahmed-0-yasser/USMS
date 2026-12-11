using Microsoft.EntityFrameworkCore;
using USMS.Core.Common;
using USMS.Core.DTOs.Appointments;
using USMS.Core.Entities;
using USMS.Infrastructure.Services;

namespace USMS.Tests
{
    /// <summary>
    /// Tests the appointment rules: capacity, duplicates, the six-hour cancellation rule and attendance.
    /// </summary>
    public class AppointmentServiceTests
    {
        /// <summary>A student can book a free slot and receives a notification.</summary>
        [Fact]
        public async Task BookAsync_FreeSlot_CreatesBookedAppointmentAndNotification()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), 48);
            await db.SaveChangesAsync();

            var result = await new AppointmentService(db).BookAsync(1, slot.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(AppointmentStatuses.Booked, result.Value!.Status);
            Assert.Single(await db.Notifications.Where(n => n.UserId == "user-1").ToListAsync());
        }

        /// <summary>A full slot rejects further bookings (FR-033).</summary>
        [Fact]
        public async Task BookAsync_SlotFull_ReturnsConflict()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            TestDb.AddStudent(db, 2);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), 48, capacity: 1);
            await db.SaveChangesAsync();
            var service = new AppointmentService(db);

            Assert.True((await service.BookAsync(1, slot.Id)).IsSuccess);
            var second = await service.BookAsync(2, slot.Id);

            Assert.Equal(ErrorKind.Conflict, second.Error);
            Assert.Equal(1, await db.Appointments.CountAsync());
        }

        /// <summary>The same student cannot book the same slot twice (FR-041).</summary>
        [Fact]
        public async Task BookAsync_DuplicateBooking_ReturnsConflict()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), 48);
            await db.SaveChangesAsync();
            var service = new AppointmentService(db);

            await service.BookAsync(1, slot.Id);
            var duplicate = await service.BookAsync(1, slot.Id);

            Assert.Equal(ErrorKind.Conflict, duplicate.Error);
        }

        /// <summary>Cancelled bookings do not consume capacity (FR-034).</summary>
        [Fact]
        public async Task BookAsync_CancelledBookingFreesCapacity()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            TestDb.AddStudent(db, 2);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), 48, capacity: 1);
            await db.SaveChangesAsync();
            var service = new AppointmentService(db);

            var first = await service.BookAsync(1, slot.Id);
            await service.CancelAsync(1, first.Value!.Id);
            var second = await service.BookAsync(2, slot.Id);

            Assert.True(second.IsSuccess);
        }

        /// <summary>Appointments cannot be created in the past (FR-036).</summary>
        [Fact]
        public async Task BookAsync_PastSlot_ReturnsValidationError()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), -2);
            await db.SaveChangesAsync();

            var result = await new AppointmentService(db).BookAsync(1, slot.Id);

            Assert.Equal(ErrorKind.Validation, result.Error);
        }

        /// <summary>Inactive services cannot be booked (FR-009).</summary>
        [Fact]
        public async Task BookAsync_InactiveService_ReturnsValidationError()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db, isActive: false), 48);
            await db.SaveChangesAsync();

            var result = await new AppointmentService(db).BookAsync(1, slot.Id);

            Assert.Equal(ErrorKind.Validation, result.Error);
        }

        /// <summary>Cancelling more than six hours ahead succeeds (FR-037).</summary>
        [Fact]
        public async Task CancelAsync_MoreThanSixHoursBefore_Succeeds()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), 7);
            await db.SaveChangesAsync();
            var service = new AppointmentService(db);
            var booked = await service.BookAsync(1, slot.Id);

            var result = await service.CancelAsync(1, booked.Value!.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(AppointmentStatuses.Cancelled, result.Value!.Status);
        }

        /// <summary>Cancelling less than six hours ahead is rejected (BR-03).</summary>
        [Fact]
        public async Task CancelAsync_LessThanSixHoursBefore_ReturnsValidationError()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), 5);
            await db.SaveChangesAsync();
            var service = new AppointmentService(db);
            var booked = await service.BookAsync(1, slot.Id);

            var result = await service.CancelAsync(1, booked.Value!.Id);

            Assert.Equal(ErrorKind.Validation, result.Error);
            Assert.Equal(AppointmentStatuses.Booked, (await db.Appointments.FirstAsync()).Status);
        }

        /// <summary>A student cannot cancel another student's appointment (BR-01).</summary>
        [Fact]
        public async Task CancelAsync_OtherStudentsAppointment_ReturnsNotFound()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            TestDb.AddStudent(db, 2);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), 48);
            await db.SaveChangesAsync();
            var service = new AppointmentService(db);
            var booked = await service.BookAsync(1, slot.Id);

            var result = await service.CancelAsync(2, booked.Value!.Id);

            Assert.Equal(ErrorKind.NotFound, result.Error);
        }

        /// <summary>Only future slots with free capacity of appointment services are offered (FR-030).</summary>
        [Fact]
        public async Task GetAvailableSlotsAsync_ExcludesPastFullAndNonAppointmentServices()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var good = TestDb.AddService(db, 1);
            var noAppointments = TestDb.AddService(db, 2, supportsAppointments: false);
            TestDb.AddSlot(db, good, 24, id: 1);
            TestDb.AddSlot(db, good, -5, id: 2);
            TestDb.AddSlot(db, good, 30, capacity: 1, id: 3);
            TestDb.AddSlot(db, noAppointments, 24, id: 4);
            await db.SaveChangesAsync();
            var service = new AppointmentService(db);
            await service.BookAsync(1, 3);

            var slots = (await service.GetAvailableSlotsAsync(null)).ToList();

            Assert.Single(slots);
            Assert.Equal(1, slots[0].Id);
            Assert.Equal(10, slots[0].Remaining);
        }

        /// <summary>Slots created without a capacity use the default of 10 (FR-032).</summary>
        [Fact]
        public async Task CreateSlotAsync_DefaultCapacityIsTen()
        {
            using var db = TestDb.Create();
            var service = TestDb.AddService(db);
            await db.SaveChangesAsync();
            var dto = new CreateSlotDto
            {
                ServiceId = service.Id,
                StartTime = DateTime.UtcNow.AddDays(1),
                EndTime = DateTime.UtcNow.AddDays(1).AddHours(1)
            };

            var result = await new AppointmentService(db).CreateSlotAsync(dto);

            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value!.Capacity);
        }

        /// <summary>Capacity cannot drop below the number of active bookings.</summary>
        [Fact]
        public async Task UpdateCapacityAsync_BelowActiveBookings_ReturnsConflict()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            TestDb.AddStudent(db, 2);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), 48);
            await db.SaveChangesAsync();
            var service = new AppointmentService(db);
            await service.BookAsync(1, slot.Id);
            await service.BookAsync(2, slot.Id);

            var result = await service.UpdateCapacityAsync(slot.Id, 1);

            Assert.Equal(ErrorKind.Conflict, result.Error);
        }

        /// <summary>No-show cannot be recorded before the appointment window ends (FR-039).</summary>
        [Fact]
        public async Task MarkNoShowAsync_BeforeWindowEnds_ReturnsValidationError()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), 48);
            await db.SaveChangesAsync();
            var service = new AppointmentService(db);
            var booked = await service.BookAsync(1, slot.Id);

            var result = await service.MarkNoShowAsync(1, booked.Value!.Id);

            Assert.Equal(ErrorKind.Validation, result.Error);
        }

        /// <summary>No-show is recorded once the window has ended.</summary>
        [Fact]
        public async Task MarkNoShowAsync_AfterWindowEnded_Succeeds()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), -3);
            db.Appointments.Add(new Appointment { Id = 1, AppointmentSlotId = slot.Id, StudentId = 1, Status = AppointmentStatuses.Booked });
            await db.SaveChangesAsync();

            var result = await new AppointmentService(db).MarkNoShowAsync(1, 1);

            Assert.True(result.IsSuccess);
            Assert.Equal(AppointmentStatuses.NoShow, result.Value!.Status);
        }

        /// <summary>An employee cannot touch appointments of another department (BR-01).</summary>
        [Fact]
        public async Task CheckInAsync_OtherDepartment_ReturnsNotFound()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db, departmentId: 1), 0.1);
            db.Appointments.Add(new Appointment { Id = 1, AppointmentSlotId = slot.Id, StudentId = 1, Status = AppointmentStatuses.Booked });
            await db.SaveChangesAsync();

            var result = await new AppointmentService(db).CheckInAsync(2, 1);

            Assert.Equal(ErrorKind.NotFound, result.Error);
        }

        /// <summary>Check-in moves a booked appointment to CheckedIn and completion to Completed.</summary>
        [Fact]
        public async Task CheckInAsync_ThenComplete_FollowsStatusFlow()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), 0.1);
            db.Appointments.Add(new Appointment { Id = 1, AppointmentSlotId = slot.Id, StudentId = 1, Status = AppointmentStatuses.Booked });
            await db.SaveChangesAsync();
            var service = new AppointmentService(db);

            var checkedIn = await service.CheckInAsync(1, 1);
            var completed = await service.CompleteAsync(1, 1);

            Assert.Equal(AppointmentStatuses.CheckedIn, checkedIn.Value!.Status);
            Assert.Equal(AppointmentStatuses.Completed, completed.Value!.Status);
        }
    }
}
