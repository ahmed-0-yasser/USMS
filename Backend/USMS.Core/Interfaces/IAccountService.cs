using USMS.Core.Common;
using USMS.Core.DTOs.Auth;

namespace USMS.Core.Interfaces
{
    /// <summary>
    /// Authentication and account management (SRS section 4.1).
    /// </summary>
    public interface IAccountService
    {
        /// <summary>Validates credentials and returns a JWT with the user's role (FR-001, FR-003).</summary>
        Task<Result<AuthResponseDto>> LoginAsync(LoginDto dto);

        /// <summary>Creates a student account, its Student record and assigns the Student role.</summary>
        Task<Result<AuthResponseDto>> RegisterStudentAsync(RegisterDto dto);

        /// <summary>Creates an Employee, Manager or Admin account (FR-004, FR-005).</summary>
        Task<Result<UserSummaryDto>> CreateStaffAsync(CreateStaffDto dto);

        /// <summary>Lists all user accounts with their roles.</summary>
        Task<IEnumerable<UserSummaryDto>> GetUsersAsync();

        /// <summary>Activates or deactivates an account (FR-004).</summary>
        Task<Result> SetStatusAsync(string userId, string accountStatus);
    }
}
