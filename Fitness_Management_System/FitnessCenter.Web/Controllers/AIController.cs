using Microsoft.AspNetCore.Mvc;
using FitnessCenter.Web.Filters;
using FitnessCenter.Web.Services;
using FitnessCenter.Web.Models;

namespace FitnessCenter.Web.Controllers
{
    /// <summary>
    /// AI Fitness Asistanı Controller
    /// 
    /// Groq API üzerinden Llama 3.3 70B modelini kullanarak
    /// kişiselleştirilmiş fitness ve beslenme önerileri sunar.
    /// </summary>
    [RoleAuthorize("Member")]
    public class AIController : Controller
    {
        private readonly UserService _userService;
        private readonly AIService _aiService;

        public AIController(UserService userService, AIService aiService)
        {
            _userService = userService;
            _aiService = aiService;
        }

        /// <summary>
        /// AI Öneri sayfasını gösterir
        /// </summary>
        public IActionResult Recommendation()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            var user = _userService.GetMemberByEmail(userEmail);
            
            ViewBag.UserWeight = user?.Weight;
            ViewBag.UserHeight = user?.Height;
            ViewBag.UserBodyFatPercentage = user?.BodyFatPercentage;
            
            return View();
        }

        /// <summary>
        /// AI önerisi oluşturur
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> GenerateRecommendation([FromBody] AIRequestDto request)
        {
            // Kullanıcı bilgilerini al
            var userEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail))
            {
                return Json(AIResponseDto.Error("Oturum süresi dolmuş. Lütfen tekrar giriş yapın."));
            }

            var user = _userService.GetMemberByEmail(userEmail);
            if (user == null)
            {
                return Json(AIResponseDto.Error("Kullanıcı bulunamadı."));
            }

            // Kullanıcı ID'sini al
            var userId = _userService.GetUserIdByEmail(userEmail);
            if (userId == null)
            {
                return Json(AIResponseDto.Error("Kullanıcı ID'si bulunamadı."));
            }

            // Profildeki boy/kilo değerlerini kullan (form'dan değil)
            if (user.Height.HasValue) request.Height = (decimal)user.Height.Value;
            if (user.Weight.HasValue) request.Weight = (decimal)user.Weight.Value;
            if (user.BodyFatPercentage.HasValue) request.BodyFatPct = (decimal)user.BodyFatPercentage.Value;

            // AI servisini çağır
            var response = await _aiService.GenerateFitnessRecommendationAsync(userId.Value, request);

            return Json(response);
        }

        /// <summary>
        /// Kullanıcının geçmiş AI önerilerini gösterir
        /// </summary>
        public IActionResult History()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail))
            {
                return RedirectToAction("Login", "Account");
            }

            var userId = _userService.GetUserIdByEmail(userEmail);
            if (userId == null)
            {
                return RedirectToAction("Recommendation");
            }

            var history = _aiService.GetUserHistory(userId.Value);
            return View(history);
        }

        /// <summary>
        /// Görüntü destekli AI önerisi oluşturur (Vision AI)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> GenerateVisionRecommendation(
            [FromForm] string bodyType,
            [FromForm] string goal,
            [FromForm] IFormFile? image)
        {
            // Kullanıcı bilgilerini al
            var userEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail))
            {
                return Json(AIResponseDto.Error("Oturum süresi dolmuş. Lütfen tekrar giriş yapın."));
            }

            var user = _userService.GetMemberByEmail(userEmail);
            if (user == null)
            {
                return Json(AIResponseDto.Error("Kullanıcı bulunamadı."));
            }

            var userId = _userService.GetUserIdByEmail(userEmail);
            if (userId == null)
            {
                return Json(AIResponseDto.Error("Kullanıcı ID'si bulunamadı."));
            }

            // Request DTO oluştur
            var request = new AIRequestDto
            {
                BodyType = bodyType,
                Goal = goal,
                Height = user.Height.HasValue ? (decimal)user.Height.Value : 0,
                Weight = user.Weight.HasValue ? (decimal)user.Weight.Value : 0,
                BodyFatPct = user.BodyFatPercentage.HasValue ? (decimal)user.BodyFatPercentage.Value : null
            };

            // Görüntü işleme
            string? base64Image = null;
            string imageMediaType = "image/jpeg";

            if (image != null && image.Length > 0)
            {
                // Max 4MB kontrolü (Groq limiti)
                if (image.Length > 4 * 1024 * 1024)
                {
                    return Json(AIResponseDto.Error("Görüntü dosyası 4MB'dan büyük olamaz."));
                }

                // Desteklenen formatlar
                var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/webp" };
                if (!allowedTypes.Contains(image.ContentType.ToLower()))
                {
                    return Json(AIResponseDto.Error("Sadece JPEG, PNG veya WebP formatları desteklenir."));
                }

                imageMediaType = image.ContentType;

                // Base64'e çevir
                using var memoryStream = new MemoryStream();
                await image.CopyToAsync(memoryStream);
                base64Image = Convert.ToBase64String(memoryStream.ToArray());
            }

            // Vision AI veya normal AI çağır
            AIResponseDto response;
            if (!string.IsNullOrEmpty(base64Image))
            {
                response = await _aiService.GenerateVisionRecommendationAsync(
                    userId.Value, request, base64Image, imageMediaType);
            }
            else
            {
                response = await _aiService.GenerateFitnessRecommendationAsync(userId.Value, request);
            }

            return Json(response);
        }

        /// <summary>
        /// Ayrı endpoint: Pollinations.ai ile dönüşüm görüntüsü üretir
        /// Frontend bu endpoint'i asenkron olarak çağırır
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> GenerateTransformationImage([FromBody] TransformationRequest request)
        {
            try
            {
                var pollinationsClient = HttpContext.RequestServices.GetRequiredService<FitnessCenter.Web.Helpers.PollinationsClient>();
                
                var response = await pollinationsClient.GenerateTransformationAsync(
                    "", // Artık img2img kullanmıyoruz, text-to-image
                    request.Goal);

                if (response.Success && !string.IsNullOrEmpty(response.ImageBase64))
                {
                    return Json(new { 
                        success = true, 
                        imageBase64 = response.ImageBase64,
                        contentType = response.ContentType
                    });
                }
                
                return Json(new { 
                    success = false, 
                    error = response.ErrorMessage ?? "Görüntü üretilemedi" 
                });
            }
            catch (Exception ex)
            {
                return Json(new { 
                    success = false, 
                    error = "Görüntü servisi şu anda kullanılamıyor" 
                });
            }
        }
    }

    /// <summary>
    /// Dönüşüm görüntüsü isteği
    /// </summary>
    public class TransformationRequest
    {
        public string Goal { get; set; } = "";
    }
}
