namespace FitnessCenter.Web.Models
{
    public class AIRequestDto
    {
        public decimal Height { get; set; }
        public decimal Weight { get; set; }
        public decimal? BodyFatPct { get; set; }
        public string BodyType { get; set; } = "";
        public string Goal { get; set; } = "";
        public string? AdditionalInfo { get; set; }
    }

    public class AIResponseDto
    {
        public bool Success { get; set; }
        public string? RecommendationText { get; set; }
        public string? ErrorMessage { get; set; }
        public int? SavedId { get; set; }
        public string? ModelVersion { get; set; }
        public string? TransformationImageBase64 { get; set; }

        public static AIResponseDto Ok(string recommendation, int savedId, string modelVersion, string? transformationImage = null)
        {
            return new AIResponseDto
            {
                Success = true,
                RecommendationText = recommendation,
                SavedId = savedId,
                ModelVersion = modelVersion,
                TransformationImageBase64 = transformationImage
            };
        }

        public static AIResponseDto Error(string message)
        {
            return new AIResponseDto
            {
                Success = false,
                ErrorMessage = message
            };
        }
    }
}
