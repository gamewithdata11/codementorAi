
using System.ComponentModel.DataAnnotations;

namespace CodeMentorAI.Models
{
    public class Student
    {
        [Key]
        public int StudentId { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public int TokenVersion { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Registration email verification
        public bool IsEmailVerified { get; set; } = false;

        public string? EmailVerificationTokenHash { get; set; }

        public DateTime? EmailVerificationTokenExpiresAt { get; set; }

        // Pending email-change verification
        public string? PendingEmail { get; set; }

        public string? EmailChangeTokenHash { get; set; }

        public DateTime? EmailChangeTokenExpiresAt { get; set; }
    }
}
