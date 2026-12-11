using Microsoft.EntityFrameworkCore;
using USMS.Core.Common;
using USMS.Core.DTOs.Dashboard;
using USMS.Core.Interfaces;
using USMS.Infrastructure.Persistence;

namespace USMS.Infrastructure.Services
{
    /// <summary>
    /// Calculates dashboard indicators from the real database records, never from hard-coded values (FR-053).
    /// </summary>
    public class DashboardService : IDashboardService
    {
        private static readonly string[] InProgress = { "Submitted", "Under Review", "Approved", "Ready" };
        private readonly ApplicationDbContext _db;

        /// <summary>Creates the service.</summary>
        /// <param name="db">The application database context.</param>
        public DashboardService(ApplicationDbContext db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<DashboardDto> GetAsync()
        {
            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);

            return new DashboardDto
            {
                RequestsInProgress = await _db.ServiceRequests.CountAsync(r => InProgress.Contains(r.Status)),
                RequestsCompleted = await _db.ServiceRequests.CountAsync(r => r.Status == "Completed"),
                AppointmentsToday = await _db.Appointments.CountAsync(a =>
                    a.Status != AppointmentStatuses.Cancelled &&
                    a.AppointmentSlot.StartTime >= today &&
                    a.AppointmentSlot.StartTime < tomorrow),
                ComplaintsOpen = await _db.Complaints.CountAsync(c => c.Status != ComplaintStatuses.Resolved),
                ComplaintsResolved = await _db.Complaints.CountAsync(c => c.Status == ComplaintStatuses.Resolved)
            };
        }
    }
}
