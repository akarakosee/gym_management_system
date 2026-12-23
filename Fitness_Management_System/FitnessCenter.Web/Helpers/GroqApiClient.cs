using System.Text;
using System.Text.Json;

namespace FitnessCenter.Web.Helpers
{
    public class GroqApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private const string BaseUrl = "https://api.groq.com/openai/v1/chat/completions";
        public const string DefaultModel = "llama-3.3-70b-versatile";
        public const string VisionModel = "llama-3.2-11b-vision-preview";

        public GroqApiClient(IConfiguration configuration)
        {
            _httpClient = new HttpClient();
            _apiKey = configuration["GROQ_API_KEY"] ?? "";
        }

        public async Task<string> GetChatCompletionAsync(string systemPrompt, string userPrompt, string model = DefaultModel)
        {
            var requestBody = new
            {
                model = model,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                },
                max_tokens = 2048,
                temperature = 0.7
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Post, BaseUrl);
            request.Headers.Add("Authorization", $"Bearer {_apiKey}");
            request.Content = content;

            var response = await _httpClient.SendAsync(request);
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"API hatası: {response.StatusCode} - {responseText}");
            }

            using var doc = JsonDocument.Parse(responseText);
            var resultContent = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return resultContent ?? "";
        }

        public async Task<string> GetVisionCompletionAsync(string systemPrompt, string userPrompt, string imageBase64, string model = VisionModel)
        {
            var requestBody = new
            {
                model = model,
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new {
                        role = "user",
                        content = new object[]
                        {
                            new { type = "text", text = userPrompt },
                            new {
                                type = "image_url",
                                image_url = new { url = $"data:image/jpeg;base64,{imageBase64}" }
                            }
                        }
                    }
                },
                max_tokens = 2048,
                temperature = 0.7
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Post, BaseUrl);
            request.Headers.Add("Authorization", $"Bearer {_apiKey}");
            request.Content = content;

            var response = await _httpClient.SendAsync(request);
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Vision API hatası: {response.StatusCode} - {responseText}");
            }

            using var doc = JsonDocument.Parse(responseText);
            var resultContent = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return resultContent ?? "";
        }
    }
}
