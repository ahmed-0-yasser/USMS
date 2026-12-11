using USMS.Core.DTOs.Dashboard;

namespace USMS.Core.Interfaces
{
    /// <summary>
    /// Operational indicators for Manager and Admin (SRS section 4.8).
    /// </summary>
    public interface IDashboardService
    {
        /// <summary>Calculates the indicators from the current database records.</summary>
        Task<DashboardDto> GetAsync();
    }
}
