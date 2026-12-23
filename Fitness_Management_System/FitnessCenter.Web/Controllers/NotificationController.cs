using Microsoft.AspNetCore.Mvc;
using FitnessCenter.Web.Services;
using FitnessCenter.Web.Filters;

namespace FitnessCenter.Web.Controllers
{
    [RoleAuthorize("Member")]
    public class NotificationController : Controller
    {
        private readonly NotificationService _notificationService;

        public NotificationController(NotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        /// <summary>
        /// Okunmamış bildirimleri getirir (dropdown için)
        /// </summary>
        [HttpGet]
        public IActionResult GetUnread()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var notifications = _notificationService.GetUnreadNotifications(userEmail);
            
            return Json(new
            {
                count = notifications.Count,
                notifications = notifications.Select(n => new
                {
                    id = n.Id,
                    appointmentId = n.AppointmentId,
                    message = n.Message,
                    type = n.Type,
                    createdAt = n.CreatedAt.ToString("HH:mm"),
                    createdAtFull = n.CreatedAt.ToString("dd.MM.yyyy HH:mm")
                })
            });
        }

        /// <summary>
        /// Okunmamış bildirim sayısını döner (badge için)
        /// </summary>
        [HttpGet]
        public IActionResult GetCount()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var count = _notificationService.GetUnreadCount(userEmail);
            return Json(new { count });
        }

        /// <summary>
        /// Belirli bir tarihten sonra oluşturulmuş yeni bildirimleri getirir (polling için)
        /// </summary>
        [HttpGet]
        public IActionResult CheckNew(long since)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var sinceDate = DateTimeOffset.FromUnixTimeMilliseconds(since).LocalDateTime;
            var newNotifications = _notificationService.GetNewNotificationsSince(userEmail, sinceDate);
            
            return Json(new
            {
                hasNew = newNotifications.Any(),
                count = _notificationService.GetUnreadCount(userEmail),
                notifications = newNotifications.Select(n => new
                {
                    id = n.Id,
                    appointmentId = n.AppointmentId,
                    message = n.Message,
                    type = n.Type,
                    createdAt = n.CreatedAt.ToString("HH:mm")
                })
            });
        }

        /// <summary>
        /// Tüm bildirimleri temizler (dropdown kapatılınca)
        /// </summary>
        [HttpPost]
        public IActionResult ClearAll()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            _notificationService.ClearAllNotifications(userEmail);
            return Json(new { success = true });
        }
    }
    
    /// <summary>
    /// Admin için bildirim controller'ı - Bekleyen randevu isteklerini gösterir
    /// </summary>
    [RoleAuthorize("Admin")]
    public class AdminNotificationController : Controller
    {
        private readonly AppointmentService _appointmentService;
        
        public AdminNotificationController(AppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }
        
        /// <summary>
        /// Bekleyen randevu isteklerini getirir
        /// </summary>
        [HttpGet]
        public IActionResult GetPending()
        {
            var pendingAppointments = _appointmentService.GetPendingAppointments();
            
            return Json(new
            {
                count = pendingAppointments.Count,
                notifications = pendingAppointments.Select(a => new
                {
                    id = a.Id,
                    memberName = a.MemberName,
                    trainerName = a.TrainerName,
                    service = a.Service,
                    date = DateTime.Parse(a.Date).ToString("dd MMM"),
                    time = a.StartTime,
                    createdAt = a.CreatedAt.ToString("HH:mm"),
                    message = $"{a.MemberName} - {a.Service} ({DateTime.Parse(a.Date):dd MMM} {a.StartTime})"
                })
            });
        }
        
        /// <summary>
        /// Bekleyen randevu sayısını döner
        /// </summary>
        [HttpGet]
        public IActionResult GetCount()
        {
            var count = _appointmentService.GetPendingAppointments().Count;
            return Json(new { count });
        }
        
        /// <summary>
        /// Yeni bekleyen randevuları kontrol eder (polling için)
        /// </summary>
        [HttpGet]
        public IActionResult CheckNew(long since)
        {
            var sinceDate = DateTimeOffset.FromUnixTimeMilliseconds(since).LocalDateTime;
            var pendingAppointments = _appointmentService.GetPendingAppointments();
            
            // since tarihinden sonra oluşturulan bekleyen randevular
            var newPending = pendingAppointments.Where(a => a.CreatedAt > sinceDate).ToList();
            
            return Json(new
            {
                hasNew = newPending.Any(),
                count = pendingAppointments.Count,
                notifications = newPending.Select(a => new
                {
                    id = a.Id,
                    memberName = a.MemberName,
                    trainerName = a.TrainerName,
                    service = a.Service,
                    date = DateTime.Parse(a.Date).ToString("dd MMM"),
                    time = a.StartTime,
                    message = $"{a.MemberName} - {a.Service} randevu isteği"
                })
            });
        }
    }
}
