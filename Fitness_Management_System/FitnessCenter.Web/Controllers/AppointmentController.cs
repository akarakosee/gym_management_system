using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FitnessCenter.Web.Services;
using FitnessCenter.Web.Models;
using FitnessCenter.Web.Filters;

namespace FitnessCenter.Web.Controllers
{
    [RoleAuthorize("Member")]
    public class AppointmentController : Controller
    {
        private readonly AppointmentService _appointmentService;
        private readonly TrainerService _trainerService;
        private readonly ServiceService _serviceService;

        public AppointmentController(AppointmentService appointmentService, TrainerService trainerService, ServiceService serviceService)
        {
            _appointmentService = appointmentService;
            _trainerService = trainerService;
            _serviceService = serviceService;
        }

        [HttpGet]
        public IActionResult Create()
        {
            var trainers = _trainerService.GetActiveTrainers();
            var services = _serviceService.GetActiveServices();
            ViewBag.Trainers = trainers;
            ViewBag.Services = services;
            return View();
        }

        [HttpPost]
        public IActionResult Create(string service, int trainerId, string date, string startTime)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var userName = HttpContext.Session.GetString("UserName") ?? "Üye";
            var trainer = _trainerService.GetTrainerById(trainerId);

            if (trainer == null)
            {
                TempData["Error"] = "Lütfen bir antrenör seçin.";
                return RedirectToAction("Create");
            }
            
            if (!DateTime.TryParse(date, out var appointmentDate))
            {
                TempData["Error"] = "Geçersiz tarih.";
                return RedirectToAction("Create");
            }
            
            var today = DateTime.Today;
            var dayOfWeek = (int)today.DayOfWeek;
            var daysToMonday = dayOfWeek == 0 ? -6 : 1 - dayOfWeek;
            var weekStart = today.AddDays(daysToMonday);
            var weekEnd = weekStart.AddDays(6);
            
            // Sadece bu hafta için randevu alınabilir
            if (appointmentDate < today || appointmentDate < weekStart || appointmentDate > weekEnd)
            {
                TempData["Error"] = "Sadece bu hafta için randevu alabilirsiniz.";
                return RedirectToAction("Create");
            }
            
            if (appointmentDate == today)
            {
                var now = DateTime.Now;
                if (TimeSpan.TryParse(startTime, out var requestedTime))
                {
                    if (requestedTime.Hours < now.Hour || 
                        (requestedTime.Hours == now.Hour && requestedTime.Minutes <= now.Minute))
                    {
                        TempData["Error"] = "Geçmiş bir saat için randevu alamazsınız.";
                        return RedirectToAction("Create");
                    }
                }
            }

            var serviceModel = _serviceService.GetServiceByName(service);
            var duration = serviceModel?.Duration ?? 60;

            var requestedStart = TimeSpan.Parse(startTime ?? "10:00");
            var requestedEnd = requestedStart.Add(TimeSpan.FromMinutes(duration));

            var cancelledStatuses = new[] { "Cancelled", "Rejected", "Completed" };
            var memberConflict = _appointmentService.GetAllAppointments()
                .Where(a => a.Date == date)
                .Where(a => !cancelledStatuses.Contains(a.Status))
                .Where(a => a.MemberEmail.Equals(userEmail, StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault(a => {
                    var aptStart = TimeSpan.Parse(a.StartTime);
                    var aptEnd = aptStart.Add(TimeSpan.FromMinutes(a.Duration));
                    return requestedStart < aptEnd && requestedEnd > aptStart;
                });

            if (memberConflict != null)
            {
                TempData["Error"] = $"Bu saatte zaten bir randevunuz var: {memberConflict.StartTime} - {memberConflict.TrainerName}";
                return RedirectToAction("Create");
            }

            var appointment = new AppointmentModel
            {
                MemberEmail = userEmail,
                MemberName = userName,
                TrainerId = trainerId,
                TrainerName = trainer.Name,
                Service = service ?? "Personal Training",
                Date = date ?? DateTime.Now.AddDays(1).ToString("yyyy-MM-dd"),
                StartTime = startTime ?? "10:00",
                EndTime = CalculateEndTime(startTime ?? "10:00", duration),
                Duration = duration,
                Status = "Pending"
            };

            _appointmentService.CreateAppointment(appointment);
            TempData["Success"] = "Randevu başarıyla oluşturuldu! Onay bekleniyor.";
            
            return RedirectToAction("MyAppointments");
        }

        public IActionResult MyAppointments()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var appointments = _appointmentService.GetMemberAppointments(userEmail)
                .OrderByDescending(a => a.Id)
                .ToList();
            
            ViewBag.TotalCount = appointments.Count;
            ViewBag.ActiveCount = appointments.Count(a => a.Status == "Active" || a.Status == "Approved" || a.Status == "Pending");
            ViewBag.CompletedCount = appointments.Count(a => a.Status == "Completed");
            ViewBag.CancelledCount = appointments.Count(a => a.Status == "Cancelled" || a.Status == "Rejected");
            
            ViewBag.Appointments = appointments;
            ViewBag.SuccessMessage = TempData["Success"];
            ViewBag.ErrorMessage = TempData["Error"];
            
            return View();
        }

        [HttpPost]
        public IActionResult Cancel(int id)
        {
            var (success, message) = _appointmentService.CancelAppointment(id);
            TempData[success ? "Success" : "Error"] = message;
            return RedirectToAction("MyAppointments");
        }

        private string CalculateEndTime(string startTime, int durationMinutes)
        {
            if (TimeSpan.TryParse(startTime, out var start))
            {
                var end = start.Add(TimeSpan.FromMinutes(durationMinutes));
                return end.ToString(@"hh\:mm");
            }
            return startTime;
        }

        public IActionResult Detail(int id)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var appointment = _appointmentService.GetAppointmentById(id);
            
            if (appointment == null)
            {
                TempData["Error"] = "Randevu bulunamadı.";
                return RedirectToAction("MyAppointments");
            }
            
            if (appointment.MemberEmail != userEmail)
            {
                TempData["Error"] = "Bu randevuyu görüntüleme yetkiniz yok.";
                return RedirectToAction("MyAppointments");
            }
            
            return View(appointment);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var appointment = _appointmentService.GetAppointmentById(id);
            
            if (appointment == null)
            {
                TempData["Error"] = "Randevu bulunamadı.";
                return RedirectToAction("MyAppointments");
            }
            
            if (appointment.MemberEmail != userEmail)
            {
                TempData["Error"] = "Bu randevuyu düzenleme yetkiniz yok.";
                return RedirectToAction("MyAppointments");
            }
            
            if (appointment.Status != "Active" && appointment.Status != "Approved" && appointment.Status != "Pending")
            {
                TempData["Error"] = "Sadece aktif veya bekleyen randevular düzenlenebilir.";
                return RedirectToAction("MyAppointments");
            }
            
            ViewBag.Trainers = _trainerService.GetActiveTrainers();
            return View(appointment);
        }

        [HttpPost]
        public IActionResult Edit(int id, string service, int trainerId, string date, string startTime)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var appointment = _appointmentService.GetAppointmentById(id);
            
            if (appointment == null)
            {
                TempData["Error"] = "Randevu bulunamadı.";
                return RedirectToAction("MyAppointments");
            }
            
            if (appointment.MemberEmail != userEmail)
            {
                TempData["Error"] = "Bu randevuyu düzenleme yetkiniz yok.";
                return RedirectToAction("MyAppointments");
            }
            
            if (appointment.Status == "Approved" || appointment.Status == "Completed")
            {
                TempData["Error"] = "Onaylanmış veya tamamlanmış randevular düzenlenemez.";
                return RedirectToAction("MyAppointments");
            }
            
            var trainer = _trainerService.GetTrainerById(trainerId);
            
            if (trainer == null)
            {
                TempData["Error"] = "Antrenör bulunamadı.";
                return RedirectToAction("MyAppointments");
            }
            
            if (!DateTime.TryParse(date, out var appointmentDate))
            {
                TempData["Error"] = "Geçersiz tarih.";
                return RedirectToAction("Edit", new { id });
            }
            
            var today = DateTime.Today;
            var dayOfWeek = (int)today.DayOfWeek;
            var daysToMonday = dayOfWeek == 0 ? -6 : 1 - dayOfWeek;
            var weekStart = today.AddDays(daysToMonday);
            var weekEnd = weekStart.AddDays(6);
            
            if (appointmentDate < today || appointmentDate < weekStart || appointmentDate > weekEnd)
            {
                TempData["Error"] = "Sadece bu hafta için randevu alabilirsiniz.";
                return RedirectToAction("Edit", new { id });
            }
            
            if (appointmentDate == today)
            {
                var now = DateTime.Now;
                if (TimeSpan.TryParse(startTime, out var requestedTimeSpan))
                {
                    if (requestedTimeSpan.Hours < now.Hour || 
                        (requestedTimeSpan.Hours == now.Hour && requestedTimeSpan.Minutes <= now.Minute))
                    {
                        TempData["Error"] = "Geçmiş bir saat için randevu alamazsınız.";
                        return RedirectToAction("Edit", new { id });
                    }
                }
            }
            
            var serviceModel = _serviceService.GetServiceByName(service);
            var duration = serviceModel?.Duration ?? 60;
            
            var requestedStart = TimeSpan.Parse(startTime);
            var requestedEnd = requestedStart.Add(TimeSpan.FromMinutes(duration));
            
            var cancelledStatuses = new[] { "Cancelled", "Rejected", "Completed" };
            var allAppointments = _appointmentService.GetAllAppointments()
                .Where(a => a.Date == date)
                .Where(a => !cancelledStatuses.Contains(a.Status))
                .Where(a => a.Id != id)
                .ToList();
            
            var memberConflict = allAppointments.FirstOrDefault(a =>
            {
                if (!a.MemberEmail.Equals(userEmail, StringComparison.OrdinalIgnoreCase)) return false;
                var aptStart = TimeSpan.Parse(a.StartTime);
                var aptEnd = aptStart.Add(TimeSpan.FromMinutes(a.Duration));
                return requestedStart < aptEnd && requestedEnd > aptStart;
            });
            
            if (memberConflict != null)
            {
                TempData["Error"] = $"Bu saatte zaten başka bir randevunuz var: {memberConflict.StartTime} - {memberConflict.TrainerName} ({memberConflict.Service})";
                return RedirectToAction("Edit", new { id });
            }
            
            var trainerConflict = allAppointments.FirstOrDefault(a =>
            {
                if (a.TrainerId != trainerId) return false;
                var aptStart = TimeSpan.Parse(a.StartTime);
                var aptEnd = aptStart.Add(TimeSpan.FromMinutes(a.Duration));
                return requestedStart < aptEnd && requestedEnd > aptStart;
            });
            
            if (trainerConflict != null)
            {
                TempData["Error"] = $"Seçilen antrenör ({trainer.Name}) bu saatte başka bir randevusu var.";
                return RedirectToAction("Edit", new { id });
            }
            
            appointment.Service = service;
            appointment.TrainerId = trainerId;
            appointment.TrainerName = trainer.Name;
            appointment.Date = date;
            appointment.StartTime = startTime;
            appointment.EndTime = CalculateEndTime(startTime, duration);
            appointment.Duration = duration;
            appointment.Status = "Pending";
            
            var (success, message) = _appointmentService.UpdateAppointment(appointment);
            TempData[success ? "Success" : "Error"] = success ? "Randevu güncellendi. Tekrar onay bekliyor." : message;
            
            return RedirectToAction("MyAppointments");
        }

        [HttpGet]
        public IActionResult Delete(int id)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var appointment = _appointmentService.GetAppointmentById(id);
            
            if (appointment == null)
            {
                TempData["Error"] = "Randevu bulunamadı.";
                return RedirectToAction("MyAppointments");
            }
            
            if (appointment.MemberEmail != userEmail)
            {
                TempData["Error"] = "Bu randevuyu silme yetkiniz yok.";
                return RedirectToAction("MyAppointments");
            }
            
            return View(appointment);
        }

        [HttpPost]
        [ActionName("DeleteConfirmed")]
        public IActionResult DeleteConfirmed(int id)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var appointment = _appointmentService.GetAppointmentById(id);
            
            if (appointment == null)
            {
                TempData["Error"] = "Randevu bulunamadı.";
                return RedirectToAction("MyAppointments");
            }
            
            if (appointment.MemberEmail != userEmail)
            {
                TempData["Error"] = "Bu randevuyu silme yetkiniz yok.";
                return RedirectToAction("MyAppointments");
            }
            
            var (success, message) = _appointmentService.DeleteAppointment(id);
            TempData[success ? "Success" : "Error"] = message;
            
            return RedirectToAction("MyAppointments");
        }

        // Antrenör ve saat müsaitlik kontrolü yapıyorum
        [HttpGet]
        [AllowAnonymous]
        public IActionResult CheckAvailability(int trainerId, string date, string startTime, string service)
        {
            var trainer = _trainerService.GetTrainerById(trainerId);
            if (trainer == null)
            {
                return Json(new { available = false, message = "Antrenör bulunamadı." });
            }

            var serviceModel = _serviceService.GetServiceByName(service);
            var duration = serviceModel?.Duration ?? 60;

            var requestedStart = TimeSpan.Parse(startTime);
            var requestedEnd = requestedStart.Add(TimeSpan.FromMinutes(duration));

            var cancelledStatuses = new[] { "Cancelled", "Rejected", "Completed" };
            var allAppointments = _appointmentService.GetAllAppointments()
                .Where(a => a.Date == date)
                .Where(a => !cancelledStatuses.Contains(a.Status))
                .ToList();

            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var memberConflict = allAppointments.FirstOrDefault(a =>
            {
                if (!a.MemberEmail.Equals(userEmail, StringComparison.OrdinalIgnoreCase)) return false;
                var aptStart = TimeSpan.Parse(a.StartTime);
                var aptEnd = aptStart.Add(TimeSpan.FromMinutes(a.Duration));
                return requestedStart < aptEnd && requestedEnd > aptStart;
            });

            if (memberConflict != null)
            {
                var validTimeSlots = new[] { "09:00", "10:00", "11:00", "13:00", "14:00", "15:00", "16:00", "17:00" };
                var trainerAppointmentsForAlt = allAppointments.Where(a => a.TrainerId == trainerId).ToList();
                var memberAppointmentsForAlt = allAppointments.Where(a => a.MemberEmail.Equals(userEmail, StringComparison.OrdinalIgnoreCase)).ToList();
                
                var alternativeTimesForMember = new List<string>();
                var maxAlternatives = 4;
                
                var candidates = validTimeSlots
                    .Where(t => t != startTime)
                    .Select(t => new { 
                        time = t, 
                        timeSpan = TimeSpan.Parse(t),
                        distance = Math.Abs((TimeSpan.Parse(t) - requestedStart).TotalMinutes)
                    })
                    .OrderBy(c => c.distance)
                    .ToList();
                
                foreach (var candidate in candidates)
                {
                    if (alternativeTimesForMember.Count >= maxAlternatives) break;
                    
                    var candidateEnd = candidate.timeSpan.Add(TimeSpan.FromMinutes(duration));
                    
                    var trainerBusy = trainerAppointmentsForAlt.Any(a =>
                    {
                        var aptStart = TimeSpan.Parse(a.StartTime);
                        var aptEnd = aptStart.Add(TimeSpan.FromMinutes(a.Duration));
                        return candidate.timeSpan < aptEnd && candidateEnd > aptStart;
                    });
                    
                    var memberBusy = memberAppointmentsForAlt.Any(a =>
                    {
                        var aptStart = TimeSpan.Parse(a.StartTime);
                        var aptEnd = aptStart.Add(TimeSpan.FromMinutes(a.Duration));
                        return candidate.timeSpan < aptEnd && candidateEnd > aptStart;
                    });
                    
                    if (!trainerBusy && !memberBusy)
                    {
                        alternativeTimesForMember.Add(candidate.time);
                    }
                }
                
                return Json(new { 
                    available = false, 
                    message = $"Bu saatte zaten bir randevunuz var: {memberConflict.StartTime} - {memberConflict.TrainerName} ({memberConflict.Service})",
                    memberConflict = true,
                    alternativeTrainers = new List<object>(),
                    alternativeTimes = alternativeTimesForMember
                });
            }

            var trainerAppointments = allAppointments.Where(a => a.TrainerId == trainerId).ToList();
            var conflict = trainerAppointments.FirstOrDefault(a =>
            {
                var aptStart = TimeSpan.Parse(a.StartTime);
                var aptEnd = aptStart.Add(TimeSpan.FromMinutes(a.Duration));
                return requestedStart < aptEnd && requestedEnd > aptStart;
            });

            if (conflict != null)
            {
                var allTrainers = _trainerService.GetActiveTrainers();
                var availableTrainers = allTrainers
                    .Where(t => t.Id != trainerId)
                    .Where(t => !allAppointments.Any(a =>
                    {
                        if (a.TrainerId != t.Id) return false;
                        var aptStart = TimeSpan.Parse(a.StartTime);
                        var aptEnd = aptStart.Add(TimeSpan.FromMinutes(a.Duration));
                        return requestedStart < aptEnd && requestedEnd > aptStart;
                    }))
                    .Select(t => new { id = t.Id, name = t.Name })
                    .ToList();

                var validTimeSlots = new[] { "09:00", "10:00", "11:00", "13:00", "14:00", "15:00", "16:00", "17:00" };
                var alternativeTimes = new List<string>();
                var maxAlternatives = 4;
                
                var candidates = validTimeSlots
                    .Where(t => t != startTime)
                    .Select(t => new { 
                        time = t, 
                        timeSpan = TimeSpan.Parse(t),
                        distance = Math.Abs((TimeSpan.Parse(t) - requestedStart).TotalMinutes)
                    })
                    .OrderBy(c => c.distance)
                    .ToList();
                
                var memberAppointments = allAppointments.Where(a => 
                    a.MemberEmail.Equals(userEmail, StringComparison.OrdinalIgnoreCase)).ToList();
                
                var appointmentDate = DateTime.Parse(date);
                var isToday = appointmentDate.Date == DateTime.Today;
                var now = DateTime.Now;
                
                foreach (var candidate in candidates)
                {
                    if (alternativeTimes.Count >= maxAlternatives) break;
                    
                    if (isToday)
                    {
                        if (candidate.timeSpan.Hours < now.Hour || 
                            (candidate.timeSpan.Hours == now.Hour && candidate.timeSpan.Minutes <= now.Minute))
                        {
                            continue;
                        }
                    }
                    
                    var candidateEnd = candidate.timeSpan.Add(TimeSpan.FromMinutes(duration));
                    
                    var trainerBusy = trainerAppointments.Any(a =>
                    {
                        var aptStart = TimeSpan.Parse(a.StartTime);
                        var aptEnd = aptStart.Add(TimeSpan.FromMinutes(a.Duration));
                        return candidate.timeSpan < aptEnd && candidateEnd > aptStart;
                    });
                    
                    var memberBusy = memberAppointments.Any(a =>
                    {
                        var aptStart = TimeSpan.Parse(a.StartTime);
                        var aptEnd = aptStart.Add(TimeSpan.FromMinutes(a.Duration));
                        return candidate.timeSpan < aptEnd && candidateEnd > aptStart;
                    });
                    
                    if (!trainerBusy && !memberBusy)
                    {
                        alternativeTimes.Add(candidate.time);
                    }
                }
                
                alternativeTimes = alternativeTimes.OrderBy(t => TimeSpan.Parse(t)).ToList();

                return Json(new
                {
                    available = false,
                    message = $"{trainer.Name}'nın {DateTime.Parse(date):dd MMMM} tarihindeki {startTime} saati dolu.",
                    conflictTime = $"{conflict.StartTime} - {conflict.EndTime}",
                    availableTrainers = availableTrainers,
                    alternativeTimes = alternativeTimes
                });
            }

            return Json(new { available = true, message = "Seçilen saat müsait." });
        }
    }
}
