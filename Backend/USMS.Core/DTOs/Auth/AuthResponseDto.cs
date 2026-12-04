namespace USMS.Core.DTOs.Auth;

/// <summary>
/// Represents the response returned after successful user authentication or registration.
/// </summary>
public class AuthResponseDto
{
    /// <summary>Gets or sets the unique user identifier.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Gets or sets the user's full name.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Gets or sets the user's email address.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the list of roles assigned to the user.</summary>
    public List<string> Roles { get; set; } = new();

    /// <summary>Gets or sets the generated JWT bearer token.</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>Gets or sets the UTC expiration timestamp of the token.</summary>
    public DateTime ExpiresOn { get; set; }
}
