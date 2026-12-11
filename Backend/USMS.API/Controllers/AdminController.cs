using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using USMS.Core.Common;
using USMS.Core.DTOs.Auth;
using USMS.Core.Interfaces;

namespace USMS.API.Controllers
{
    /// <summary>
    /// Account management for the Admin role (FR-004, FR-005).
    /// </summary>
    [Route("api/admin")]
    [Authorize(Roles = Roles.Admin)]
    public class AdminController : ApiControllerBase
    {
        private readonly IAccountService _accounts;

        /// <summary>Creates the controller.</summary>
        /// <param name="accounts">The account service.</param>
        public AdminController(IAccountService accounts)
        {
            _accounts = accounts;
        }

        /// <summary>Lists all user accounts.</summary>
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers() => Ok(await _accounts.GetUsersAsync());

        /// <summary>Creates an Employee, Manager or Admin account.</summary>
        /// <param name="dto">The account data. Employees must have a department.</param>
        [HttpPost("staff")]
        public async Task<IActionResult> CreateStaff([FromBody] CreateStaffDto dto) =>
            ToResponse(await _accounts.CreateStaffAsync(dto));

        /// <summary>Activates or deactivates an account.</summary>
        /// <param name="id">The user id.</param>
        /// <param name="dto">The new account status.</param>
        [HttpPut("users/{id}/status")]
        public async Task<IActionResult> SetStatus(string id, [FromBody] SetAccountStatusDto dto)
        {
            if (id == CurrentUserId)
                return BadRequest(new { message = "You cannot change the status of your own account." });
            return ToResponse(await _accounts.SetStatusAsync(id, dto.AccountStatus));
        }
    }
}
