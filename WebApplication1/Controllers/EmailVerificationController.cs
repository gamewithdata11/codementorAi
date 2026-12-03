
using System.Security.Claims;
using System.Security.Cryptography;
using System.ComponentModel.DataAnnotations;

using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Services;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CodeMentorAI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmailVerificationController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;

        public EmailVerificationController(
            AppDbContext context,
            IEmailService emailService,
            IConfiguration configuration)
        {
            _context = context;
            _emailService = emailService;
            _configuration = configuration;
        }

        // VERIFY REGISTRATION EMAIL
        [AllowAnonymous]
        [HttpGet("verify")]
        public async Task<IActionResult> Verify(
            [FromQuery] string email,
            [FromQuery] string token)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(token))
            {
                return BadRequest(new
                {
                    message = "Invalid verification link."
                });
            }

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.Email == email);

            if (student == null)
            {
                return BadRequest(new
                {
                    message = "Invalid verification link."
                });
            }

            if (student.IsEmailVerified)
            {
                return Ok(new
                {
                    message = "Your email is already verified. You can log in."
                });
            }

            if (string.IsNullOrEmpty(
                    student.EmailVerificationTokenHash) ||
                student.EmailVerificationTokenExpiresAt == null ||
                student.EmailVerificationTokenExpiresAt <= DateTime.UtcNow)
            {
                return BadRequest(new
                {
                    message = "Verification link is invalid or expired."
                });
            }

            if (!TokenMatches(
                token,
                student.EmailVerificationTokenHash))
            {
                return BadRequest(new
                {
                    message = "Verification link is invalid or expired."
                });
            }

            student.IsEmailVerified = true;
            student.EmailVerificationTokenHash = null;
            student.EmailVerificationTokenExpiresAt = null;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Email verified successfully! You can now log in."
            });
        }

        // RESEND REGISTRATION VERIFICATION EMAIL
        [AllowAnonymous]
        [EnableRateLimiting("EmailVerificationPolicy")]
        [HttpPost("resend")]
        public async Task<IActionResult> Resend(
            [FromBody] ResendVerificationRequest request)
        {
            var email = request.Email.Trim();

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.Email == email);

            // Generic response prevents account enumeration
            if (student == null || student.IsEmailVerified)
            {
                return Ok(new
                {
                    message = "If your account requires verification, a new email will be sent."
                });
            }

            var verificationToken =
                PasswordResetTokenHelper.GenerateToken();

            student.EmailVerificationTokenHash =
                PasswordResetTokenHelper.HashToken(verificationToken);

            student.EmailVerificationTokenExpiresAt =
                DateTime.UtcNow.AddMinutes(30);

            await _context.SaveChangesAsync();

            var baseUrl = _configuration["AppSettings:BaseUrl"]
                ?? throw new InvalidOperationException(
                    "AppSettings:BaseUrl is missing.");

            var verificationLink =
                $"{baseUrl.TrimEnd('/')}/verify-email.html" +
                $"?token={Uri.EscapeDataString(verificationToken)}" +
                $"&email={Uri.EscapeDataString(student.Email)}";

            var emailBody = $"""
                <h2>Verify Your CodeMentorAI Email</h2>
                <p>Hello {System.Net.WebUtility.HtmlEncode(student.FullName)},</p>
                <p>Click the link below to verify your email address:</p>
                <p>
                    <a href="{verificationLink}">
                        Verify My Email
                    </a>
                </p>
                <p>This link expires in 30 minutes.</p>
                """;

            try
            {
                await _emailService.SendEmailAsync(
                    student.Email,
                    "Verify Your CodeMentorAI Email",
                    emailBody);
            }
            catch (Exception)
            {
                return StatusCode(503, new
                {
                    message = "Unable to send verification email. Please try again later."
                });
            }

            return Ok(new
            {
                message = "If your account requires verification, a new email will be sent."
            });
        }

        // REQUEST EMAIL CHANGE
        [Authorize]
        [EnableRateLimiting("EmailVerificationPolicy")]
        [HttpPost("request-email-change")]
        public async Task<IActionResult> RequestEmailChange(
            [FromBody] ChangeEmailRequest request)
        {
            var studentIdValue = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(studentIdValue, out int studentId))
            {
                return Unauthorized();
            }

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.StudentId == studentId);

            if (student == null)
            {
                return NotFound(new
                {
                    message = "Student account not found."
                });
            }

            var newEmail = request.NewEmail.Trim().ToLowerInvariant();

            var currentEmail = student.Email.Trim().ToLowerInvariant();

            if (newEmail == currentEmail)
            {
                return BadRequest(new
                {
                    message = "The new email is the same as your current email."
                });
            }

            var emailExists = await _context.Students
                .AnyAsync(s =>
                    s.StudentId != studentId &&
                    s.Email.ToLower() == newEmail);

            if (emailExists)
            {
                return Conflict(new
                {
                    message = "This email address is already registered."
                });
            }

            var verificationToken =
                PasswordResetTokenHelper.GenerateToken();

            student.PendingEmail = newEmail;

            student.EmailChangeTokenHash =
                PasswordResetTokenHelper.HashToken(verificationToken);

            student.EmailChangeTokenExpiresAt =
                DateTime.UtcNow.AddMinutes(30);

            await _context.SaveChangesAsync();

            var baseUrl = _configuration["AppSettings:BaseUrl"]
                ?? throw new InvalidOperationException(
                    "AppSettings:BaseUrl is missing.");

            var verificationLink =
                $"{baseUrl.TrimEnd('/')}/api/EmailVerification/verify-email-change" +
                $"?studentId={studentId}" +
                $"&token={Uri.EscapeDataString(verificationToken)}";

            var emailBody = $"""
                <h2>Confirm Your CodeMentorAI Email Change</h2>
                <p>Hello {System.Net.WebUtility.HtmlEncode(student.FullName)},</p>
                <p>You requested to change your account email address.</p>
                <p>Click below to confirm your new email address:</p>
                <p>
                    <a href="{verificationLink}">
                        Confirm New Email
                    </a>
                </p>
                <p>This link expires in 30 minutes.</p>
                <p>If you did not request this change, ignore this email.</p>
                """;

            try
            {
                await _emailService.SendEmailAsync(
                    newEmail,
                    "Confirm Your New CodeMentorAI Email",
                    emailBody);
            }
            catch (Exception)
            {
                // Remove the pending request if email delivery fails.
                student.PendingEmail = null;
                student.EmailChangeTokenHash = null;
                student.EmailChangeTokenExpiresAt = null;

                await _context.SaveChangesAsync();

                return StatusCode(503, new
                {
                    message = "Unable to send verification email. Please try again later."
                });
            }

            return Ok(new
            {
                message = "A verification link has been sent to your new email address."
            });
        }

        // VERIFY AND COMPLETE EMAIL CHANGE
        [AllowAnonymous]
        [HttpGet("verify-email-change")]
        public async Task<IActionResult> VerifyEmailChange(
            [FromQuery] int studentId,
            [FromQuery] string token)
        {
            if (studentId <= 0 ||
                string.IsNullOrWhiteSpace(token))
            {
                return BadRequest(new
                {
                    message = "Invalid email change verification link."
                });
            }

            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.StudentId == studentId);

            if (student == null ||
                string.IsNullOrWhiteSpace(student.PendingEmail) ||
                string.IsNullOrWhiteSpace(student.EmailChangeTokenHash) ||
                student.EmailChangeTokenExpiresAt == null ||
                student.EmailChangeTokenExpiresAt <= DateTime.UtcNow)
            {
                return BadRequest(new
                {
                    message = "Email change verification link is invalid or expired."
                });
            }

            if (!TokenMatches(
                token,
                student.EmailChangeTokenHash))
            {
                return BadRequest(new
                {
                    message = "Email change verification link is invalid or expired."
                });
            }

            var pendingEmail = student.PendingEmail.Trim().ToLowerInvariant();

            var emailExists = await _context.Students
                .AnyAsync(s =>
                    s.StudentId != studentId &&
                    s.Email.ToLower() == pendingEmail);

            if (emailExists)
            {
                student.PendingEmail = null;
                student.EmailChangeTokenHash = null;
                student.EmailChangeTokenExpiresAt = null;

                await _context.SaveChangesAsync();

                return Conflict(new
                {
                    message = "This email address is already registered."
                });
            }

            // Complete the email change only after verification.
            student.Email = pendingEmail;
            student.IsEmailVerified = true;

            // Invalidate all previously issued JWT tokens.
            student.TokenVersion++;

            // Clear pending email verification data.
            student.PendingEmail = null;
            student.EmailChangeTokenHash = null;
            student.EmailChangeTokenExpiresAt = null;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Your email address has been changed and verified successfully. Please log in again."
            });
        }

        // CONSTANT-TIME TOKEN COMPARISON
        private static bool TokenMatches(
            string submittedToken,
            string storedHash)
        {
            try
            {
                var submittedHash =
                    PasswordResetTokenHelper.HashToken(submittedToken);

                var submittedBytes =
                    Convert.FromHexString(submittedHash);

                var storedBytes =
                    Convert.FromHexString(storedHash);

                return CryptographicOperations.FixedTimeEquals(
                    submittedBytes,
                    storedBytes);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }

    public class ResendVerificationRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}
