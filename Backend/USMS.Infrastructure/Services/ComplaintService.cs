using Microsoft.EntityFrameworkCore;
using USMS.Core.Common;
using USMS.Core.DTOs.Complaints;
using USMS.Core.Entities;
using USMS.Core.Interfaces;
using USMS.Infrastructure.Persistence;

namespace USMS.Infrastructure.Services
{
    /// <summary>
    /// Implements the general complaint workflow: submission, department assignment and status updates.
    /// </summary>
    public class ComplaintService : IComplaintService
    {
        private readonly ApplicationDbContext _db;

        /// <summary>Creates the service.</summary>
        /// <param name="db">The application database context.</param>
        public ComplaintService(ApplicationDbContext db)
        {
            _db = db;
        }

        private static IQueryable<ComplaintDto> Project(IQueryable<Complaint> q) =>
            q.Select(c => new ComplaintDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                Category = c.Category,
                Status = c.Status,
                StudentName = c.Student.FullName,
                ResponsibleDepartmentId = c.ResponsibleDepartmentId,
                ResponsibleDepartmentName = c.ResponsibleDepartment != null ? c.ResponsibleDepartment.Name : null,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            });

        private Task<ComplaintDto> LoadDtoAsync(int id) =>
            Project(_db.Complaints.AsNoTracking().Where(c => c.Id == id)).FirstAsync();

        /// <inheritdoc />
        public async Task<Result<ComplaintDto>> CreateAsync(int studentId, CreateComplaintDto dto)
        {
            var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == studentId);
            if (student == null)
                return Result<ComplaintDto>.Fail(ErrorKind.Forbidden, "Only students can submit complaints.");

            if (string.IsNullOrWhiteSpace(dto.Title) ||
                string.IsNullOrWhiteSpace(dto.Description) ||
                string.IsNullOrWhiteSpace(dto.Category))
                return Result<ComplaintDto>.Fail(ErrorKind.Validation, "Title, description and category are required.");

            var complaint = new Complaint
            {
                StudentId = studentId,
                Title = dto.Title.Trim(),
                Description = dto.Description.Trim(),
                Category = dto.Category.Trim(),
                Status = ComplaintStatuses.Submitted,
                CreatedAt = DateTime.UtcNow
            };
            _db.Complaints.Add(complaint);
            _db.Notifications.Add(NotificationFactory.Create(
                student.UserId,
                "Complaint received",
                $"Your complaint \"{complaint.Title}\" was submitted.",
                NotificationTypes.Complaint));
            await _db.SaveChangesAsync();

            return Result<ComplaintDto>.Ok(await LoadDtoAsync(complaint.Id));
        }

        /// <inheritdoc />
        public async Task<IEnumerable<ComplaintDto>> GetMyComplaintsAsync(int studentId)
        {
            return await Project(_db.Complaints.AsNoTracking().Where(c => c.StudentId == studentId))
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<IEnumerable<ComplaintDto>> GetForStaffAsync(bool isManager, int? departmentId)
        {
            var q = _db.Complaints.AsNoTracking().AsQueryable();
            if (!isManager)
                q = q.Where(c => c.ResponsibleDepartmentId == null || c.ResponsibleDepartmentId == departmentId);

            return await Project(q).OrderByDescending(c => c.CreatedAt).ToListAsync();
        }

        /// <inheritdoc />
        public async Task<Result<ComplaintDto>> AssignDepartmentAsync(int complaintId, int departmentId)
        {
            var complaint = await _db.Complaints.Include(c => c.Student)
                .FirstOrDefaultAsync(c => c.Id == complaintId);
            if (complaint == null)
                return Result<ComplaintDto>.Fail(ErrorKind.NotFound, "Complaint not found.");

            var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == departmentId);
            if (department == null || !department.IsActive)
                return Result<ComplaintDto>.Fail(ErrorKind.Validation, "Department not found or inactive.");

            complaint.ResponsibleDepartmentId = departmentId;
            complaint.UpdatedAt = DateTime.UtcNow;
            _db.Notifications.Add(NotificationFactory.Create(
                complaint.Student.UserId,
                "Complaint assigned",
                $"Your complaint \"{complaint.Title}\" was assigned to {department.Name}.",
                NotificationTypes.Complaint));
            await _db.SaveChangesAsync();

            return Result<ComplaintDto>.Ok(await LoadDtoAsync(complaintId));
        }

        /// <inheritdoc />
        public async Task<Result<ComplaintDto>> UpdateStatusAsync(int complaintId, int employeeDepartmentId, string status)
        {
            var complaint = await _db.Complaints.Include(c => c.Student)
                .FirstOrDefaultAsync(c => c.Id == complaintId);
            if (complaint == null)
                return Result<ComplaintDto>.Fail(ErrorKind.NotFound, "Complaint not found.");
            if (complaint.ResponsibleDepartmentId != employeeDepartmentId)
                return Result<ComplaintDto>.Fail(ErrorKind.Forbidden,
                    "The complaint is not assigned to your department.");

            string? newStatus = (status ?? string.Empty).Trim().ToLowerInvariant() switch
            {
                "under investigation" => ComplaintStatuses.UnderInvestigation,
                "resolved" => ComplaintStatuses.Resolved,
                _ => null
            };
            if (newStatus == null)
                return Result<ComplaintDto>.Fail(ErrorKind.Validation, "Unknown complaint status.");

            bool valid =
                (complaint.Status == ComplaintStatuses.Submitted && newStatus == ComplaintStatuses.UnderInvestigation) ||
                (complaint.Status == ComplaintStatuses.UnderInvestigation && newStatus == ComplaintStatuses.Resolved);
            if (!valid)
                return Result<ComplaintDto>.Fail(ErrorKind.Conflict,
                    $"A complaint cannot move from {complaint.Status} to {newStatus}.");

            complaint.Status = newStatus;
            complaint.UpdatedAt = DateTime.UtcNow;
            _db.Notifications.Add(NotificationFactory.Create(
                complaint.Student.UserId,
                "Complaint updated",
                $"Your complaint \"{complaint.Title}\" is now {newStatus}.",
                NotificationTypes.Complaint));
            await _db.SaveChangesAsync();

            return Result<ComplaintDto>.Ok(await LoadDtoAsync(complaintId));
        }
    }
}
