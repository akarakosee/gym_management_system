using Microsoft.AspNetCore.Mvc;
using FitnessCenter.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace FitnessCenter.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TrainersApiController : ControllerBase
    {
        private readonly FitnessDbContext _context;

        public TrainersApiController(FitnessDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllTrainers()
        {
            var trainers = await _context.Trainers
                .Include(t => t.Specialties)
                .Select(t => new
                {
                    t.Id,
                    t.Name,
                    t.Email,
                    t.Phone,
                    t.Status,
                    t.ImageUrl,
                    t.TotalAppointments,
                    Specialties = t.Specialties.Select(s => s.Specialty).ToList()
                })
                .ToListAsync();

            return Ok(new
            {
                success = true,
                count = trainers.Count,
                data = trainers
            });
        }

        // Belirli bir tarihte müsait antrenörleri getiriyorum
        [HttpGet("available")]
        public async Task<IActionResult> GetAvailableTrainers([FromQuery] DateTime? date)
        {
            var targetDate = date ?? DateTime.Today;
            var targetDateOnly = DateOnly.FromDateTime(targetDate);

            var busyTrainerIds = await _context.Appointments
                .Where(a => a.AppointmentDate == targetDateOnly && a.Status != "Cancelled")
                .Select(a => a.TrainerId)
                .Distinct()
                .ToListAsync();

            var availableTrainers = await _context.Trainers
                .Where(t => !busyTrainerIds.Contains(t.Id) && t.Status == "Aktif")
                .Include(t => t.Specialties)
                .Select(t => new
                {
                    t.Id,
                    t.Name,
                    t.Email,
                    Specialties = t.Specialties.Select(s => s.Specialty).ToList()
                })
                .ToListAsync();

            return Ok(new
            {
                success = true,
                date = targetDate.ToString("yyyy-MM-dd"),
                count = availableTrainers.Count,
                data = availableTrainers
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetTrainerById(int id)
        {
            var trainer = await _context.Trainers
                .Include(t => t.Specialties)
                .Where(t => t.Id == id)
                .Select(t => new
                {
                    t.Id,
                    t.Name,
                    t.Email,
                    t.Phone,
                    t.EmergencyPhone,
                    t.Status,
                    t.ImageUrl,
                    t.TotalAppointments,
                    t.CreatedAt,
                    Specialties = t.Specialties.Select(s => s.Specialty).ToList()
                })
                .FirstOrDefaultAsync();

            if (trainer == null)
            {
                return NotFound(new { success = false, message = "Antrenör bulunamadı" });
            }

            return Ok(new { success = true, data = trainer });
        }

        [HttpGet("specialty/{specialty}")]
        public async Task<IActionResult> GetTrainersBySpecialty(string specialty)
        {
            var trainers = await _context.Trainers
                .Include(t => t.Specialties)
                .Where(t => t.Specialties.Any(s => s.Specialty.ToLower().Contains(specialty.ToLower())))
                .Select(t => new
                {
                    t.Id,
                    t.Name,
                    t.Email,
                    Specialties = t.Specialties.Select(s => s.Specialty).ToList()
                })
                .ToListAsync();

            return Ok(new
            {
                success = true,
                filter = specialty,
                count = trainers.Count,
                data = trainers
            });
        }
    }
}
