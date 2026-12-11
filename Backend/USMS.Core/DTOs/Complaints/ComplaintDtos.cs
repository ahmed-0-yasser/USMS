using System.ComponentModel.DataAnnotations;

namespace USMS.Core.DTOs.Complaints
{
    /// <summary>Data used by a student to submit a general complaint (FR-043).</summary>
    public class CreateComplaintDto
    {
        /// <summary>A short title.</summary>
        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;
        /// <summary>The complaint details.</summary>
        [Required, MaxLength(700)]
        public string Description { get; set; } = string.Empty;
        /// <summary>The complaint category.</summary>
        [Required, MaxLength(100)]
        public string Category { get; set; } = string.Empty;
    }

    /// <summary>A complaint as returned by the API.</summary>
    public class ComplaintDto
    {
        /// <summary>The complaint identifier.</summary>
        public int Id { get; set; }
        /// <summary>The title.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>The details.</summary>
        public string Description { get; set; } = string.Empty;
        /// <summary>The category.</summary>
        public string Category { get; set; } = string.Empty;
        /// <summary>Submitted, Under Investigation or Resolved.</summary>
        public string Status { get; set; } = string.Empty;
        /// <summary>The student's name.</summary>
        public string StudentName { get; set; } = string.Empty;
        /// <summary>The responsible department, or null until one is assigned.</summary>
        public int? ResponsibleDepartmentId { get; set; }
        /// <summary>The responsible department name.</summary>
        public string? ResponsibleDepartmentName { get; set; }
        /// <summary>Creation time (UTC) (FR-048).</summary>
        public DateTime CreatedAt { get; set; }
        /// <summary>Last update time (UTC) (FR-048).</summary>
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>Data used to change a complaint's status (FR-047).</summary>
    public class UpdateComplaintStatusDto
    {
        /// <summary>The new status.</summary>
        [Required]
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>Data used to assign the responsible department (FR-045).</summary>
    public class AssignComplaintDto
    {
        /// <summary>The department that will handle the complaint.</summary>
        [Range(1, int.MaxValue)]
        public int DepartmentId { get; set; }
    }
}
