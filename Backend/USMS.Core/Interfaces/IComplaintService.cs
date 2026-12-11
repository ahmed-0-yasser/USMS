using USMS.Core.Common;
using USMS.Core.DTOs.Complaints;

namespace USMS.Core.Interfaces
{
    /// <summary>
    /// General complaints (SRS section 4.6).
    /// </summary>
    public interface IComplaintService
    {
        /// <summary>Creates a complaint with status Submitted (FR-043).</summary>
        Task<Result<ComplaintDto>> CreateAsync(int studentId, CreateComplaintDto dto);

        /// <summary>Lists the student's own complaints (FR-044).</summary>
        Task<IEnumerable<ComplaintDto>> GetMyComplaintsAsync(int studentId);

        /// <summary>
        /// Lists complaints for staff. A manager sees all complaints; an employee sees the
        /// complaints of the department and the ones that are not assigned yet.
        /// </summary>
        Task<IEnumerable<ComplaintDto>> GetForStaffAsync(bool isManager, int? departmentId);

        /// <summary>Assigns or changes the responsible department (FR-045).</summary>
        Task<Result<ComplaintDto>> AssignDepartmentAsync(int complaintId, int departmentId);

        /// <summary>Changes the status of a complaint assigned to the employee's department (FR-047).</summary>
        Task<Result<ComplaintDto>> UpdateStatusAsync(int complaintId, int employeeDepartmentId, string status);
    }
}
