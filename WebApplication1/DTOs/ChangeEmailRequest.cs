using System.ComponentModel.DataAnnotations;

namespace CodeMentorAI.DTOs
{
    public class ChangeEmailRequest
    {
        [Required]
        [EmailAddress]
        [StringLength(254)]
        public string NewEmail { get; set; } = string.Empty;
    }
}