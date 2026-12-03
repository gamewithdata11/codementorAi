
using System.ComponentModel.DataAnnotations;

namespace CodeMentorAI.DTOs
{
    public class ForgotPasswordRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}
