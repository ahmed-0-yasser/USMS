using System.ComponentModel.DataAnnotations;

namespace USMS.Core.DTOs.Auth;

/// <summary>
/// Data transfer object for user login credentials.
/// </summary>
public class LoginDto
{
    /// <summary>Gets or sets the registered email address.</summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email address format.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the account password.</summary>
    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}
