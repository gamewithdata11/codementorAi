
using System.ComponentModel.DataAnnotations;

namespace CodeMentorAI.Models
{
    public class Review
    {
        [Key]
        public int ReviewId { get; set; }

        [Required]
        public int SubmissionId { get; set; }

        public int Score { get; set; }

        public string Feedback { get; set; } = string.Empty;

        public string Strengths { get; set; } = string.Empty;

        public string Improvements { get; set; } = string.Empty;

        public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;

        public Submission? Submission { get; set; }
    }
}
