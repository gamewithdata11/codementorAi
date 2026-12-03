
namespace CodeMentorAI.DTOs
{
    public class CodeReviewResult
    {
        public int Score { get; set; }

        public string Feedback { get; set; } = string.Empty;

        public string Strengths { get; set; } = string.Empty;

        public string Improvements { get; set; } = string.Empty;

        // New AI-generated fields
        public string CorrectedCode { get; set; } = string.Empty;

        public string CorrectionExplanation { get; set; } = string.Empty;
    }
}
