using Microsoft.AspNetCore.Mvc;
using USMS.Core.DTOs.Auth;
using USMS.Core.Interfaces;

namespace USMS.API.Controllers;

/// <summary>
/// Handles HTTP endpoints for student registration and user authentication.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthController"/> class.
    /// </summary>
    /// <param name="authService">The authentication service.</param>
    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Registers a new student account and returns an authentication token.
    /// </summary>
    /// <param name="dto">The student registration payload.</param>
    /// <returns>An <see cref="AuthResponseDto"/> with JWT token details on success, or a bad request error.</returns>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var result = await _authService.RegisterStudentAsync(dto);
        if (!result.Success)
        {
            return BadRequest(new { message = result.Message });
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Authenticates a user and returns a JWT bearer token.
    /// </summary>
    /// <param name="dto">The user login credentials.</param>
    /// <returns>An <see cref="AuthResponseDto"/> with JWT token details on success, or a bad request error.</returns>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var result = await _authService.LoginAsync(dto);
        if (!result.Success)
        {
            return BadRequest(new { message = result.Message });
        }

        return Ok(result.Data);
    }
}
