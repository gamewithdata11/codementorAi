
using Microsoft.AspNetCore.RateLimiting;
using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace CodeMentorAI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;

        public AuthController(
            AppDbContext context,
            IConfiguration configuration,
            IEmailService emailService)
        {
            _context = context;
            _configuration = configuration;
            _emailService = emailService;
        }

        [AllowAnonymous]
        [EnableRateLimiting("RegisterPolicy")]
        [HttpPost("register")]
        public async Task<IActionResult> Register(
            RegisterRequest request)
        {
            var existingStudent = await _context.Students
                .FirstOrDefaultAsync(s => s.Email == request.Email);

            if (existingStudent != null)
            {
                return BadRequest(new
                {
                    message = "Email already registered."
                });
            }

            var student = new Student
            {
                FullName = request.FullName,
                Email = request.Email,
                CreatedAt = DateTime.UtcNow,
                IsEmailVerified = false
            };

            var passwordHasher = new PasswordHasher<Student>();

            student.PasswordHash = passwordHasher.HashPassword(
                student,
                request.Password
            );

            // Generate verification token
            var verificationToken =
                PasswordResetTokenHelper.GenerateToken();

            student.EmailVerificationTokenHash =
                PasswordResetTokenHelper.HashToken(verificationToken);

            student.EmailVerificationTokenExpiresAt =
                DateTime.UtcNow.AddMinutes(30);

            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            // Build verification link
            var baseUrl = _configuration["AppSettings:BaseUrl"]
                ?? throw new InvalidOperationException(
                    "AppSettings:BaseUrl is missing.");

            var verificationLink =
                $"{baseUrl.TrimEnd('/')}/verify-email.html" +
                $"?token={Uri.EscapeDataString(verificationToken)}" +
                $"&email={Uri.EscapeDataString(student.Email)}";

            var emailBody = $"""
                <h2>Welcome to CodeMentorAI!</h2>
                <p>Hello {System.Net.WebUtility.HtmlEncode(student.FullName)},</p>
                <p>Please verify your email address by clicking below:</p>
                <p>
                    <a href="{verificationLink}">
                        Verify My Email
                    </a>
                </p>
                <p>This link expires in 30 minutes.</p>
                """;

            await _emailService.SendEmailAsync(
                student.Email,
                "Verify Your CodeMentorAI Email",
                emailBody
            );

            return Ok(new
            {
                message = "Registration successful! Please check your email to verify your account.",
                studentId = student.StudentId,
                fullName = student.FullName,
                email = student.Email
            });
        }

        [AllowAnonymous]
        [EnableRateLimiting("LoginPolicy")]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.Email == request.Email);

            if (student == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password."
                });
            }

            var passwordHasher = new PasswordHasher<Student>();

            var result = passwordHasher.VerifyHashedPassword(
                student,
                student.PasswordHash,
                request.Password
            );

            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password."
                });
            }

            // Prevent login before email verification
            if (!student.IsEmailVerified)
            {
                return StatusCode(403, new
                {
                    message = "Please verify your email before logging in."
                });
            }

            var key = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("JWT Key is missing.");

            var issuer = _configuration["Jwt:Issuer"];
            var audience = _configuration["Jwt:Audience"];

            var expiryMinutes = _configuration.GetValue<int>(
                "Jwt:ExpiryMinutes", 60);

            var claims = new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    student.StudentId.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    student.FullName),

                new Claim(
                    ClaimTypes.Email,
                    student.Email),
    
                new Claim(
                "TokenVersion",
                student.TokenVersion.ToString())
            };

                var securityKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(key));

                var credentials = new SigningCredentials(
                    securityKey,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
                signingCredentials: credentials
            );

            var tokenString = new JwtSecurityTokenHandler()
                .WriteToken(token);

            return Ok(new
            {
                message = "Login successful!",
                token = tokenString,
                student = new
                {
                    student.StudentId,
                    student.FullName,
                    student.Email
                }
            });
        }
    }
}
