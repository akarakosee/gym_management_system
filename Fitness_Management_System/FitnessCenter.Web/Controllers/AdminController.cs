using Microsoft.AspNetCore.Mvc;
using FitnessCenter.Web.Services;
using FitnessCenter.Web.Models;
using FitnessCenter.Web.Filters;

namespace FitnessCenter.Web.Controllers
{
    [RoleAuthorize("Admin")]
    public class AdminController : Controller
    {
        private readonly UserService _userService;
        private readonly TrainerService _trainerService;
        private readonly AppointmentService _appointmentService;
        private readonly GymService _gymService;
        private readonly ServiceService _serviceService;

        public AdminController(
            UserService userService,
            TrainerService trainerService,
            AppointmentService appointmentService,
            GymService gymService,
            ServiceService serviceService)
        {
            _userService = userService;
            _trainerService = trainerService;
            _appointmentService = appointmentService;
            _gymService = gymService;
            _serviceService = serviceService;
        }

        public IActionResult Dashboard()
        {
            var adminName = HttpContext.Session.GetString("UserName") ?? "Admin";
            ViewBag.AdminName = adminName;
            
            ViewBag.TotalMembers = _userService.GetAllMembers().Count;
            ViewBag.TotalAppointments = _appointmentService.GetAllAppointments().Count;
            ViewBag.ActiveTrainers = _trainerService.GetActiveTrainerCount();
            
            var today = DateTime.Now.ToString("yyyy-MM-dd");
            var allAppointments = _appointmentService.GetAllAppointments();
            ViewBag.TodayAppointments = allAppointments.Count(a => a.Date == today);
            ViewBag.PendingAppointments = allAppointments.Count(a => a.Status == "Pending");
            
            ViewBag.RecentAppointments = allAppointments
                .OrderByDescending(a => a.Date)
                .ThenByDescending(a => a.StartTime)
                .Take(5)
                .ToList();

            return View();
        }

        #region Members
        public IActionResult Members()
        {
            var members = _userService.GetAllMembers();
            ViewBag.Members = members;
            ViewBag.PendingUpgrades = _userService.GetPendingUpgradeRequests();
            return View();
        }

        public IActionResult MemberDetail(string email)
        {
            var member = _userService.GetMemberByEmail(email);
            if (member == null)
                return RedirectToAction("Members");

            ViewBag.Member = member;
            
            var appointments = _appointmentService.GetAllAppointments()
                .Where(a => a.MemberEmail?.ToLower() == email.ToLower())
                .OrderByDescending(a => a.Date)
                .ToList();
            ViewBag.MemberAppointments = appointments;
            ViewBag.TotalAppointments = appointments.Count;
            ViewBag.ActiveAppointments = appointments.Count(a => a.Status == "Approved" || a.Status == "Pending");
            ViewBag.LastAppointmentDate = appointments.FirstOrDefault()?.Date;

            return View();
        }

        [HttpPost]
        public IActionResult ApproveUpgrade(string email)
        {
            var (success, message) = _userService.ApproveUpgrade(email);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Members");
        }

        [HttpPost]
        public IActionResult RejectUpgrade(string email)
        {
            var (success, message) = _userService.RejectUpgrade(email);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Members");
        }

        [HttpPost]
        public IActionResult SetMemberInactive(string email)
        {
            var (success, message) = _userService.SetMemberInactive(email);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("MemberDetail", new { email });
        }

        [HttpPost]
        public IActionResult SetMemberActive(string email)
        {
            var (success, message) = _userService.SetMemberActive(email);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("MemberDetail", new { email });
        }

        [HttpPost]
        public IActionResult DeleteMember(string email)
        {
            var (success, message) = _userService.DeleteMember(email);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Members");
        }

        [HttpPost]
        public IActionResult AddMember(string name, string email, string password, string phone, string membershipType)
        {
            var newMember = new UserModel
            {
                Name = name,
                Email = email,
                Password = password,
                Phone = phone,
                MembershipType = membershipType
            };
            
            var (success, message) = _userService.AddMember(newMember);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Members");
        }
        #endregion

        #region Appointments
        public IActionResult Appointments()
        {
            var appointments = _appointmentService.GetAllAppointments()
                .OrderByDescending(a => a.Date)
                .ThenByDescending(a => a.StartTime)
                .ToList();
            ViewBag.Appointments = appointments;
            ViewBag.Trainers = _trainerService.GetActiveTrainers();
            return View();
        }

        public IActionResult AppointmentDetail(int id)
        {
            var appointment = _appointmentService.GetAppointmentById(id);
            if (appointment == null)
                return RedirectToAction("Appointments");

            ViewBag.Appointment = appointment;
            ViewBag.Trainers = _trainerService.GetActiveTrainers();
            ViewBag.Services = _serviceService.GetActiveServices();
            return View();
        }

        [HttpPost]
        public IActionResult ApproveAppointment(int id)
        {
            var (success, message) = _appointmentService.ApproveAppointment(id);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Appointments");
        }

        [HttpPost]
        public IActionResult RejectAppointment(int id)
        {
            var (success, message) = _appointmentService.RejectAppointment(id);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Appointments");
        }

        [HttpPost]
        public IActionResult UpdateAppointment(int id, string date, string startTime, string endTime, int trainerId, string status, string notes)
        {
            var existingAppointment = _appointmentService.GetAppointmentById(id);
            if (existingAppointment == null)
            {
                TempData["Error"] = "Randevu bulunamadı.";
                return RedirectToAction("Appointments");
            }

            var trainer = _trainerService.GetTrainerById(trainerId);
            
            var updatedAppointment = new AppointmentModel
            {
                Id = id,
                Service = existingAppointment.Service,
                TrainerId = trainerId,
                TrainerName = trainer?.Name ?? existingAppointment.TrainerName,
                Date = date,
                StartTime = startTime,
                EndTime = endTime,
                Duration = existingAppointment.Duration,
                Status = status
            };
            
            var (success, message) = _appointmentService.UpdateAppointment(updatedAppointment);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("AppointmentDetail", new { id });
        }

        [HttpPost]
        public IActionResult DeleteAppointment(int id)
        {
            var (success, message) = _appointmentService.DeleteAppointment(id);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Appointments");
        }
        #endregion

        #region Trainers
        public IActionResult Trainers()
        {
            var trainers = _trainerService.GetAllTrainers();
            ViewBag.Trainers = trainers;
            return View();
        }

        public IActionResult TrainerDetail(int id)
        {
            var trainer = _trainerService.GetTrainerById(id);
            if (trainer == null)
                return RedirectToAction("Trainers");

            ViewBag.Trainer = trainer;
            
            // Haftalık takvim için tarih hesaplama
            var today = DateTime.Today;
            var dayOfWeek = (int)today.DayOfWeek;
            var mondayOffset = dayOfWeek == 0 ? -6 : 1 - dayOfWeek; // Pazartesi'ye git
            var weekStart = today.AddDays(mondayOffset);
            ViewBag.WeekStartDate = weekStart;
            
            // Bu antrenörün haftalık randevuları
            var weekEnd = weekStart.AddDays(7);
            var weekStartStr = weekStart.ToString("yyyy-MM-dd");
            var weekEndStr = weekEnd.ToString("yyyy-MM-dd");
            
            var weekAppointments = _appointmentService.GetAllAppointments()
                .Where(a => a.TrainerId == id && 
                           string.Compare(a.Date, weekStartStr) >= 0 && 
                           string.Compare(a.Date, weekEndStr) < 0 &&
                           (a.Status == "Approved" || a.Status == "Pending"))
                .ToList();
            ViewBag.WeekAppointments = weekAppointments;
            
            var appointments = _appointmentService.GetAllAppointments()
                .Where(a => a.TrainerId == id)
                .OrderByDescending(a => a.Date)
                .Take(10)
                .ToList();
            ViewBag.Appointments = appointments;

            return View();
        }

        [HttpPost]
        public IActionResult CreateTrainer(string name, string email, string phone, string emergencyPhone, List<string> specialties, string status)
        {
            var (success, message, newId) = _trainerService.CreateTrainer(name, email, phone, emergencyPhone, specialties, status);
            TempData[success ? "Success" : "Error"] = message;
            return success ? RedirectToAction("TrainerDetail", new { id = newId }) : RedirectToAction("Trainers");
        }

        [HttpPost]
        public IActionResult UpdateTrainer(int id, string name, string email, string phone, string emergencyPhone, string status)
        {
            var (success, message) = _trainerService.UpdateTrainer(id, name, email, phone, emergencyPhone, status);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("TrainerDetail", new { id });
        }

        [HttpPost]
        public IActionResult DeleteTrainer(int id)
        {
            var (success, message) = _trainerService.DeleteTrainer(id);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Trainers");
        }
        #endregion

        #region Gyms
        public IActionResult Gyms()
        {
            var gyms = _gymService.GetAllGyms();
            ViewBag.Gyms = gyms;
            return View();
        }

        public IActionResult GymDetail(int id)
        {
            var gym = _gymService.GetGymById(id);
            if (gym == null)
                return RedirectToAction("Gyms");

            return View(gym);
        }

        [HttpPost]
        public IActionResult CreateGym(string name, string description, string address, string phone, int capacity)
        {
            var (success, message, newId) = _gymService.CreateGym(name, description, address, phone, capacity);
            TempData[success ? "Success" : "Error"] = message;
            return success ? RedirectToAction("GymDetail", new { id = newId }) : RedirectToAction("Gyms");
        }

        [HttpPost]
        public IActionResult UpdateGym(int id, string name, string description, string address, string phone, int capacity, bool isActive)
        {
            var (success, message) = _gymService.UpdateGym(id, name, description, address, phone, capacity, isActive);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("GymDetail", new { id });
        }

        [HttpPost]
        public IActionResult DeleteGym(int id)
        {
            var (success, message) = _gymService.DeleteGym(id);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Gyms");
        }
        #endregion

        #region Services
        public IActionResult Services()
        {
            var services = _serviceService.GetAllServices();
            ViewBag.Services = services;
            return View();
        }

        [HttpPost]
        public IActionResult CreateService(string name, string description, int duration, decimal price, string icon, string color)
        {
            var (success, message, newId) = _serviceService.CreateService(name, description, duration, price, icon, color);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Services");
        }

        [HttpPost]
        public IActionResult UpdateService(int id, string name, string description, int duration, decimal price, string icon, string color, bool isActive)
        {
            var (success, message) = _serviceService.UpdateService(id, name, description, duration, price, icon, color, isActive);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Services");
        }

        [HttpPost]
        public IActionResult DeleteService(int id)
        {
            var (success, message) = _serviceService.DeleteService(id);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("Services");
        }
        #endregion
    }
}
