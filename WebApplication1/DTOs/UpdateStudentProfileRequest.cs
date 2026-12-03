using System.ComponentModel.DataAnnotations;

namespace CodeMentorAI.DTOs
{
    public class UpdateStudentProfileRequest
    {
        [Required]
        [StringLength(100, MinimumLength = 2)]
        [RegularExpression(
            @"^(?!\s*$).+",
            ErrorMessage = "Full name cannot contain only whitespace.")]
        public string FullName { get; set; } = string.Empty;
    }
}