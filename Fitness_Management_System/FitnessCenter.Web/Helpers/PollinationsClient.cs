using System.Web;

namespace FitnessCenter.Web.Helpers
{
    public class PollinationsClient
    {
        private readonly HttpClient _httpClient;
        private const string BaseUrl = "https://image.pollinations.ai/prompt/";

        public PollinationsClient()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(60);
        }

        // Kullanıcının hedefine göre dönüşüm görüntüsü oluşturuyorum
        public async Task<TransformationResponse> GenerateTransformationAsync(string inputImageBase64, string goal)
        {
            try
            {
                var prompt = goal.ToLower() switch
                {
                    "bulk" => "fit muscular athletic person, gym, healthy lifestyle, professional photo",
                    "cut" => "lean toned athletic person, fitness, healthy body, professional photo",
                    "maintain" => "healthy fit person, balanced physique, wellness, professional photo",
                    _ => "fit healthy athletic person, gym, professional photo"
                };

                var encodedPrompt = HttpUtility.UrlEncode(prompt);
                var url = $"{BaseUrl}{encodedPrompt}?width=512&height=512&seed={Random.Shared.Next(1000)}";

                var response = await _httpClient.GetAsync(url);
                
                if (!response.IsSuccessStatusCode)
                    return new TransformationResponse { Success = false };

                var imageBytes = await response.Content.ReadAsByteArrayAsync();
                return new TransformationResponse 
                { 
                    Success = true,
                    ImageBase64 = Convert.ToBase64String(imageBytes),
                    ContentType = "image/png"
                };
            }
            catch
            {
                return new TransformationResponse { Success = false };
            }
        }
    }

    public class TransformationResponse
    {
        public bool Success { get; set; }
        public string? ImageBase64 { get; set; }
        public string? ContentType { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
