
using Asp.Versioning;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CodeMentorAI.Controllers
{
    [Authorize]
    [EnableRateLimiting("CodeReviewPolicy")]
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class CodeReviewController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ICodeReviewService _reviewService;

        public CodeReviewController(
            AppDbContext context,
            ICodeReviewService reviewService)
        {
            _context = context;
            _reviewService = reviewService;
        }

        // POST: api/CodeReview/{submissionId}
        // POST: api/v1/CodeReview/{submissionId}

        [HttpPost("{submissionId:int}")]
        public async Task<IActionResult> ReviewSubmission(
            int submissionId)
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

            var submission = await _context.Submissions
                .FirstOrDefaultAsync(s =>
                    s.SubmissionId == submissionId &&
                    s.StudentId == studentId);

            if (submission == null)
            {
                return NotFound(new
                {
                    message = "Submission not found."
                });
            }

            // Get AI code review
            var aiResult = await _reviewService.ReviewCodeAsync(
                submission.Code,
                submission.Language,
                submission.Topic,
                HttpContext.RequestAborted
            );

            // Create review record
            var review = new Review
            {
                SubmissionId = submission.SubmissionId,
                Score = aiResult.Score,
                Feedback = aiResult.Feedback,
                Strengths = aiResult.Strengths,
                Improvements = aiResult.Improvements,
                ReviewedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);

            // Update student skill progress
            string topic = string.IsNullOrWhiteSpace(submission.Topic)
                ? "General"
                : submission.Topic.Trim();

            var studentSkill = await _context.StudentSkills
                .FirstOrDefaultAsync(s =>
                    s.StudentId == studentId &&
                    s.Topic == topic);

            if (studentSkill == null)
            {
                studentSkill = new StudentSkill
                {
                    StudentId = studentId,
                    Topic = topic,
                    TotalAttempts = 1,
                    AverageScore = aiResult.Score,
                    LastPracticedAt = DateTime.UtcNow
                };

                _context.StudentSkills.Add(studentSkill);
            }
            else
            {
                studentSkill.AverageScore =
                    ((studentSkill.AverageScore *
                      studentSkill.TotalAttempts)
                    + aiResult.Score)
                    / (studentSkill.TotalAttempts + 1);

                studentSkill.TotalAttempts++;

                studentSkill.LastPracticedAt = DateTime.UtcNow;
            }

            // Save review and skill progress
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "AI code review completed successfully!",
                reviewId = review.ReviewId,
                submissionId = submission.SubmissionId,
                score = review.Score,
                feedback = review.Feedback,
                strengths = review.Strengths,
                improvements = review.Improvements,
                correctedCode = aiResult.CorrectedCode,
                correctionExplanation = aiResult.CorrectionExplanation,
                reviewedAt = review.ReviewedAt
            });
        }
    }
}
