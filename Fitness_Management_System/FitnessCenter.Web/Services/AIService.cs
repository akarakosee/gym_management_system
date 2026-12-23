using FitnessCenter.Web.Data;
using FitnessCenter.Web.Data.Entities;
using FitnessCenter.Web.Helpers;
using FitnessCenter.Web.Models;

namespace FitnessCenter.Web.Services
{
    public class AIService
    {
        private readonly FitnessDbContext _context;
        private readonly GroqApiClient _groqClient;
        private readonly PollinationsClient _pollinationsClient;

        public AIService(FitnessDbContext context, GroqApiClient groqClient, PollinationsClient pollinationsClient)
        {
            _context = context;
            _groqClient = groqClient;
            _pollinationsClient = pollinationsClient;
        }

        // Kullanıcıya özel fitness önerisi oluşturuyorum
        public async Task<AIResponseDto> GenerateFitnessRecommendationAsync(int userId, AIRequestDto request)
        {
            try
            {
                var systemPrompt = @"Sen deneyimli bir fitness ve beslenme uzmanısın. 
Kullanıcının verilerine göre kişiselleştirilmiş bir fitness ve beslenme planı oluştur.
Yanıtını Türkçe ve Markdown formatında ver.
Şu başlıkları kullan: Analiz, Beslenme Planı, Antrenman Programı, Öneriler.";

                var userPrompt = $@"Kullanıcı bilgileri:
- Boy: {request.Height} cm
- Kilo: {request.Weight} kg
- Vücut yağ oranı: {(request.BodyFatPct.HasValue ? $"%{request.BodyFatPct}" : "Belirtilmedi")}
- Vücut tipi: {request.BodyType}
- Hedef: {request.Goal}
{(string.IsNullOrEmpty(request.AdditionalInfo) ? "" : $"- Ek bilgi: {request.AdditionalInfo}")}

Bu bilgilere göre kişiselleştirilmiş bir fitness ve beslenme planı oluştur.";

                var recommendation = await _groqClient.GetChatCompletionAsync(systemPrompt, userPrompt);

                var entity = new AIRecommendation
                {
                    UserId = userId,
                    InputWeight = request.Weight,
                    InputHeight = request.Height,
                    InputBodyFat = request.BodyFatPct,
                    InputGoal = request.Goal,
                    RecommendationText = recommendation,
                    ModelVersion = GroqApiClient.DefaultModel,
                    CreatedAt = DateTime.UtcNow
                };

                _context.AIRecommendations.Add(entity);
                await _context.SaveChangesAsync();

                string? transformationImage = null;
                try
                {
                    var transformResult = await _pollinationsClient.GenerateTransformationAsync("", request.Goal);
                    if (transformResult.Success)
                        transformationImage = transformResult.ImageBase64;
                }
                catch { }

                return AIResponseDto.Ok(recommendation, entity.Id, GroqApiClient.DefaultModel, transformationImage);
            }
            catch (Exception ex)
            {
                return AIResponseDto.Error($"Öneri oluşturulamadı: {ex.Message}");
            }
        }

        public async Task<AIResponseDto> GenerateVisionRecommendationAsync(int userId, AIRequestDto request, string imageBase64, string mediaType)
        {
            try
            {
                // Not: Groq Vision modelleri (llama-3.2-11b-vision, llama-3.2-90b-vision) 
                // Aralık 2024 itibarıyla deprecated edildi.
                // Bu nedenle görüntü analizi yerine, kullanıcının verilerine dayalı
                // metin tabanlı öneri oluşturuyoruz.
                
                var systemPrompt = @"Sen deneyimli bir fitness ve beslenme uzmanısın.
Kullanıcının fiziksel verilerini analiz ederek kişiselleştirilmiş öneriler sun.
Yanıtını Türkçe ve Markdown formatında ver.
Şu başlıkları kullan: Vücut Analizi, Beslenme Planı, Antrenman Programı, Öneriler.";

                var userPrompt = $@"Kullanıcı bilgileri:
- Boy: {request.Height} cm
- Kilo: {request.Weight} kg
- Vücut yağ oranı: {(request.BodyFatPct.HasValue ? $"%{request.BodyFatPct}" : "Belirtilmedi")}
- Vücut tipi: {request.BodyType}
- Hedef: {request.Goal}

Bu bilgilere göre detaylı bir vücut analizi yaparak kişiselleştirilmiş fitness ve beslenme planı oluştur.
Kullanıcının mevcut durumunu değerlendir ve hedefine ulaşması için kapsamlı bir yol haritası sun.";

                var recommendation = await _groqClient.GetChatCompletionAsync(systemPrompt, userPrompt);

                var entity = new AIRecommendation
                {
                    UserId = userId,
                    InputWeight = request.Weight,
                    InputHeight = request.Height,
                    InputBodyFat = request.BodyFatPct,
                    InputGoal = request.Goal,
                    RecommendationText = recommendation,
                    ModelVersion = GroqApiClient.DefaultModel,
                    CreatedAt = DateTime.UtcNow
                };

                _context.AIRecommendations.Add(entity);
                await _context.SaveChangesAsync();

                // Pollinations ile hedef görüntüsü oluştur
                string? transformationImage = null;
                try
                {
                    var transformResult = await _pollinationsClient.GenerateTransformationAsync("", request.Goal);
                    if (transformResult.Success)
                        transformationImage = transformResult.ImageBase64;
                }
                catch { }

                return AIResponseDto.Ok(recommendation, entity.Id, GroqApiClient.DefaultModel, transformationImage);
            }
            catch (Exception ex)
            {
                return AIResponseDto.Error($"Öneri oluşturulamadı: {ex.Message}");
            }
        }

        public List<AIRecommendation> GetUserHistory(int userId)
        {
            return _context.AIRecommendations
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToList();
        }

        public AIRecommendation? GetRecommendationById(int id)
        {
            return _context.AIRecommendations.FirstOrDefault(r => r.Id == id);
        }
    }
}
