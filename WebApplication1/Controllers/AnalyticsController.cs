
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
    public class AnalyticsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AnalyticsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Analytics
        // GET: api/v1/Analytics

        [HttpGet]
        public async Task<IActionResult> GetAnalytics()
        {
            // Get authenticated student ID
            var studentIdClaim = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(studentIdClaim, out int studentId))
            {
                return Unauthorized(new
                {
                    message = "Invalid student authentication."
                });
            }

            // Get reviews belonging to this student
            var reviews = _context.Reviews
                .Join(
                    _context.Submissions,
                    review => review.SubmissionId,
                    submission => submission.SubmissionId,
                    (review, submission) => new
                    {
                        review.Score,
                        review.ReviewedAt,
                        submission.StudentId,
                        submission.Topic
                    })
                .Where(r => r.StudentId == studentId);

            // Calculate total reviews
            int totalReviews = await reviews.CountAsync();

            // Calculate performance statistics
            double averageScore = totalReviews > 0
                ? await reviews.AverageAsync(
                    r => (double)r.Score)
                : 0;

            int highestScore = totalReviews > 0
                ? await reviews.MaxAsync(r => r.Score)
                : 0;

            int lowestScore = totalReviews > 0
                ? await reviews.MinAsync(r => r.Score)
                : 0;

            // Count total coding attempts
            int totalAttempts = await _context.Submissions
                .CountAsync(s => s.StudentId == studentId);

            // Topic-wise performance
            var topicPerformance = await reviews
                .GroupBy(r => r.Topic ?? "General")
                .Select(g => new
                {
                    topic = g.Key,
                    totalReviews = g.Count(),
                    averageScore = Math.Round(
                        g.Average(r => (double)r.Score), 2)
                })
                .OrderByDescending(t => t.averageScore)
                .ToListAsync();

            // Recent performance
            var recentPerformance = await reviews
                .OrderByDescending(r => r.ReviewedAt)
                .Take(10)
                .Select(r => new
                {
                    score = r.Score,
                    topic = r.Topic,
                    reviewedAt = r.ReviewedAt
                })
                .ToListAsync();

            // Return analytics response
            return Ok(new
            {
                message = "Student analytics retrieved successfully!",

                overallPerformance = new
                {
                    totalAttempts,
                    totalReviews,
                    averageScore = Math.Round(averageScore, 2),
                    highestScore,
                    lowestScore
                },

                topicPerformance,

                recentPerformance
            });
        }
    }
}