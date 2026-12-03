
using Microsoft.AspNetCore.RateLimiting;
using Asp.Versioning;
using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CodeMentorAI.Controllers
{
    [ApiVersion("1.0")]
    [Authorize]
    [EnableRateLimiting("SubmissionPolicy")]
    [Route("api/[controller]")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    public class SubmissionsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SubmissionsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok(new
            {
                message = "JWT Authentication successful!"
            });
        }

        // Save code and execution results
        [HttpPost]
        public async Task<IActionResult> SubmitCode(
            [FromBody] SubmissionRequest request)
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

            var studentExists = await _context.Students
                .AnyAsync(s => s.StudentId == studentId);

            if (!studentExists)
            {
                return Unauthorized(new
                {
                    message = "Student account not found."
                });
            }

            var submission = new Submission
            {
                StudentId = studentId,
                Code = request.Code,
                Language = request.Language,
                Topic = request.Topic,
                Input = request.Input,
                Output = request.Output,
                Error = request.Error,
                CompilationOutput = request.CompilationOutput,
                Status = request.Status,
                ExecutionTime = request.ExecutionTime,
                MemoryUsed = request.MemoryUsed,
                SubmittedAt = DateTime.UtcNow
            };

            _context.Submissions.Add(submission);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Code and execution results saved successfully!",
                submissionId = submission.SubmissionId,
                studentId = submission.StudentId,
                language = submission.Language,
                topic = submission.Topic,
                status = submission.Status,
                submittedAt = submission.SubmittedAt
            });
        }

        // Get current student's submission history
        [HttpGet]
        public async Task<IActionResult> GetMySubmissions()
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

            var submissions = await _context.Submissions
                .Where(s => s.StudentId == studentId)
                .OrderByDescending(s => s.SubmittedAt)
                .Select(s => new
                {
                    s.SubmissionId,
                    s.Code,
                    s.Language,
                    s.Topic,
                    s.Input,
                    s.Output,
                    s.Error,
                    s.CompilationOutput,
                    s.Status,
                    s.ExecutionTime,
                    s.MemoryUsed,
                    s.SubmittedAt
                })
                .ToListAsync();

            return Ok(submissions);
        }
    }
}
