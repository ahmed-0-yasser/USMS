using USMS.Core.Entities;

namespace USMS.Core.Interfaces
{
    /// <summary>Creates signed JWT access tokens.</summary>
    public interface ITokenService
    {
        /// <summary>Creates a token for the user carrying the id, name, e-mail and role claims.</summary>
        /// <param name="user">The authenticated user.</param>
        /// <param name="role">The user's role.</param>
        /// <returns>The serialized token and its expiry time (UTC).</returns>
        (string Token, DateTime ExpiresAt) CreateToken(ApplicationUser user, string role);
    }
}
