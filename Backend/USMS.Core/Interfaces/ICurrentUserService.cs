namespace USMS.Core.Interfaces;

/// <summary>
/// Provides access to the currently authenticated user's claims from the HTTP context.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>Gets the authenticated user's unique identifier.</summary>
    string? UserId { get; }

    /// <summary>Gets the authenticated user's email address.</summary>
    string? Email { get; }

    /// <summary>Determines whether the current user belongs to the specified role.</summary>
    /// <param name="role">The role name to check.</param>
    /// <returns><c>true</c> if the user is in the role; otherwise, <c>false</c>.</returns>
    bool IsInRole(string role);
}
