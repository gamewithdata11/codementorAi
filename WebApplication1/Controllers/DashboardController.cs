
using Asp.Versioning;
using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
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
    public class DashboardController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Dashboard
        // GET: api/v1/Dashboard
        [HttpGet]
        public async Task<IActionResult> GetDashboard()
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

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.StudentId == studentId);

            if (student == null)
            {
                return NotFound(new
                {
                    message = "Student not found."
                });
            }

            int totalSubmissions = await _context.Submissions
                .CountAsync(s => s.StudentId == studentId);

            var studentReviews = _context.Reviews
                .Where(r => _context.Submissions.Any(s =>
                    s.SubmissionId == r.SubmissionId &&
                    s.StudentId == studentId));

            int totalReviews = await studentReviews.CountAsync();

            double averageScore = totalReviews > 0
                ? await studentReviews.AverageAsync(
                    r => (double)r.Score)
                : 0;

            int skillsLearned = await _context.StudentSkills
                .CountAsync(s => s.StudentId == studentId);

            var recentSubmissions = await _context.Submissions
                .Where(s => s.StudentId == studentId)
                .OrderByDescending(s => s.SubmittedAt)
                .Take(5)
                .Select(s => new
                {
                    submissionId = s.SubmissionId,
                    topic = s.Topic,
                    language = s.Language,
                    submittedAt = s.SubmittedAt
                })
                .ToListAsync();

            return Ok(new
            {
                message = "Student dashboard retrieved successfully!",

                student = new
                {
                    studentId = student.StudentId,
                    fullName = student.FullName,
                    email = student.Email,
                    createdAt = student.CreatedAt
                },

                statistics = new
                {
                    totalSubmissions,
                    totalReviews,
                    averageScore = Math.Round(averageScore, 2),
                    skillsLearned
                },

                recentSubmissions
            });
        }

        // PUT: api/Dashboard/profile
        // PUT: api/v1/Dashboard/profile
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile(
            UpdateStudentProfileRequest request)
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

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.StudentId == studentId);

            if (student == null)
            {
                return NotFound(new
                {
                    message = "Student not found."
                });
            }

            string updatedName = request.FullName.Trim();

            student.FullName = updatedName;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Profile updated successfully!",

                student = new
                {
                    studentId = student.StudentId,
                    fullName = student.FullName,
                    email = student.Email,
                    createdAt = student.CreatedAt
                }
            });
        }

        // POST: api/Dashboard/change-password
        // POST: api/v1/Dashboard/change-password
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordRequest request)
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

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.StudentId == studentId);

            if (student == null)
            {
                return NotFound(new
                {
                    message = "Student not found."
                });
            }

            var passwordHasher = new PasswordHasher<Student>();

            var verificationResult =
                passwordHasher.VerifyHashedPassword(
                    student,
                    student.PasswordHash,
                    request.CurrentPassword);

            if (verificationResult ==
                PasswordVerificationResult.Failed)
            {
                return BadRequest(new
                {
                    message = "Current password is incorrect."
                });
            }

            if (request.CurrentPassword == request.NewPassword)
            {
                return BadRequest(new
                {
                    message = "New password must be different from current password."
                });
            }

            student.PasswordHash = passwordHasher.HashPassword(
                student,
                request.NewPassword);

            // Invalidate all previously issued JWT tokens
            student.TokenVersion++;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Password changed successfully!"
            });
        }
    }
}
