using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using CodeMentorAI.Data;

namespace CodeMentorAI.Controllers
{
    [Authorize]
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class PracticeHistoryController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PracticeHistoryController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetPracticeHistory()
        {
            var studentIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(studentIdValue, out int studentId))
            {
                return Unauthorized();
            }

            var history = await (
                from review in _context.Reviews
                join submission in _context.Submissions
                    on review.SubmissionId equals submission.SubmissionId
                where submission.StudentId == studentId
                orderby review.ReviewedAt descending
                select new
                {
                    submissionId = submission.SubmissionId,
                    language = submission.Language,
                    topic = submission.Topic,
                    score = review.Score,
                    submittedAt = submission.SubmittedAt,
                    reviewedAt = review.ReviewedAt
                }
            ).ToListAsync();

            return Ok(history);
        }
    }
}

