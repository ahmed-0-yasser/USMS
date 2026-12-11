using Microsoft.EntityFrameworkCore;
using USMS.Core.Common;
using USMS.Core.Entities;
using USMS.Infrastructure.Services;

namespace USMS.Tests
{
    /// <summary>
    /// Tests notification ownership (FR-052) and dashboard figures taken from real data (FR-053).
    /// </summary>
    public class NotificationAndDashboardTests
    {
        /// <summary>A user only sees their own notifications.</summary>
        [Fact]
        public async Task GetMyNotificationsAsync_ReturnsOnlyOwnNotifications()
        {
            using var db = TestDb.Create();
            db.Notifications.AddRange(
                new Notification { UserId = "a", Title = "1", Message = "m" },
                new Notification { UserId = "b", Title = "2", Message = "m" });
            await db.SaveChangesAsync();

            var result = (await new NotificationService(db).GetMyNotificationsAsync("a")).ToList();

            Assert.Single(result);
        }

        /// <summary>A user cannot mark someone else's notification as read.</summary>
        [Fact]
        public async Task MarkReadAsync_OtherUsersNotification_ReturnsNotFound()
        {
            using var db = TestDb.Create();
            var n = new Notification { UserId = "b", Title = "t", Message = "m" };
            db.Notifications.Add(n);
            await db.SaveChangesAsync();

            var result = await new NotificationService(db).MarkReadAsync("a", n.Id);

            Assert.Equal(ErrorKind.NotFound, result.Error);
            Assert.False((await db.Notifications.FirstAsync()).IsRead);
        }

        /// <summary>Mark-all-read affects only the caller's notifications.</summary>
        [Fact]
        public async Task MarkAllReadAsync_OnlyAffectsCurrentUser()
        {
            using var db = TestDb.Create();
            db.Notifications.AddRange(
                new Notification { UserId = "a", Title = "1", Message = "m" },
                new Notification { UserId = "a", Title = "2", Message = "m" },
                new Notification { UserId = "b", Title = "3", Message = "m" });
            await db.SaveChangesAsync();

            await new NotificationService(db).MarkAllReadAsync("a");

            Assert.Equal(2, await db.Notifications.CountAsync(x => x.UserId == "a" && x.IsRead));
            Assert.Equal(0, await db.Notifications.CountAsync(x => x.UserId == "b" && x.IsRead));
        }

        /// <summary>The dashboard counts requests, appointments and complaints from the database.</summary>
        [Fact]
        public async Task GetAsync_CountsRealData()
        {
            using var db = TestDb.Create();
            TestDb.AddStudent(db, 1);
            var slot = TestDb.AddSlot(db, TestDb.AddService(db), 1);
            db.ServiceRequests.AddRange(
                new ServiceRequest { Id = 1, StudentId = 1, ServiceId = 1, Status = "Submitted", RequestType = "x", Purpose = "p" },
                new ServiceRequest { Id = 2, StudentId = 1, ServiceId = 1, Status = "Under Review", RequestType = "x", Purpose = "p" },
                new ServiceRequest { Id = 3, StudentId = 1, ServiceId = 1, Status = "Completed", RequestType = "x", Purpose = "p" },
                new ServiceRequest { Id = 4, StudentId = 1, ServiceId = 1, Status = "Cancelled", RequestType = "x", Purpose = "p" });
            db.Complaints.AddRange(
                new Complaint { Id = 1, StudentId = 1, Title = "t", Description = "d", Category = "c", Status = ComplaintStatuses.Submitted },
                new Complaint { Id = 2, StudentId = 1, Title = "t", Description = "d", Category = "c", Status = ComplaintStatuses.Resolved });
            await db.SaveChangesAsync();

            var result = await new DashboardService(db).GetAsync();

            Assert.Equal(2, result.RequestsInProgress);
            Assert.Equal(1, result.RequestsCompleted);
            Assert.Equal(1, result.ComplaintsOpen);
            Assert.Equal(1, result.ComplaintsResolved);
        }
    }
}
