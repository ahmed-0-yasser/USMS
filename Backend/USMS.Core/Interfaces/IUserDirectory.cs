using USMS.Core.Common;

namespace USMS.Core.Interfaces
{
    /// <summary>
    /// Resolves the Student or Employee record that belongs to an authenticated user id,
    /// so controllers never trust identifiers sent by the client.
    /// </summary>
    public interface IUserDirectory
    {
        /// <summary>Returns the student id for the user, or null if the user is not a student.</summary>
        Task<int?> GetStudentIdAsync(string userId);

        /// <summary>Returns the employee id and department for the user, or null if the user is not an employee.</summary>
        Task<EmployeeInfo?> GetEmployeeAsync(string userId);
    }
}
