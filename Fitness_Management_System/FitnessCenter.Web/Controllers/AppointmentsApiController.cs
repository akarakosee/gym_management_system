using Microsoft.AspNetCore.Mvc;
using FitnessCenter.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace FitnessCenter.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AppointmentsApiController : ControllerBase
    {
        private readonly FitnessDbContext _context;

        public AppointmentsApiController(FitnessDbContext context)
        {
            _context = context;
        }

        // Kullanıcının randevularını getiriyorum
        [HttpGet("user/{memberId}")]
        public async Task<IActionResult> GetUserAppointments(int memberId)
        {
            var appointments = await _context.Appointments
                .Where(a => a.MemberId == memberId)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new
                {
                    a.Id,
                    AppointmentDate = a.AppointmentDate.ToString("yyyy-MM-dd"),
                    StartTime = a.StartTime.ToString("HH:mm"),
                    EndTime = a.EndTime.ToString("HH:mm"),
                    a.Status,
                    a.DurationMinutes,
                    a.CreatedAt,
                    TrainerName = a.TrainerNameSnapshot,
                    ServiceName = a.ServiceNameSnapshot,
                    Price = a.PriceSnapshot
                })
                .ToListAsync();

            return Ok(new
            {
                success = true,
                memberId = memberId,
                count = appointments.Count,
                data = appointments
            });
        }

        [HttpGet("date")]
        public async Task<IActionResult> GetAppointmentsByDate([FromQuery] DateTime? date)
        {
            var targetDate = date ?? DateTime.Today;
            var targetDateOnly = DateOnly.FromDateTime(targetDate);

            var appointments = await _context.Appointments
                .Where(a => a.AppointmentDate == targetDateOnly)
                .OrderBy(a => a.StartTime)
                .Select(a => new
                {
                    a.Id,
                    AppointmentDate = a.AppointmentDate.ToString("yyyy-MM-dd"),
                    StartTime = a.StartTime.ToString("HH:mm"),
                    a.Status,
                    MemberName = a.MemberNameSnapshot,
                    TrainerName = a.TrainerNameSnapshot,
                    ServiceName = a.ServiceNameSnapshot
                })
                .ToListAsync();

            return Ok(new
            {
                success = true,
                date = targetDate.ToString("yyyy-MM-dd"),
                count = appointments.Count,
                data = appointments
            });
        }

        [HttpGet("status/{status}")]
        public async Task<IActionResult> GetAppointmentsByStatus(string status)
        {
            var appointments = await _context.Appointments
                .Where(a => a.Status.ToLower() == status.ToLower())
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new
                {
                    a.Id,
                    AppointmentDate = a.AppointmentDate.ToString("yyyy-MM-dd"),
                    a.Status,
                    a.CreatedAt,
                    MemberName = a.MemberNameSnapshot,
                    TrainerName = a.TrainerNameSnapshot,
                    ServiceName = a.ServiceNameSnapshot
                })
                .ToListAsync();

            return Ok(new
            {
                success = true,
                statusFilter = status,
                count = appointments.Count,
                data = appointments
            });
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetAppointmentStats()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var weekLater = DateOnly.FromDateTime(DateTime.Today.AddDays(7));

            var stats = new
            {
                TotalAppointments = await _context.Appointments.CountAsync(),
                PendingCount = await _context.Appointments.CountAsync(a => a.Status == "Pending"),
                ApprovedCount = await _context.Appointments.CountAsync(a => a.Status == "Approved"),
                CompletedCount = await _context.Appointments.CountAsync(a => a.Status == "Completed"),
                CancelledCount = await _context.Appointments.CountAsync(a => a.Status == "Cancelled"),
                TodayCount = await _context.Appointments.CountAsync(a => a.AppointmentDate == today),
                ThisWeekCount = await _context.Appointments.CountAsync(a => 
                    a.AppointmentDate >= today && a.AppointmentDate <= weekLater)
            };

            return Ok(new { success = true, data = stats });
        }
    }
}
