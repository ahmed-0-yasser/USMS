namespace USMS.API.Security
{
    /// <summary>
    /// Settings for signing and validating JWT access tokens, bound from the "Jwt" configuration section.
    /// </summary>
    public class JwtSettings
    {
        /// <summary>The token issuer.</summary>
        public string Issuer { get; set; } = "USMS";

        /// <summary>The token audience.</summary>
        public string Audience { get; set; } = "USMS.Clients";

        /// <summary>The symmetric signing key (at least 32 characters). Keep the real value out of source control.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>How long a token stays valid.</summary>
        public int ExpiryMinutes { get; set; } = 120;
    }
}
