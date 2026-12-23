using Microsoft.EntityFrameworkCore;
using FitnessCenter.Web.Data;
using FitnessCenter.Web.Data.Entities;
using FitnessCenter.Web.Models;

namespace FitnessCenter.Web.Services
{
    public class NotificationService
    {
        private readonly FitnessDbContext _context;

        public NotificationService(FitnessDbContext context)
        {
            _context = context;
        }

        public void CreateNotification(string userEmail, int appointmentId, string message, string type)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == userEmail.ToLower());
            if (user == null) return;

            var notification = new Notification
            {
                UserId = user.Id,
                AppointmentId = appointmentId > 0 ? appointmentId : null,
                Message = message,
                Type = type,
                CreatedAt = DateTime.UtcNow,
                IsRead = false
            };

            _context.Notifications.Add(notification);
            _context.SaveChanges();
        }

        public List<NotificationModel> GetUnreadNotifications(string userEmail)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == userEmail.ToLower());
            if (user == null) return new List<NotificationModel>();

            return _context.Notifications
                .Where(n => n.UserId == user.Id && !n.IsRead)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => MapToNotificationModel(n, userEmail))
                .ToList();
        }

        public int GetUnreadCount(string userEmail)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == userEmail.ToLower());
            if (user == null) return 0;

            return _context.Notifications.Count(n => n.UserId == user.Id && !n.IsRead);
        }

        public List<NotificationModel> GetNewNotificationsSince(string userEmail, DateTime since)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == userEmail.ToLower());
            if (user == null) return new List<NotificationModel>();

            var sinceUtc = since.Kind == DateTimeKind.Utc ? since : since.ToUniversalTime();

            return _context.Notifications
                .Where(n => n.UserId == user.Id && !n.IsRead && n.CreatedAt > sinceUtc)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => MapToNotificationModel(n, userEmail))
                .ToList();
        }

        public void ClearAllNotifications(string userEmail)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == userEmail.ToLower());
            if (user == null) return;

            var notifications = _context.Notifications.Where(n => n.UserId == user.Id);
            _context.Notifications.RemoveRange(notifications);
            _context.SaveChanges();
        }

        private static NotificationModel MapToNotificationModel(Notification n, string userEmail)
        {
            return new NotificationModel
            {
                Id = n.Id,
                UserEmail = userEmail,
                AppointmentId = n.AppointmentId ?? 0,
                Message = n.Message,
                Type = n.Type,
                CreatedAt = n.CreatedAt,
                IsRead = n.IsRead
            };
        }
    }
}
