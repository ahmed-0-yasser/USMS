using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using USMS.Core.Common;
using USMS.Core.DTOs.Complaints;
using USMS.Core.Interfaces;

namespace USMS.API.Controllers
{
    /// <summary>
    /// General complaints (SRS section 4.6).
    /// </summary>
    [Route("api/complaints")]
    [Authorize]
    public class ComplaintsController : ApiControllerBase
    {
        private readonly IComplaintService _complaints;
        private readonly IUserDirectory _directory;

        /// <summary>Creates the controller.</summary>
        /// <param name="complaints">The complaint service.</param>
        /// <param name="directory">Resolves the student or employee of the current user.</param>
        public ComplaintsController(IComplaintService complaints, IUserDirectory directory)
        {
            _complaints = complaints;
            _directory = directory;
        }

        /// <summary>Submits a general complaint for the signed-in student.</summary>
        /// <param name="dto">The title, description and category.</param>
        [HttpPost]
        [Authorize(Roles = Roles.Student)]
        public async Task<IActionResult> Create([FromBody] CreateComplaintDto dto)
        {
            var studentId = await _directory.GetStudentIdAsync(CurrentUserId!);
            if (studentId == null) return NotAStudent();
            return ToResponse(await _complaints.CreateAsync(studentId.Value, dto));
        }

        /// <summary>Lists the signed-in student's own complaints.</summary>
        [HttpGet("my")]
        [Authorize(Roles = Roles.Student)]
        public async Task<IActionResult> GetMine()
        {
            var studentId = await _directory.GetStudentIdAsync(CurrentUserId!);
            if (studentId == null) return NotAStudent();
            return Ok(await _complaints.GetMyComplaintsAsync(studentId.Value));
        }

        /// <summary>
        /// Lists complaints for staff. Managers see all of them; employees see their department's
        /// complaints and the ones not assigned yet.
        /// </summary>
        [HttpGet]
        [Authorize(Roles = Roles.Employee + "," + Roles.Manager)]
        public async Task<IActionResult> GetForStaff()
        {
            if (User.IsInRole(Roles.Manager))
                return Ok(await _complaints.GetForStaffAsync(true, null));

            var employee = await _directory.GetEmployeeAsync(CurrentUserId!);
            if (employee == null) return NotAnEmployee();
            return Ok(await _complaints.GetForStaffAsync(false, employee.DepartmentId));
        }

        /// <summary>Assigns or changes the responsible department (Employee or Manager).</summary>
        /// <param name="id">The complaint id.</param>
        /// <param name="dto">The department id.</param>
        [HttpPut("{id:int}/department")]
        [Authorize(Roles = Roles.Employee + "," + Roles.Manager)]
        public async Task<IActionResult> Assign(int id, [FromBody] AssignComplaintDto dto) =>
            ToResponse(await _complaints.AssignDepartmentAsync(id, dto.DepartmentId));

        /// <summary>Updates the status of a complaint assigned to the employee's department.</summary>
        /// <param name="id">The complaint id.</param>
        /// <param name="dto">The new status.</param>
        [HttpPut("{id:int}/status")]
        [Authorize(Roles = Roles.Employee)]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateComplaintStatusDto dto)
        {
            var employee = await _directory.GetEmployeeAsync(CurrentUserId!);
            if (employee == null) return NotAnEmployee();
            return ToResponse(await _complaints.UpdateStatusAsync(id, employee.DepartmentId, dto.Status));
        }
    }
}
