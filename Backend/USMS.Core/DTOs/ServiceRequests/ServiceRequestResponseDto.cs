namespace USMS.Core.DTOs.ServiceRequests
{
    /// <summary>
    /// Represents the summary information returned for a student service request.
    /// </summary>
    public class ServiceRequestResponseDto
    {
        /// <summary>
        /// Gets or sets the unique identifier of the service request.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the type of the service request.
        /// </summary>
        public string RequestType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the requested service.
        /// </summary>
        public string ServiceName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the current status of the service request.
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date and time when the request was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the request was last updated, if applicable.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Gets or sets the reason the request was rejected, if applicable.
        /// </summary>
        public string? RejectionReason { get; set; }

        /// <summary>
        /// Gets or sets the full name of the student who submitted the request (filled for staff lists).
        /// </summary>
        public string StudentName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the type of certificate requested, if applicable.
        /// </summary>
        public string? CertificateType { get; set; }

        /// <summary>
        /// Gets or sets the purpose the student stated for the request.
        /// </summary>
        public string Purpose { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the academic year stated by the student, if applicable.
        /// </summary>
        public string? AcademicYear { get; set; }

        /// <summary>
        /// Gets or sets the semester stated by the student, if applicable.
        /// </summary>
        public string? Semester { get; set; }

        /// <summary>
        /// Gets or sets the notes the student added to the request, if any.
        /// </summary>
        public string? Notes { get; set; }

        /// <summary>
        /// Gets or sets the full name of the employee the request is assigned to, if any.
        /// </summary>
        public string? AssignedEmployeeName { get; set; }
    }
}
