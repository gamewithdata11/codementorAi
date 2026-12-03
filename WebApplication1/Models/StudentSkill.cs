
using System.ComponentModel.DataAnnotations;

namespace CodeMentorAI.Models
{
    public class StudentSkill
    {
        [Key]
        public int SkillId { get; set; }

        [Required]
        public int StudentId { get; set; }

        [Required]
        public string Topic { get; set; } = string.Empty;

        public int TotalAttempts { get; set; }

        public double AverageScore { get; set; }

        public DateTime? LastPracticedAt { get; set; }

        public Student? Student { get; set; }
    }
}
