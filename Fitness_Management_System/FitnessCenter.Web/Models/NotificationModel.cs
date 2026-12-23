using System;
using System.Collections.Generic;

namespace FitnessCenter.Web.Models
{
    public class NotificationModel
    {
        public int Id { get; set; }
        public string UserEmail { get; set; } = string.Empty;
        public int AppointmentId { get; set; }
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // Approved, Rejected, Cancelled
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
    }

    public class NotificationsData
    {
        public List<NotificationModel> Notifications { get; set; } = new();
    }
}
