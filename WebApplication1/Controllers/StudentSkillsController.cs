using Asp.Versioning;
using CodeMentorAI.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CodeMentorAI.Controllers
{
    [Authorize]
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class StudentSkillsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public StudentSkillsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetMySkills()
        {
            var studentIdClaim = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(studentIdClaim, out int studentId))
            {
                return Unauthorized(new
                {
                    message = "Invalid student authentication."
                });
            }

            var skills = await _context.StudentSkills
                .Where(s => s.StudentId == studentId)
                .OrderByDescending(s => s.AverageScore)
                .Select(s => new
                {
                    skillId = s.SkillId,
                    topic = s.Topic,
                    totalAttempts = s.TotalAttempts,
                    averageScore = s.AverageScore,
                    lastPracticedAt = s.LastPracticedAt
                })
                .ToListAsync();

            return Ok(skills);
        }
    }
}
