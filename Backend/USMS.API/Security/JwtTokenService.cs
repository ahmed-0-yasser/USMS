using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using USMS.Core.Entities;
using USMS.Core.Interfaces;

namespace USMS.API.Security
{
    /// <summary>
    /// Creates signed JWT access tokens that carry the user id, name, e-mail and role.
    /// </summary>
    public class JwtTokenService : ITokenService
    {
        private readonly JwtSettings _settings;

        /// <summary>Creates the service.</summary>
        /// <param name="options">The JWT settings.</param>
        public JwtTokenService(IOptions<JwtSettings> options)
        {
            _settings = options.Value;
        }

        /// <inheritdoc />
        public (string Token, DateTime ExpiresAt) CreateToken(ApplicationUser user, string role)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
                new Claim(ClaimTypes.Role, role)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expires = DateTime.UtcNow.AddMinutes(_settings.ExpiryMinutes);

            var token = new JwtSecurityToken(
                issuer: _settings.Issuer,
                audience: _settings.Audience,
                claims: claims,
                expires: expires,
                signingCredentials: credentials);

            return (new JwtSecurityTokenHandler().WriteToken(token), expires);
        }
    }
}
