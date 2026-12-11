using USMS.Core.Common;
using USMS.Core.DTOs.Catalog;

namespace USMS.Core.Interfaces
{
    /// <summary>
    /// Departments, services and service information (SRS sections 4.2 and 4.3).
    /// </summary>
    public interface ICatalogService
    {
        /// <summary>Lists services. Inactive services are included only when <paramref name="includeInactive"/> is true.</summary>
        Task<IEnumerable<ServiceDto>> GetServicesAsync(bool includeInactive);

        /// <summary>Gets one service.</summary>
        Task<Result<ServiceDto>> GetServiceAsync(int id, bool includeInactive);

        /// <summary>Gets the information and requirements of a service (FR-016).</summary>
        Task<Result<ServiceInfoDto>> GetInformationAsync(int serviceId, bool includeInactive);

        /// <summary>Creates or replaces the information of a service (FR-011 to FR-015).</summary>
        Task<Result<ServiceInfoDto>> UpdateInformationAsync(int serviceId, ServiceInfoDto dto);

        /// <summary>Creates a service (FR-007).</summary>
        Task<Result<ServiceDto>> CreateServiceAsync(UpsertServiceDto dto);

        /// <summary>Updates a service, including activation (FR-007, FR-008, FR-009).</summary>
        Task<Result<ServiceDto>> UpdateServiceAsync(int id, UpsertServiceDto dto);

        /// <summary>Lists all departments.</summary>
        Task<IEnumerable<DepartmentDto>> GetDepartmentsAsync();

        /// <summary>Creates a department (FR-006).</summary>
        Task<Result<DepartmentDto>> CreateDepartmentAsync(UpsertDepartmentDto dto);

        /// <summary>Updates a department, including activation (FR-006).</summary>
        Task<Result<DepartmentDto>> UpdateDepartmentAsync(int id, UpsertDepartmentDto dto);
    }
}
