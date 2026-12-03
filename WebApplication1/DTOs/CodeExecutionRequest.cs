using System.ComponentModel.DataAnnotations;

namespace CodeMentorAI.DTOs
{
    public class CodeExecutionRequest
    {
        [Required]
        public string Language { get; set; } = string.Empty;

        [Required]
        public string Code { get; set; } = string.Empty;

        public string? Input { get; set; }
    }
}