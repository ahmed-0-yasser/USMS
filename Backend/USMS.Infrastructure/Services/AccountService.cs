using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using USMS.Core.Common;
using USMS.Core.DTOs.Auth;
using USMS.Core.Entities;
using USMS.Core.Interfaces;
using USMS.Infrastructure.Persistence;

namespace USMS.Infrastructure.Services
{
    /// <summary>
    /// Implements sign-in, student registration and Admin account management on top of ASP.NET Core Identity.
    /// </summary>
    public class AccountService : IAccountService
    {
        private readonly UserManager<ApplicationUser> _users;
        private readonly RoleManager<IdentityRole> _roles;
        private readonly ApplicationDbContext _db;
        private readonly ITokenService _tokens;

        /// <summary>Creates the service.</summary>
        /// <param name="users">The Identity user manager.</param>
        /// <param name="roles">The Identity role manager.</param>
        /// <param name="db">The application database context.</param>
        /// <param name="tokens">The JWT token factory.</param>
        public AccountService(
            UserManager<ApplicationUser> users,
            RoleManager<IdentityRole> roles,
            ApplicationDbContext db,
            ITokenService tokens)
        {
            _users = users;
            _roles = roles;
            _db = db;
            _tokens = tokens;
        }

        private async Task EnsureRoleAsync(string role)
        {
            if (!await _roles.RoleExistsAsync(role))
                await _roles.CreateAsync(new IdentityRole(role));
        }

        private AuthResponseDto BuildResponse(ApplicationUser user, string role)
        {
            var (token, expires) = _tokens.CreateToken(user, role);
            return new AuthResponseDto
            {
                Token = token,
                ExpiresAt = expires,
                Role = role,
                FullName = user.FullName
            };
        }

        private static string Describe(IdentityResult result) =>
            string.Join(" ", result.Errors.Select(e => e.Description));

        /// <inheritdoc />
        public async Task<Result<AuthResponseDto>> LoginAsync(LoginDto dto)
        {
            var user = await _users.FindByEmailAsync(dto.Email);
            // The same message is returned for an unknown e-mail and a wrong password (NFR-02).
            if (user == null || !await _users.CheckPasswordAsync(user, dto.Password))
                return Result<AuthResponseDto>.Fail(ErrorKind.Unauthorized, "Invalid e-mail or password.");
            if (!string.Equals(user.AccountStatus, "Active", StringComparison.OrdinalIgnoreCase))
                return Result<AuthResponseDto>.Fail(ErrorKind.Forbidden, "This account is deactivated.");

            var role = (await _users.GetRolesAsync(user)).FirstOrDefault() ?? Roles.Student;
            return Result<AuthResponseDto>.Ok(BuildResponse(user, role));
        }

        /// <inheritdoc />
        public async Task<Result<AuthResponseDto>> RegisterStudentAsync(RegisterDto dto)
        {
            string number = dto.StudentNumber.Trim();
            if (await _db.Students.AnyAsync(s => s.StudentNumber == number))
                return Result<AuthResponseDto>.Fail(ErrorKind.Conflict, "This student number is already registered.");

            var user = new ApplicationUser
            {
                UserName = dto.Email.Trim(),
                Email = dto.Email.Trim(),
                FullName = dto.FullName.Trim(),
                AccountStatus = "Active"
            };

            var created = await _users.CreateAsync(user, dto.Password);
            if (!created.Succeeded)
                return Result<AuthResponseDto>.Fail(ErrorKind.Validation, Describe(created));

            try
            {
                await EnsureRoleAsync(Roles.Student);
                await _users.AddToRoleAsync(user, Roles.Student);
                _db.Students.Add(new Student { UserId = user.Id, StudentNumber = number, FullName = user.FullName });
                await _db.SaveChangesAsync();
            }
            catch
            {
                await _users.DeleteAsync(user); // do not leave an account without a student record
                throw;
            }

            return Result<AuthResponseDto>.Ok(BuildResponse(user, Roles.Student));
        }

        /// <inheritdoc />
        public async Task<Result<UserSummaryDto>> CreateStaffAsync(CreateStaffDto dto)
        {
            if (dto.Role != Roles.Employee && dto.Role != Roles.Manager && dto.Role != Roles.Admin)
                return Result<UserSummaryDto>.Fail(ErrorKind.Validation, "Role must be Employee, Manager or Admin.");

            if (dto.Role == Roles.Employee)
            {
                if (dto.DepartmentId == null)
                    return Result<UserSummaryDto>.Fail(ErrorKind.Validation, "An employee must belong to a department.");
                var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == dto.DepartmentId);
                if (department == null || !department.IsActive)
                    return Result<UserSummaryDto>.Fail(ErrorKind.Validation, "Department not found or inactive.");
            }

            var user = new ApplicationUser
            {
                UserName = dto.Email.Trim(),
                Email = dto.Email.Trim(),
                FullName = dto.FullName.Trim(),
                AccountStatus = "Active"
            };
            var created = await _users.CreateAsync(user, dto.Password);
            if (!created.Succeeded)
                return Result<UserSummaryDto>.Fail(ErrorKind.Validation, Describe(created));

            try
            {
                await EnsureRoleAsync(dto.Role);
                await _users.AddToRoleAsync(user, dto.Role);
                if (dto.Role == Roles.Employee)
                {
                    _db.Employees.Add(new Employee
                    {
                        UserId = user.Id,
                        FullName = user.FullName,
                        DepartmentId = dto.DepartmentId!.Value
                    });
                    await _db.SaveChangesAsync();
                }
            }
            catch
            {
                await _users.DeleteAsync(user);
                throw;
            }

            return Result<UserSummaryDto>.Ok(new UserSummaryDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = dto.Role,
                AccountStatus = user.AccountStatus
            });
        }

        /// <inheritdoc />
        public async Task<IEnumerable<UserSummaryDto>> GetUsersAsync()
        {
            var users = await _users.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync();
            var list = new List<UserSummaryDto>();
            foreach (var u in users)
            {
                var role = (await _users.GetRolesAsync(u)).FirstOrDefault() ?? string.Empty;
                list.Add(new UserSummaryDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email ?? string.Empty,
                    Role = role,
                    AccountStatus = u.AccountStatus
                });
            }
            return list;
        }

        /// <inheritdoc />
        public async Task<Result> SetStatusAsync(string userId, string accountStatus)
        {
            if (accountStatus != "Active" && accountStatus != "Inactive")
                return Result.Fail(ErrorKind.Validation, "AccountStatus must be Active or Inactive.");

            var user = await _users.FindByIdAsync(userId);
            if (user == null)
                return Result.Fail(ErrorKind.NotFound, "User not found.");

            user.AccountStatus = accountStatus;
            var updated = await _users.UpdateAsync(user);
            return updated.Succeeded ? Result.Ok() : Result.Fail(ErrorKind.Validation, Describe(updated));
        }
    }
}
