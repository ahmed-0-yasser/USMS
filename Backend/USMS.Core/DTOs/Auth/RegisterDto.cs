using System.ComponentModel.DataAnnotations;

namespace USMS.Core.DTOs.Auth;

/// <summary>
/// Data transfer object for registering a new student account.
/// </summary>
public class RegisterDto
{
    /// <summary>Gets or sets the student's full name.</summary>
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Gets or sets the student's email address.</summary>
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the account password (minimum 6 characters).</summary>
    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;

    /// <summary>Gets or sets the university student number.</summary>
    [Required]
    public string StudentNumber { get; set; } = string.Empty;
}
