using System.ComponentModel.DataAnnotations;

namespace CodeMentorAI.DTOs
{
    public class SubmissionRequest
    {
        [Required]
        [StringLength(10000, MinimumLength = 1)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [StringLength(30, MinimumLength = 1)]
        [RegularExpression(@"^(?!\s*$).+",
            ErrorMessage = "Language cannot be empty or whitespace.")]
        public string Language { get; set; } = "C#";

        [StringLength(80)]
        [RegularExpression(@"^(?!\s*$).*$",
            ErrorMessage = "Topic cannot contain only whitespace.")]
        public string Topic { get; set; } = string.Empty;

        [StringLength(5000)]
        public string Input { get; set; } = string.Empty;

        [StringLength(20000)]
        public string Output { get; set; } = string.Empty;

        [StringLength(20000)]
        public string Error { get; set; } = string.Empty;

        [StringLength(20000)]
        public string CompilationOutput { get; set; } = string.Empty;

        [StringLength(50)]
        public string Status { get; set; } = string.Empty;

        public double? ExecutionTime { get; set; }

        public double? MemoryUsed { get; set; }
    }
}