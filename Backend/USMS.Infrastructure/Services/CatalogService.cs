using Microsoft.EntityFrameworkCore;
using USMS.Core.Common;
using USMS.Core.DTOs.Catalog;
using USMS.Core.Entities;
using USMS.Core.Interfaces;
using USMS.Infrastructure.Persistence;

namespace USMS.Infrastructure.Services
{
    /// <summary>
    /// Implements department, service and service-information management.
    /// Deactivation is used instead of deletion so historical records are preserved (FR-010, BR-12).
    /// </summary>
    public class CatalogService : ICatalogService
    {
        private readonly ApplicationDbContext _db;

        /// <summary>Creates the service.</summary>
        /// <param name="db">The application database context.</param>
        public CatalogService(ApplicationDbContext db)
        {
            _db = db;
        }

        private static IQueryable<ServiceDto> Project(IQueryable<Service> q) =>
            q.Select(s => new ServiceDto
            {
                Id = s.Id,
                Name = s.Name,
                DepartmentId = s.DepartmentId,
                DepartmentName = s.Department.Name,
                IsActive = s.IsActive,
                SupportsAppointments = s.SupportsAppointments,
                Description = s.ServiceInformation != null ? s.ServiceInformation.Description : string.Empty
            });

        /// <inheritdoc />
        public async Task<IEnumerable<ServiceDto>> GetServicesAsync(bool includeInactive)
        {
            var q = _db.Services.AsNoTracking().AsQueryable();
            if (!includeInactive)
                q = q.Where(s => s.IsActive);
            return await Project(q).OrderBy(s => s.Name).ToListAsync();
        }

        /// <inheritdoc />
        public async Task<Result<ServiceDto>> GetServiceAsync(int id, bool includeInactive)
        {
            var q = _db.Services.AsNoTracking().Where(s => s.Id == id);
            if (!includeInactive)
                q = q.Where(s => s.IsActive);
            var dto = await Project(q).FirstOrDefaultAsync();
            return dto == null
                ? Result<ServiceDto>.Fail(ErrorKind.NotFound, "Service not found.")
                : Result<ServiceDto>.Ok(dto);
        }

        /// <inheritdoc />
        public async Task<Result<ServiceInfoDto>> GetInformationAsync(int serviceId, bool includeInactive)
        {
            bool exists = await _db.Services.AsNoTracking()
                .AnyAsync(s => s.Id == serviceId && (includeInactive || s.IsActive));
            if (!exists)
                return Result<ServiceInfoDto>.Fail(ErrorKind.NotFound, "Service not found.");

            var info = await _db.ServiceInformations.AsNoTracking()
                .Where(i => i.ServiceId == serviceId)
                .Select(i => new ServiceInfoDto
                {
                    Description = i.Description,
                    EligibilityConditions = i.EligibilityConditions,
                    RequiredDocuments = i.RequiredDocuments,
                    Instructions = i.Instructions,
                    ExpectedProcessingDuration = i.ExpectedProcessingDuration
                })
                .FirstOrDefaultAsync();

            return Result<ServiceInfoDto>.Ok(info ?? new ServiceInfoDto());
        }

        /// <inheritdoc />
        public async Task<Result<ServiceInfoDto>> UpdateInformationAsync(int serviceId, ServiceInfoDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Description))
                return Result<ServiceInfoDto>.Fail(ErrorKind.Validation, "A description is required.");

            var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == serviceId);
            if (service == null)
                return Result<ServiceInfoDto>.Fail(ErrorKind.NotFound, "Service not found.");

            var info = await _db.ServiceInformations.FirstOrDefaultAsync(i => i.ServiceId == serviceId);
            if (info == null)
            {
                info = new ServiceInformation { ServiceId = serviceId };
                _db.ServiceInformations.Add(info);
            }

            info.Description = dto.Description.Trim();
            info.EligibilityConditions = (dto.EligibilityConditions ?? string.Empty).Trim();
            info.RequiredDocuments = (dto.RequiredDocuments ?? string.Empty).Trim();
            info.Instructions = (dto.Instructions ?? string.Empty).Trim();
            info.ExpectedProcessingDuration = (dto.ExpectedProcessingDuration ?? string.Empty).Trim();
            await _db.SaveChangesAsync();

            return Result<ServiceInfoDto>.Ok(dto);
        }

        /// <inheritdoc />
        public async Task<Result<ServiceDto>> CreateServiceAsync(UpsertServiceDto dto)
        {
            var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == dto.DepartmentId);
            if (department == null)
                return Result<ServiceDto>.Fail(ErrorKind.Validation, "Department not found.");

            string name = dto.Name.Trim();
            if (await _db.Services.AnyAsync(s => s.DepartmentId == dto.DepartmentId && s.Name == name))
                return Result<ServiceDto>.Fail(ErrorKind.Conflict, "This department already has a service with that name.");

            var service = new Service
            {
                Name = name,
                DepartmentId = dto.DepartmentId,
                IsActive = dto.IsActive,
                SupportsAppointments = dto.SupportsAppointments
            };
            _db.Services.Add(service);
            await _db.SaveChangesAsync();

            return await GetServiceAsync(service.Id, true);
        }

        /// <inheritdoc />
        public async Task<Result<ServiceDto>> UpdateServiceAsync(int id, UpsertServiceDto dto)
        {
            var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == id);
            if (service == null)
                return Result<ServiceDto>.Fail(ErrorKind.NotFound, "Service not found.");
            if (!await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId))
                return Result<ServiceDto>.Fail(ErrorKind.Validation, "Department not found.");

            service.Name = dto.Name.Trim();
            service.DepartmentId = dto.DepartmentId;
            service.IsActive = dto.IsActive;
            service.SupportsAppointments = dto.SupportsAppointments;
            await _db.SaveChangesAsync();

            return await GetServiceAsync(id, true);
        }

        private static DepartmentDto ToDto(Department d) => new DepartmentDto
        {
            Id = d.Id,
            Name = d.Name,
            Description = d.Description,
            IsActive = d.IsActive
        };

        /// <inheritdoc />
        public async Task<IEnumerable<DepartmentDto>> GetDepartmentsAsync()
        {
            var list = await _db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
            return list.Select(ToDto).ToList();
        }

        /// <inheritdoc />
        public async Task<Result<DepartmentDto>> CreateDepartmentAsync(UpsertDepartmentDto dto)
        {
            string name = dto.Name.Trim();
            if (await _db.Departments.AnyAsync(d => d.Name == name))
                return Result<DepartmentDto>.Fail(ErrorKind.Conflict, "A department with that name already exists.");

            var department = new Department
            {
                Name = name,
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                IsActive = dto.IsActive
            };
            _db.Departments.Add(department);
            await _db.SaveChangesAsync();
            return Result<DepartmentDto>.Ok(ToDto(department));
        }

        /// <inheritdoc />
        public async Task<Result<DepartmentDto>> UpdateDepartmentAsync(int id, UpsertDepartmentDto dto)
        {
            var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id);
            if (department == null)
                return Result<DepartmentDto>.Fail(ErrorKind.NotFound, "Department not found.");

            string name = dto.Name.Trim();
            if (await _db.Departments.AnyAsync(d => d.Id != id && d.Name == name))
                return Result<DepartmentDto>.Fail(ErrorKind.Conflict, "A department with that name already exists.");

            department.Name = name;
            department.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            department.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return Result<DepartmentDto>.Ok(ToDto(department));
        }
    }
}
