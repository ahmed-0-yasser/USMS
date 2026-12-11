using System.ComponentModel.DataAnnotations;

namespace USMS.Core.DTOs.Auth
{
    /// <summary>Credentials used to sign in (FR-001).</summary>
    public class LoginDto
    {
        /// <summary>The account e-mail address.</summary>
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        /// <summary>The account password.</summary>
        [Required]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>Data required for a student to create an account.</summary>
    public class RegisterDto
    {
        /// <summary>The student's full name.</summary>
        [Required, MaxLength(150)]
        public string FullName { get; set; } = string.Empty;

        /// <summary>The unique university student number.</summary>
        [Required, MaxLength(50)]
        public string StudentNumber { get; set; } = string.Empty;

        /// <summary>The account e-mail address.</summary>
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        /// <summary>The account password (at least 8 characters, with upper/lower case, a digit and a symbol).</summary>
        [Required, MinLength(8)]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>The result of a successful sign-in.</summary>
    public class AuthResponseDto
    {
        /// <summary>The JWT bearer token.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>When the token expires (UTC).</summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>The role of the signed-in user (FR-003).</summary>
        public string Role { get; set; } = string.Empty;

        /// <summary>The display name of the signed-in user.</summary>
        public string FullName { get; set; } = string.Empty;
    }

    /// <summary>Data used by an Admin to create an Employee, Manager or Admin account (FR-004).</summary>
    public class CreateStaffDto
    {
        /// <summary>The person's full name.</summary>
        [Required, MaxLength(150)]
        public string FullName { get; set; } = string.Empty;

        /// <summary>The account e-mail address.</summary>
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        /// <summary>The initial password.</summary>
        [Required, MinLength(8)]
        public string Password { get; set; } = string.Empty;

        /// <summary>One of Employee, Manager or Admin.</summary>
        [Required]
        public string Role { get; set; } = string.Empty;

        /// <summary>The department the employee belongs to. Required for the Employee role (FR-005).</summary>
        public int? DepartmentId { get; set; }
    }

    /// <summary>A short description of a user account.</summary>
    public class UserSummaryDto
    {
        /// <summary>The user identifier.</summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>The display name.</summary>
        public string FullName { get; set; } = string.Empty;
        /// <summary>The e-mail address.</summary>
        public string Email { get; set; } = string.Empty;
        /// <summary>The user's role.</summary>
        public string Role { get; set; } = string.Empty;
        /// <summary>Active or Inactive.</summary>
        public string AccountStatus { get; set; } = string.Empty;
    }

    /// <summary>Data used to activate or deactivate an account.</summary>
    public class SetAccountStatusDto
    {
        /// <summary>Either Active or Inactive.</summary>
        [Required]
        public string AccountStatus { get; set; } = string.Empty;
    }
}
