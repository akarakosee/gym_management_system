using Microsoft.AspNetCore.Mvc;
using FitnessCenter.Web.Services;
using FitnessCenter.Web.Models;
using FitnessCenter.Web.Filters;

namespace FitnessCenter.Web.Controllers
{
    [RoleAuthorize("Member")]
    public class MemberController : Controller
    {
        private readonly AppointmentService _appointmentService;
        private readonly TrainerService _trainerService;
        private readonly UserService _userService;
        private readonly GymService _gymService;

        public MemberController(AppointmentService appointmentService, TrainerService trainerService, UserService userService, GymService gymService)
        {
            _appointmentService = appointmentService;
            _trainerService = trainerService;
            _userService = userService;
            _gymService = gymService;
        }
        
        public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var isActive = _userService.IsMemberActive(userEmail);
            ViewBag.IsUserActive = isActive;
        }

        public IActionResult Dashboard()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var userName = HttpContext.Session.GetString("UserName") ?? "Üye";

            var activeAppointments = _appointmentService.GetActiveAppointmentsCount(userEmail);
            var completedAppointments = _appointmentService.GetCompletedAppointmentsCount(userEmail);
            
            var member = _userService.GetMemberByEmail(userEmail);
            var joinDate = member?.JoinDate != null ? DateOnly.Parse(member.JoinDate) : DateOnly.FromDateTime(DateTime.Today);
            var membershipDays = (DateOnly.FromDateTime(DateTime.Today).DayNumber - joinDate.DayNumber);

            ViewBag.UserName = userName;
            ViewBag.ActiveAppointments = activeAppointments;
            ViewBag.CompletedAppointments = completedAppointments;
            ViewBag.MembershipDays = membershipDays;

            var today = DateTime.Now.ToString("yyyy-MM-dd");
            var appointments = _appointmentService.GetMemberAppointments(userEmail)
                .Where(a => (a.Status == "Active" || a.Status == "Approved" || a.Status == "Pending") 
                         && string.Compare(a.Date, today) >= 0)
                .OrderBy(a => a.Date)
                .ThenBy(a => a.StartTime)
                .Take(3)
                .ToList();
            
            ViewBag.UpcomingAppointments = appointments;

            return View();
        }

        public IActionResult Profile()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var userName = HttpContext.Session.GetString("UserName") ?? "Üye";
            
            var user = _userService.GetMemberByEmail(userEmail);
            
            var totalAppointments = _appointmentService.GetMemberAppointments(userEmail).Count;
            
            ViewBag.UserEmail = userEmail;
            ViewBag.UserName = userName;
            ViewBag.UserPhone = user?.Phone ?? "";
            ViewBag.UserBirthDate = user?.BirthDate ?? "";
            ViewBag.TotalAppointments = totalAppointments;
            
            ViewBag.UserWeight = user?.Weight;
            ViewBag.UserHeight = user?.Height;
            ViewBag.UserBodyFatPercentage = user?.BodyFatPercentage;
            
            ViewBag.MembershipType = user?.MembershipType ?? "Normal";
            ViewBag.PendingUpgrade = user?.PendingUpgrade ?? false;
            ViewBag.UserJoinDate = user?.JoinDate;

            return View();
        }
        
        [HttpPost]
        public IActionResult UpdateProfile(string name, string phone, string birthDate, double? weight, double? height, double? bodyFatPercentage)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "İsim boş olamaz.";
                return RedirectToAction("Profile");
            }
            
            var success = _userService.UpdateMemberProfile(userEmail, name, phone, birthDate, weight, height, bodyFatPercentage);
            
            if (success)
            {
                HttpContext.Session.SetString("UserName", name);
                _appointmentService.UpdateMemberNameInAppointments(userEmail, name);
                TempData["Success"] = "Profil başarıyla güncellendi.";
            }
            else
            {
                TempData["Error"] = "Profil güncellenemedi.";
            }
            
            return RedirectToAction("Profile");
        }
        
        [HttpPost]
        public IActionResult ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            
            if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                TempData["Error"] = "Şifre alanları boş olamaz.";
                return RedirectToAction("Profile");
            }
            
            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "Yeni şifreler eşleşmiyor.";
                return RedirectToAction("Profile");
            }
            
            if (newPassword.Length < 4)
            {
                TempData["Error"] = "Yeni şifre en az 4 karakter olmalı.";
                return RedirectToAction("Profile");
            }
            
            var (success, message) = _userService.ChangePassword(userEmail, currentPassword, newPassword);
            TempData[success ? "Success" : "Error"] = message;
            
            return RedirectToAction("Profile");
        }

        public IActionResult Gyms()
        {
            var gyms = _gymService.GetActiveGyms();
            ViewBag.Gyms = gyms;
            return View();
        }
        
        [HttpPost]
        public IActionResult RequestUpgrade()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            if (string.IsNullOrEmpty(userEmail))
            {
                return RedirectToAction("Login", "Account");
            }
            
            var (success, message) = _userService.RequestUpgrade(userEmail);
            TempData[success ? "Success" : "Error"] = message;
            
            return RedirectToAction("Profile");
        }
        
        [HttpPost]
        public IActionResult Downgrade()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            if (string.IsNullOrEmpty(userEmail))
            {
                return RedirectToAction("Login", "Account");
            }
            
            var (success, message) = _userService.Downgrade(userEmail);
            TempData[success ? "Success" : "Error"] = message;
            
            return RedirectToAction("Profile");
        }
        
        [HttpPost]
        public IActionResult CancelUpgrade()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            if (string.IsNullOrEmpty(userEmail))
            {
                return RedirectToAction("Login", "Account");
            }
            
            var (success, message) = _userService.CancelUpgradeRequest(userEmail);
            TempData[success ? "Success" : "Error"] = message;
            
            return RedirectToAction("Profile");
        }
    }
}
