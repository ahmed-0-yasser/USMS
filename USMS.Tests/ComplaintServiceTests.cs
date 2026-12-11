using Microsoft.EntityFrameworkCore;
using USMS.Core.Common;
using USMS.Core.DTOs.Complaints;
using USMS.Core.Entities;
using USMS.Infrastructure.Services;

namespace USMS.Tests
{
    /// <summary>
    /// Tests the complaint workflow: submission, department assignment, statuses and notifications.
    /// </summary>
    public class ComplaintServiceTests
    {
        private static CreateComplaintDto NewDto() => new CreateComplaintDto
        {
            Title = "Slow service",
            Description = "Waited two hours.",
            Category = "Administrative services"
        };

        /// <summary>A new complaint is Submitted, unassigned and notifies the student (FR-043, BR-08).</summary>
        [Fact]
        public async Task CreateAsync_SetsSubmittedStatusWithoutDepartment()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            await db.SaveChangesAsync();

            var result = await new ComplaintService(db).CreateAsync(1, NewDto());

            Assert.True(result.IsSuccess);
            Assert.Equal(ComplaintStatuses.Submitted, result.Value!.Status);
            Assert.Null(result.Value.ResponsibleDepartmentId);
            Assert.Single(await db.Notifications.ToListAsync());
        }

        /// <summary>A student only sees their own complaints (FR-044).</summary>
        [Fact]
        public async Task GetMyComplaintsAsync_ReturnsOnlyOwnComplaints()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            TestDb.AddStudent(db, 2);
            await db.SaveChangesAsync();
            var service = new ComplaintService(db);
            await service.CreateAsync(1, NewDto());
            await service.CreateAsync(2, NewDto());

            var mine = (await service.GetMyComplaintsAsync(1)).ToList();

            Assert.Single(mine);
        }

        /// <summary>A department can be assigned to a complaint (FR-045).</summary>
        [Fact]
        public async Task AssignDepartmentAsync_SetsResponsibleDepartment()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            db.Departments.Add(new Department { Id = 5, Name = "Registration" });
            await db.SaveChangesAsync();
            var service = new ComplaintService(db);
            var created = await service.CreateAsync(1, NewDto());

            var result = await service.AssignDepartmentAsync(created.Value!.Id, 5);

            Assert.True(result.IsSuccess);
            Assert.Equal(5, result.Value!.ResponsibleDepartmentId);
            Assert.Equal("Registration", result.Value.ResponsibleDepartmentName);
        }

        /// <summary>An inactive department cannot be assigned.</summary>
        [Fact]
        public async Task AssignDepartmentAsync_InactiveDepartment_ReturnsValidationError()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            db.Departments.Add(new Department { Id = 5, Name = "Closed", IsActive = false });
            await db.SaveChangesAsync();
            var service = new ComplaintService(db);
            var created = await service.CreateAsync(1, NewDto());

            var result = await service.AssignDepartmentAsync(created.Value!.Id, 5);

            Assert.Equal(ErrorKind.Validation, result.Error);
        }

        /// <summary>An employee can only change complaints assigned to their own department (FR-047).</summary>
        [Fact]
        public async Task UpdateStatusAsync_OtherDepartment_ReturnsForbidden()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            db.Departments.AddRange(new Department { Id = 5, Name = "A" }, new Department { Id = 6, Name = "B" });
            await db.SaveChangesAsync();
            var service = new ComplaintService(db);
            var created = await service.CreateAsync(1, NewDto());
            await service.AssignDepartmentAsync(created.Value!.Id, 5);

            var result = await service.UpdateStatusAsync(created.Value.Id, 6, "Under Investigation");

            Assert.Equal(ErrorKind.Forbidden, result.Error);
        }

        /// <summary>Submitted -> Under Investigation -> Resolved is the allowed flow (FR-046).</summary>
        [Fact]
        public async Task UpdateStatusAsync_ValidFlow_UpdatesStatusAndTimestamp()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            db.Departments.Add(new Department { Id = 5, Name = "A" });
            await db.SaveChangesAsync();
            var service = new ComplaintService(db);
            var created = await service.CreateAsync(1, NewDto());
            await service.AssignDepartmentAsync(created.Value!.Id, 5);

            var investigating = await service.UpdateStatusAsync(created.Value.Id, 5, "under investigation");
            var resolved = await service.UpdateStatusAsync(created.Value.Id, 5, "Resolved");

            Assert.Equal(ComplaintStatuses.UnderInvestigation, investigating.Value!.Status);
            Assert.Equal(ComplaintStatuses.Resolved, resolved.Value!.Status);
            Assert.NotNull(resolved.Value.UpdatedAt);
        }

        /// <summary>A complaint cannot skip a step.</summary>
        [Fact]
        public async Task UpdateStatusAsync_SkippingAStep_ReturnsConflict()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            db.Departments.Add(new Department { Id = 5, Name = "A" });
            await db.SaveChangesAsync();
            var service = new ComplaintService(db);
            var created = await service.CreateAsync(1, NewDto());
            await service.AssignDepartmentAsync(created.Value!.Id, 5);

            var result = await service.UpdateStatusAsync(created.Value.Id, 5, "Resolved");

            Assert.Equal(ErrorKind.Conflict, result.Error);
        }

        /// <summary>An employee sees their department's complaints and the unassigned ones; a manager sees all.</summary>
        [Fact]
        public async Task GetForStaffAsync_FiltersByRole()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            db.Departments.AddRange(new Department { Id = 5, Name = "A" }, new Department { Id = 6, Name = "B" });
            await db.SaveChangesAsync();
            var service = new ComplaintService(db);
            var unassigned = await service.CreateAsync(1, NewDto());
            var mine = await service.CreateAsync(1, NewDto());
            var theirs = await service.CreateAsync(1, NewDto());
            await service.AssignDepartmentAsync(mine.Value!.Id, 5);
            await service.AssignDepartmentAsync(theirs.Value!.Id, 6);

            var employeeView = (await service.GetForStaffAsync(false, 5)).Select(c => c.Id).ToList();
            var managerView = (await service.GetForStaffAsync(true, null)).ToList();

            Assert.Contains(unassigned.Value!.Id, employeeView);
            Assert.Contains(mine.Value.Id, employeeView);
            Assert.DoesNotContain(theirs.Value.Id, employeeView);
            Assert.Equal(3, managerView.Count);
        }
    }
}
