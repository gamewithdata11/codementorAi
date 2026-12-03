using Asp.Versioning;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CodeMentorAI.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class PasswordResetController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<PasswordResetController> _logger;

        public PasswordResetController(
            AppDbContext context,
            IEmailService emailService,
            IConfiguration configuration,
            ILogger<PasswordResetController> logger)
        {
            _context = context;
            _emailService = emailService;
            _configuration = configuration;
            _logger = logger;
        }

        [AllowAnonymous]
        [EnableRateLimiting("ForgotPasswordPolicy")]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(
    ForgotPasswordRequest request)
        {
            const string responseMessage =
                "If an account exists with that email, a password reset link will be sent.";

            var email = request.Email.Trim();

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.Email == email);

            // Always return the same response to avoid revealing
            // whether an email address has an account.
            if (student == null)
            {
                return Ok(new { message = responseMessage });
            }

            try
            {
                // Invalidate previous unused reset tokens.
                var oldTokens = await _context.PasswordResetTokens
                    .Where(t => t.StudentId == student.StudentId && !t.IsUsed)
                    .ToListAsync();

                foreach (var oldToken in oldTokens)
                {
                    oldToken.IsUsed = true;
                }

                // Generate a secure random token.
                string token = PasswordResetTokenHelper.GenerateToken();

                // Store only its SHA-256 hash.
                var resetToken = new PasswordResetToken
                {
                    StudentId = student.StudentId,
                    TokenHash = PasswordResetTokenHelper.HashToken(token),
                    ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                    IsUsed = false,
                    CreatedAt = DateTime.UtcNow
                };

                _context.PasswordResetTokens.Add(resetToken);

                await _context.SaveChangesAsync();

                // Read the frontend base URL from configuration.
                string baseUrl =
                    _configuration["AppSettings:BaseUrl"]
                    ?? throw new InvalidOperationException(
                        "AppSettings:BaseUrl is missing.");

                baseUrl = baseUrl.TrimEnd('/');

                string resetLink =
                    $"{baseUrl}/reset-password.html" +
                    $"?email={Uri.EscapeDataString(email)}" +
                    $"&token={Uri.EscapeDataString(token)}";

                string emailBody = $@"
                    <h2>CodeMentorAI Password Reset</h2>
                    <p>We received a request to reset your password.</p>
                    <p>Click the link below to create a new password:</p>
                    <p>
                        <a href=""{resetLink}"">Reset My Password</a>
                    </p>
                    <p>This link expires in 15 minutes and can only be used once.</p>
                    <p>If you did not request this, you can ignore this email.</p>";

                await _emailService.SendEmailAsync(
                    email,
                    "CodeMentorAI - Password Reset",
                    emailBody);

                return Ok(new { message = responseMessage });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Password reset email processing failed.");

                // Do not expose internal errors or account information.
                return Ok(new { message = responseMessage });
            }
        }

        [AllowAnonymous]
        [EnableRateLimiting("ResetPasswordPolicy")]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(
            ResetPasswordRequest request)
        {
            var email = request.Email.Trim();

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.Email == email);

            if (student == null)
            {
                return BadRequest(new
                {
                    message = "Invalid or expired password reset link."
                });
            }

            string submittedTokenHash =
                PasswordResetTokenHelper.HashToken(request.Token);

            var resetTokens = await _context.PasswordResetTokens
                .Where(t =>
                    t.StudentId == student.StudentId &&
                    !t.IsUsed &&
                    t.ExpiresAt > DateTime.UtcNow)
                .ToListAsync();

            var validToken = resetTokens.FirstOrDefault(t =>
                CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(t.TokenHash),
                    Convert.FromHexString(submittedTokenHash)));

            if (validToken == null)
            {
                return BadRequest(new
                {
                    message = "Invalid or expired password reset link."
                });
            }

            var passwordHasher = new PasswordHasher<Student>();

            student.PasswordHash = passwordHasher.HashPassword(
                student,
                request.NewPassword);

            // Invalidate all remaining reset tokens for this student
            foreach (var token in resetTokens)
            {
                token.IsUsed = true;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Password reset successfully!"
            });
        }

    }
}
