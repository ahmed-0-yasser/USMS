using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using USMS.Core.Common;
using USMS.Core.DTOs.Appointments;
using USMS.Core.Interfaces;

namespace USMS.API.Controllers
{
    /// <summary>
    /// Appointment slots, booking and attendance (SRS section 4.5).
    /// </summary>
    [Route("api/appointments")]
    [Authorize]
    public class AppointmentsController : ApiControllerBase
    {
        private readonly IAppointmentService _appointments;
        private readonly IUserDirectory _directory;

        /// <summary>Creates the controller.</summary>
        /// <param name="appointments">The appointment service.</param>
        /// <param name="directory">Resolves the student or employee of the current user.</param>
        public AppointmentsController(IAppointmentService appointments, IUserDirectory directory)
        {
            _appointments = appointments;
            _directory = directory;
        }

        /// <summary>Lists future slots that still have free capacity.</summary>
        /// <param name="serviceId">Optional filter by service.</param>
        [HttpGet("slots")]
        public async Task<IActionResult> GetSlots([FromQuery] int? serviceId) =>
            Ok(await _appointments.GetAvailableSlotsAsync(serviceId));

        /// <summary>Creates a time slot (Admin only). The default capacity is 10.</summary>
        /// <param name="dto">The slot data.</param>
        [HttpPost("slots")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> CreateSlot([FromBody] CreateSlotDto dto) =>
            ToResponse(await _appointments.CreateSlotAsync(dto));

        /// <summary>Changes the capacity of a slot (Admin only).</summary>
        /// <param name="id">The slot id.</param>
        /// <param name="dto">The new capacity.</param>
        [HttpPut("slots/{id:int}/capacity")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> UpdateCapacity(int id, [FromBody] UpdateSlotCapacityDto dto) =>
            ToResponse(await _appointments.UpdateCapacityAsync(id, dto.Capacity));

        /// <summary>Books a slot for the signed-in student.</summary>
        /// <param name="dto">The slot to book.</param>
        /// <returns>200 with the appointment; 409 if the slot is full or already booked by the student.</returns>
        [HttpPost]
        [Authorize(Roles = Roles.Student)]
        public async Task<IActionResult> Book([FromBody] BookAppointmentDto dto)
        {
            var studentId = await _directory.GetStudentIdAsync(CurrentUserId!);
            if (studentId == null) return NotAStudent();
            return ToResponse(await _appointments.BookAsync(studentId.Value, dto.SlotId));
        }

        /// <summary>Lists the signed-in student's appointments.</summary>
        [HttpGet("my")]
        [Authorize(Roles = Roles.Student)]
        public async Task<IActionResult> GetMine()
        {
            var studentId = await _directory.GetStudentIdAsync(CurrentUserId!);
            if (studentId == null) return NotAStudent();
            return Ok(await _appointments.GetMyAppointmentsAsync(studentId.Value));
        }

        /// <summary>Cancels an appointment at least six hours before it starts.</summary>
        /// <param name="id">The appointment id.</param>
        [HttpPost("{id:int}/cancel")]
        [Authorize(Roles = Roles.Student)]
        public async Task<IActionResult> Cancel(int id)
        {
            var studentId = await _directory.GetStudentIdAsync(CurrentUserId!);
            if (studentId == null) return NotAStudent();
            return ToResponse(await _appointments.CancelAsync(studentId.Value, id));
        }

        /// <summary>Lists the appointments of the employee's department.</summary>
        [HttpGet("department")]
        [Authorize(Roles = Roles.Employee)]
        public async Task<IActionResult> GetDepartment()
        {
            var employee = await _directory.GetEmployeeAsync(CurrentUserId!);
            if (employee == null) return NotAnEmployee();
            return Ok(await _appointments.GetDepartmentAppointmentsAsync(employee.DepartmentId));
        }

        /// <summary>Records that the student attended.</summary>
        /// <param name="id">The appointment id.</param>
        [HttpPost("{id:int}/check-in")]
        [Authorize(Roles = Roles.Employee)]
        public async Task<IActionResult> CheckIn(int id)
        {
            var employee = await _directory.GetEmployeeAsync(CurrentUserId!);
            if (employee == null) return NotAnEmployee();
            return ToResponse(await _appointments.CheckInAsync(employee.DepartmentId, id));
        }

        /// <summary>Records a no-show after the appointment window ended.</summary>
        /// <param name="id">The appointment id.</param>
        [HttpPost("{id:int}/no-show")]
        [Authorize(Roles = Roles.Employee)]
        public async Task<IActionResult> NoShow(int id)
        {
            var employee = await _directory.GetEmployeeAsync(CurrentUserId!);
            if (employee == null) return NotAnEmployee();
            return ToResponse(await _appointments.MarkNoShowAsync(employee.DepartmentId, id));
        }

        /// <summary>Marks a checked-in appointment as completed.</summary>
        /// <param name="id">The appointment id.</param>
        [HttpPost("{id:int}/complete")]
        [Authorize(Roles = Roles.Employee)]
        public async Task<IActionResult> Complete(int id)
        {
            var employee = await _directory.GetEmployeeAsync(CurrentUserId!);
            if (employee == null) return NotAnEmployee();
            return ToResponse(await _appointments.CompleteAsync(employee.DepartmentId, id));
        }
    }
}
