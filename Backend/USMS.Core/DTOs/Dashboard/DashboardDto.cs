namespace USMS.Core.DTOs.Dashboard
{
    /// <summary>Operational indicators calculated from real data (FR-053).</summary>
    public class DashboardDto
    {
        /// <summary>Requests that are Submitted, Under Review, Approved or Ready.</summary>
        public int RequestsInProgress { get; set; }
        /// <summary>Requests that are Completed.</summary>
        public int RequestsCompleted { get; set; }
        /// <summary>Non-cancelled appointments starting today (UTC).</summary>
        public int AppointmentsToday { get; set; }
        /// <summary>Complaints that are not yet Resolved.</summary>
        public int ComplaintsOpen { get; set; }
        /// <summary>Complaints that are Resolved.</summary>
        public int ComplaintsResolved { get; set; }
    }
}
