using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using USMS.Core.Common;
using USMS.Core.Entities;

namespace USMS.Infrastructure.Persistence
{
    /// <summary>
    /// Creates the four roles and, in development, a small realistic data set so the system can be
    /// demonstrated immediately: departments, services with information, slots and one account per role.
    /// The seeder is idempotent: it never creates anything that already exists.
    /// </summary>
    public static class DbSeeder
    {
        /// <summary>Demo password for the student account.</summary>
        public const string StudentPassword = "Student@123";

        /// <summary>
        /// Seeds roles and demo data.
        /// </summary>
        /// <param name="services">A service provider scope that can resolve the DbContext and Identity managers.</param>
        /// <param name="includeDemoData">When false only the roles are created.</param>
        public static async Task SeedAsync(IServiceProvider services, bool includeDemoData)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roles = services.GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var role in Roles.All)
            {
                if (!await roles.RoleExistsAsync(role))
                    await roles.CreateAsync(new IdentityRole(role));
            }

            if (!includeDemoData)
                return;

            // Departments, services and service information
            if (!await db.Departments.AnyAsync())
            {
                var affairs = new Department { Name = "Student Affairs", Description = "Student records, certificates and ID cards." };
                var registration = new Department { Name = "Registration", Description = "Enrollment and academic registration." };
                db.Departments.AddRange(affairs, registration);
                await db.SaveChangesAsync();

                var certificate = NewService("Enrollment Certificate", affairs, false,
                    "An official certificate that confirms you are enrolled at the university.",
                    "Currently enrolled student with no outstanding fees.",
                    "Copy of national ID\nFee payment receipt",
                    "1. Choose the certificate type.\n2. State the purpose.\n3. Submit and follow the status under My requests.",
                    "3 working days");
                var idCard = NewService("University ID Card", affairs, true,
                    "Issue a new university ID card or replace a lost one.",
                    "Enrolled student. A replacement requires a lost-card report.",
                    "Personal photo\nNational ID",
                    "Book an appointment and bring the documents to the Student Affairs office.",
                    "Same day");
                var confirmation = NewService("Enrollment Confirmation", registration, false,
                    "Confirms your enrollment for a given academic year and semester.",
                    "Registered in the requested semester.",
                    "None",
                    "Enter the academic year and semester, then submit.",
                    "2 working days");
                var transcript = NewService("Transcript Pickup", registration, true,
                    "Collect your printed academic transcript in person.",
                    "Graduated or active student.",
                    "National ID",
                    "Book a pickup appointment and bring your ID.",
                    "10 minutes at the counter");
                db.Services.AddRange(certificate, idCard, confirmation, transcript);
                await db.SaveChangesAsync();

                // Future slots for the next three days, plus one slot that starts in three hours
                // (to demonstrate the six-hour cancellation rule).
                var day = DateTime.UtcNow.Date;
                foreach (var service in new[] { idCard, transcript })
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        db.AppointmentSlots.Add(NewSlot(service, day.AddDays(i).AddHours(9), 60, 10));
                        db.AppointmentSlots.Add(NewSlot(service, day.AddDays(i).AddHours(11), 60, 10));
                    }
                }
                db.AppointmentSlots.Add(NewSlot(idCard, DateTime.UtcNow.AddHours(3), 60, 10));
                await db.SaveChangesAsync();
            }

            // One account per role
            var affairsDept = await db.Departments.FirstAsync(d => d.Name == "Student Affairs");
            var registrationDept = await db.Departments.FirstAsync(d => d.Name == "Registration");

            await EnsureUserAsync(users, "admin@usms.edu", "System Admin", "Admin@123", Roles.Admin);
            await EnsureUserAsync(users, "manager@usms.edu", "Mona Manager", "Manager@123", Roles.Manager);

            var emp1 = await EnsureUserAsync(users, "employee@usms.edu", "Ehab Employee", "Employee@123", Roles.Employee);
            var emp2 = await EnsureUserAsync(users, "employee2@usms.edu", "Reem Registrar", "Employee@123", Roles.Employee);
            if (emp1 != null && !await db.Employees.AnyAsync(e => e.UserId == emp1.Id))
                db.Employees.Add(new Employee { UserId = emp1.Id, FullName = emp1.FullName, DepartmentId = affairsDept.Id });
            if (emp2 != null && !await db.Employees.AnyAsync(e => e.UserId == emp2.Id))
                db.Employees.Add(new Employee { UserId = emp2.Id, FullName = emp2.FullName, DepartmentId = registrationDept.Id });

            var studentUser = await EnsureUserAsync(users, "student@usms.edu", "Sara Student", StudentPassword, Roles.Student);
            await db.SaveChangesAsync();

            if (studentUser != null && !await db.Students.AnyAsync(s => s.UserId == studentUser.Id))
            {
                var student = new Student { UserId = studentUser.Id, StudentNumber = "20240001", FullName = studentUser.FullName };
                db.Students.Add(student);
                await db.SaveChangesAsync();

                var enrollmentService = await db.Services.FirstAsync(s => s.Name == "Enrollment Certificate");
                db.ServiceRequests.Add(new ServiceRequest
                {
                    RequestType = "Certificate Request",
                    CertificateType = "Enrollment Certificate",
                    Purpose = "Visa application",
                    Status = "Submitted",
                    StudentId = student.Id,
                    ServiceId = enrollmentService.Id
                });
                db.Complaints.Add(new Complaint
                {
                    StudentId = student.Id,
                    Title = "Long waiting time at the ID desk",
                    Description = "The ID card desk was crowded and there was no clear order.",
                    Category = "Administrative services",
                    Status = ComplaintStatuses.Submitted
                });

                // A booking in a slot that has already ended, so an employee can try "No-show".
                var idCard = await db.Services.FirstAsync(s => s.Name == "University ID Card");
                var pastSlot = NewSlot(idCard, DateTime.UtcNow.AddHours(-3), 60, 10);
                db.AppointmentSlots.Add(pastSlot);
                await db.SaveChangesAsync();
                db.Appointments.Add(new Appointment
                {
                    AppointmentSlotId = pastSlot.Id,
                    StudentId = student.Id,
                    Status = AppointmentStatuses.Booked,
                    BookedAt = DateTime.UtcNow.AddDays(-1)
                });
                db.Notifications.Add(new Notification
                {
                    UserId = studentUser.Id,
                    Title = "Welcome to USMS",
                    Message = "Browse the services, submit a request or book an appointment.",
                    Type = "General"
                });
                await db.SaveChangesAsync();
            }
        }

        private static Service NewService(string name, Department department, bool appointments,
            string description, string eligibility, string documents, string instructions, string duration) =>
            new Service
            {
                Name = name,
                DepartmentId = department.Id,
                SupportsAppointments = appointments,
                ServiceInformation = new ServiceInformation
                {
                    Description = description,
                    EligibilityConditions = eligibility,
                    RequiredDocuments = documents,
                    Instructions = instructions,
                    ExpectedProcessingDuration = duration
                }
            };

        private static AppointmentSlot NewSlot(Service service, DateTime start, int minutes, int capacity) =>
            new AppointmentSlot
            {
                ServiceId = service.Id,
                StartTime = DateTime.SpecifyKind(start, DateTimeKind.Utc),
                EndTime = DateTime.SpecifyKind(start.AddMinutes(minutes), DateTimeKind.Utc),
                Capacity = capacity
            };

        private static async Task<ApplicationUser?> EnsureUserAsync(
            UserManager<ApplicationUser> users, string email, string fullName, string password, string role)
        {
            var existing = await users.FindByEmailAsync(email);
            if (existing != null)
                return existing;

            var user = new ApplicationUser { UserName = email, Email = email, FullName = fullName, AccountStatus = "Active" };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
                return null;

            await users.AddToRoleAsync(user, role);
            return user;
        }
    }
}
