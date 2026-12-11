using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using USMS.Core.DTOs.Auth;
using USMS.Core.Interfaces;

namespace USMS.API.Controllers
{
    /// <summary>
    /// Sign-in and student registration (FR-001 to FR-003).
    /// </summary>
    [Route("api/auth")]
    public class AuthController : ApiControllerBase
    {
        private readonly IAccountService _accounts;

        /// <summary>Creates the controller.</summary>
        /// <param name="accounts">The account service.</param>
        public AuthController(IAccountService accounts)
        {
            _accounts = accounts;
        }

        /// <summary>Signs in and returns a JWT together with the user's role.</summary>
        /// <param name="dto">The e-mail and password.</param>
        /// <returns>200 with the token; 401 for wrong credentials; 403 for a deactivated account.</returns>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginDto dto) =>
            ToResponse(await _accounts.LoginAsync(dto));

        /// <summary>Creates a student account and signs the student in.</summary>
        /// <param name="dto">The registration data.</param>
        /// <returns>200 with the token; 400 for invalid data; 409 if the student number is taken.</returns>
        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto) =>
            ToResponse(await _accounts.RegisterStudentAsync(dto));
    }
}
