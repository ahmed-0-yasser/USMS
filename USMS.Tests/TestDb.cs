using Microsoft.EntityFrameworkCore;
using USMS.Core.Entities;
using USMS.Infrastructure.Persistence;

namespace USMS.Tests
{
    /// <summary>
    /// Helpers that build an isolated in-memory database with the data most tests need.
    /// </summary>
    internal static class TestDb
    {
        /// <summary>Creates a new empty in-memory context.</summary>
        public static ApplicationDbContext Create()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new ApplicationDbContext(options);
        }

        /// <summary>Adds a student with the given id; the user id is "user-{id}".</summary>
        public static Student AddStudent(ApplicationDbContext db, int id)
        {
            var student = new Student
            {
                Id = id,
                UserId = $"user-{id}",
                StudentNumber = $"2024{id:0000}",
                FullName = $"Student {id}"
            };
            db.Students.Add(student);
            return student;
        }

        /// <summary>Adds a service (department 1) that supports appointments unless told otherwise.</summary>
        public static Service AddService(ApplicationDbContext db, int id = 1, bool supportsAppointments = true,
            bool isActive = true, int departmentId = 1)
        {
            var service = new Service
            {
                Id = id,
                Name = $"Service {id}",
                DepartmentId = departmentId,
                SupportsAppointments = supportsAppointments,
                IsActive = isActive
            };
            db.Services.Add(service);
            return service;
        }

        /// <summary>Adds a one-hour slot that starts <paramref name="startsInHours"/> hours from now.</summary>
        public static AppointmentSlot AddSlot(ApplicationDbContext db, Service service, double startsInHours,
            int capacity = 10, int id = 1)
        {
            var start = DateTime.UtcNow.AddHours(startsInHours);
            var slot = new AppointmentSlot
            {
                Id = id,
                ServiceId = service.Id,
                StartTime = start,
                EndTime = start.AddHours(1),
                Capacity = capacity
            };
            db.AppointmentSlots.Add(slot);
            return slot;
        }
    }
}
