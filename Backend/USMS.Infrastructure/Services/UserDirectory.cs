using Microsoft.EntityFrameworkCore;
using USMS.Core.Common;
using USMS.Core.Interfaces;
using USMS.Infrastructure.Persistence;

namespace USMS.Infrastructure.Services
{
    /// <summary>
    /// Finds the Student or Employee record of an authenticated user.
    /// </summary>
    public class UserDirectory : IUserDirectory
    {
        private readonly ApplicationDbContext _db;

        /// <summary>Creates the directory.</summary>
        /// <param name="db">The application database context.</param>
        public UserDirectory(ApplicationDbContext db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<int?> GetStudentIdAsync(string userId)
        {
            return await _db.Students.AsNoTracking()
                .Where(s => s.UserId == userId)
                .Select(s => (int?)s.Id)
                .FirstOrDefaultAsync();
        }

        /// <inheritdoc />
        public async Task<EmployeeInfo?> GetEmployeeAsync(string userId)
        {
            return await _db.Employees.AsNoTracking()
                .Where(e => e.UserId == userId)
                .Select(e => new EmployeeInfo(e.Id, e.DepartmentId))
                .FirstOrDefaultAsync();
        }
    }
}
