using System.ComponentModel.DataAnnotations;

namespace USMS.Core.DTOs.Catalog
{
    /// <summary>A service shown in the catalog.</summary>
    public class ServiceDto
    {
        /// <summary>The service identifier.</summary>
        public int Id { get; set; }
        /// <summary>The service name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>The owning department identifier.</summary>
        public int DepartmentId { get; set; }
        /// <summary>The owning department name.</summary>
        public string DepartmentName { get; set; } = string.Empty;
        /// <summary>Whether new requests or bookings are accepted (FR-009).</summary>
        public bool IsActive { get; set; }
        /// <summary>Whether the service supports appointments (FR-008).</summary>
        public bool SupportsAppointments { get; set; }
        /// <summary>A short description taken from the service information.</summary>
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>Service information and requirements (FR-011 to FR-015).</summary>
    public class ServiceInfoDto
    {
        /// <summary>What the service is.</summary>
        [Required, MaxLength(2000)]
        public string Description { get; set; } = string.Empty;
        /// <summary>Who is eligible.</summary>
        public string EligibilityConditions { get; set; } = string.Empty;
        /// <summary>Documents the student must provide.</summary>
        public string RequiredDocuments { get; set; } = string.Empty;
        /// <summary>Steps the student should follow.</summary>
        public string Instructions { get; set; } = string.Empty;
        /// <summary>Optional expected processing time.</summary>
        public string ExpectedProcessingDuration { get; set; } = string.Empty;
    }

    /// <summary>Data used by an Admin to create or update a service (FR-007).</summary>
    public class UpsertServiceDto
    {
        /// <summary>The service name.</summary>
        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;
        /// <summary>The owning department.</summary>
        [Range(1, int.MaxValue)]
        public int DepartmentId { get; set; }
        /// <summary>Whether the service is active.</summary>
        public bool IsActive { get; set; } = true;
        /// <summary>Whether the service supports appointments.</summary>
        public bool SupportsAppointments { get; set; }
    }

    /// <summary>A department.</summary>
    public class DepartmentDto
    {
        /// <summary>The department identifier.</summary>
        public int Id { get; set; }
        /// <summary>The department name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>An optional description.</summary>
        public string? Description { get; set; }
        /// <summary>Whether the department is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>Data used by an Admin to create or update a department (FR-006).</summary>
    public class UpsertDepartmentDto
    {
        /// <summary>The department name.</summary>
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        /// <summary>An optional description.</summary>
        [MaxLength(500)]
        public string? Description { get; set; }
        /// <summary>Whether the department is active.</summary>
        public bool IsActive { get; set; } = true;
    }
}
