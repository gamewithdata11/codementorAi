
namespace CodeMentorAI.Models
{
    public class PasswordResetToken
    {
        public int Id { get; set; }

        public int StudentId { get; set; }

        public string TokenHash { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }

        public bool IsUsed { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Student? Student { get; set; }
    }
}
