using USMS.Core.DTOs.Auth;

namespace USMS.Core.Interfaces;

/// <summary>
/// Defines authentication and user registration operations.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Registers a new student account, assigns the Student role, and issues a JWT token.
    /// </summary>
    /// <param name="dto">The student registration details.</param>
    /// <returns>A tuple indicating operation success, status message, and authentication response data.</returns>
    Task<(bool Success, string Message, AuthResponseDto? Data)> RegisterStudentAsync(RegisterDto dto);

    /// <summary>
    /// Authenticates an existing user with email and password and issues a JWT token.
    /// </summary>
    /// <param name="dto">The user login credentials.</param>
    /// <returns>A tuple indicating operation success, status message, and authentication response data.</returns>
    Task<(bool Success, string Message, AuthResponseDto? Data)> LoginAsync(LoginDto dto);
}
