namespace USMS.Core.Common
{
    /// <summary>Names of the four system roles (SRS section 3).</summary>
    public static class Roles
    {
        /// <summary>A university student.</summary>
        public const string Student = "Student";
        /// <summary>A department employee.</summary>
        public const string Employee = "Employee";
        /// <summary>A manager who monitors operations.</summary>
        public const string Manager = "Manager";
        /// <summary>A system administrator.</summary>
        public const string Admin = "Admin";

        /// <summary>All roles.</summary>
        public static readonly string[] All = { Student, Employee, Manager, Admin };
    }

    /// <summary>Allowed appointment statuses (FR-038).</summary>
    public static class AppointmentStatuses
    {
        /// <summary>The appointment is reserved.</summary>
        public const string Booked = "Booked";
        /// <summary>The student's attendance was recorded.</summary>
        public const string CheckedIn = "CheckedIn";
        /// <summary>The service for the appointment was completed.</summary>
        public const string Completed = "Completed";
        /// <summary>The appointment was cancelled and no longer uses capacity.</summary>
        public const string Cancelled = "Cancelled";
        /// <summary>The student did not attend.</summary>
        public const string NoShow = "NoShow";
    }

    /// <summary>Allowed complaint statuses (FR-046).</summary>
    public static class ComplaintStatuses
    {
        /// <summary>The complaint was submitted.</summary>
        public const string Submitted = "Submitted";
        /// <summary>The complaint is being investigated.</summary>
        public const string UnderInvestigation = "Under Investigation";
        /// <summary>The complaint was resolved.</summary>
        public const string Resolved = "Resolved";
    }

    /// <summary>Notification categories used for the Type column.</summary>
    public static class NotificationTypes
    {
        /// <summary>Request status changes.</summary>
        public const string Request = "Request";
        /// <summary>Appointment confirmation or cancellation.</summary>
        public const string Appointment = "Appointment";
        /// <summary>Complaint updates.</summary>
        public const string Complaint = "Complaint";
    }

    /// <summary>The identity of the employee behind the current request.</summary>
    /// <param name="Id">The employee id.</param>
    /// <param name="DepartmentId">The employee's department id.</param>
    public record EmployeeInfo(int Id, int DepartmentId);
}
