
using CodeMentorAI.Controllers;
using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CodeMentorAI.Tests.Controllers
{
    public class PasswordResetControllerTests
    {
        private readonly Mock<IEmailService> _mockEmailService;

        public PasswordResetControllerTests()
        {
            _mockEmailService = new Mock<IEmailService>();
        }

        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        private PasswordResetController CreateController(
            AppDbContext context,
            string? baseUrl = "https://localhost:7185")
        {
            var settings = new Dictionary<string, string?>();

            if (baseUrl != null)
            {
                settings["AppSettings:BaseUrl"] = baseUrl;
            }

            IConfiguration configuration =
                new ConfigurationBuilder()
                    .AddInMemoryCollection(settings)
                    .Build();

            return new PasswordResetController(
                context,
                _mockEmailService.Object,
                configuration,
                NullLogger<PasswordResetController>.Instance);
        }

        private static Student CreateStudent()
        {
            return new Student
            {
                StudentId = 1,
                FullName = "Test Student",
                Email = "student@test.com",
                PasswordHash = new PasswordHasher<Student>()
                    .HashPassword(null!, "OldPassword123")
            };
        }

        private static PasswordResetToken CreateToken(
            string token,
            bool isUsed = false,
            DateTime? expiry = null)
        {
            return new PasswordResetToken
            {
                StudentId = 1,
                TokenHash = PasswordResetTokenHelper.HashToken(token),
                ExpiresAt = expiry ?? DateTime.UtcNow.AddMinutes(15),
                IsUsed = isUsed,
                CreatedAt = DateTime.UtcNow
            };
        }

        // ==========================================
        // FORGOT PASSWORD TESTS
        // ==========================================

        [Fact]
        public async Task ForgotPassword_ReturnsOk_WhenStudentDoesNotExist()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var request = new ForgotPasswordRequest
            {
                Email = "unknown@test.com"
            };

            var result = await controller.ForgotPassword(request);

            Assert.IsType<OkObjectResult>(result);

            Assert.Empty(await context.PasswordResetTokens.ToListAsync());

            _mockEmailService.Verify(
                e => e.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task ForgotPassword_CreatesTokenAndSendsEmail()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ForgotPasswordRequest
            {
                Email = "student@test.com"
            };

            _mockEmailService
                .Setup(e => e.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            var result = await controller.ForgotPassword(request);

            Assert.IsType<OkObjectResult>(result);

            var token = await context.PasswordResetTokens.FirstAsync();

            Assert.Equal(1, token.StudentId);
            Assert.False(token.IsUsed);
            Assert.False(string.IsNullOrWhiteSpace(token.TokenHash));
            Assert.True(token.ExpiresAt > DateTime.UtcNow);

            _mockEmailService.Verify(
                e => e.SendEmailAsync(
                    "student@test.com",
                    "CodeMentorAI - Password Reset",
                    It.Is<string>(body =>
                        body.Contains("reset-password.html") &&
                        body.Contains("15 minutes"))),
                Times.Once);
        }

        [Fact]
        public async Task ForgotPassword_TrimsEmailBeforeSearching()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ForgotPasswordRequest
            {
                Email = "  student@test.com  "
            };

            _mockEmailService
                .Setup(e => e.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            var result = await controller.ForgotPassword(request);

            Assert.IsType<OkObjectResult>(result);

            Assert.Single(await context.PasswordResetTokens.ToListAsync());
        }

        [Fact]
        public async Task ForgotPassword_InvalidatesPreviousUnusedTokens()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());

            context.PasswordResetTokens.AddRange(
                CreateToken("old-token-1"),
                CreateToken("old-token-2"),
                CreateToken("already-used", isUsed: true));

            await context.SaveChangesAsync();

            var controller = CreateController(context);

            _mockEmailService
                .Setup(e => e.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            var result = await controller.ForgotPassword(
                new ForgotPasswordRequest
                {
                    Email = "student@test.com"
                });

            Assert.IsType<OkObjectResult>(result);

            var tokens = await context.PasswordResetTokens
                .OrderBy(t => t.Id)
                .ToListAsync();

            Assert.True(tokens[0].IsUsed);
            Assert.True(tokens[1].IsUsed);
            Assert.True(tokens[2].IsUsed);

            Assert.False(tokens[3].IsUsed);
        }

        [Fact]
        public async Task ForgotPassword_ReturnsOk_WhenEmailServiceFails()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            _mockEmailService
                .Setup(e => e.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()))
                .ThrowsAsync(new Exception("SMTP failure"));

            var result = await controller.ForgotPassword(
                new ForgotPasswordRequest
                {
                    Email = "student@test.com"
                });

            Assert.IsType<OkObjectResult>(result);

            // Token was saved before sending the email.
            Assert.Single(await context.PasswordResetTokens.ToListAsync());
        }

        [Fact]
        public async Task ForgotPassword_ReturnsOk_WhenBaseUrlIsMissing()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(
                context, baseUrl: null);

            var result = await controller.ForgotPassword(
                new ForgotPasswordRequest
                {
                    Email = "student@test.com"
                });

            Assert.IsType<OkObjectResult>(result);

            Assert.Single(await context.PasswordResetTokens.ToListAsync());

            _mockEmailService.Verify(
                e => e.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        // ==========================================
        // RESET PASSWORD TESTS
        // ==========================================

        [Fact]
        public async Task ResetPassword_ReturnsBadRequest_WhenStudentDoesNotExist()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var request = new ResetPasswordRequest
            {
                Email = "unknown@test.com",
                Token = "valid-token",
                NewPassword = "NewPassword123",
                ConfirmPassword = "NewPassword123"
            };

            var result = await controller.ResetPassword(request);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task ResetPassword_ReturnsBadRequest_WhenTokenIsIncorrect()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            context.PasswordResetTokens.Add(
                CreateToken("correct-token"));

            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ResetPasswordRequest
            {
                Email = "student@test.com",
                Token = "wrong-token",
                NewPassword = "NewPassword123",
                ConfirmPassword = "NewPassword123"
            };

            var result = await controller.ResetPassword(request);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task ResetPassword_ReturnsBadRequest_WhenTokenIsExpired()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());

            context.PasswordResetTokens.Add(
                CreateToken(
                    "expired-token",
                    expiry: DateTime.UtcNow.AddMinutes(-10)));

            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ResetPasswordRequest
            {
                Email = "student@test.com",
                Token = "expired-token",
                NewPassword = "NewPassword123",
                ConfirmPassword = "NewPassword123"
            };

            var result = await controller.ResetPassword(request);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task ResetPassword_ReturnsBadRequest_WhenTokenAlreadyUsed()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());

            context.PasswordResetTokens.Add(
                CreateToken("used-token", isUsed: true));

            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ResetPasswordRequest
            {
                Email = "student@test.com",
                Token = "used-token",
                NewPassword = "NewPassword123",
                ConfirmPassword = "NewPassword123"
            };

            var result = await controller.ResetPassword(request);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task ResetPassword_UpdatesPasswordAndMarksTokenUsed()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());

            context.PasswordResetTokens.Add(
                CreateToken("valid-reset-token"));

            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ResetPasswordRequest
            {
                Email = "student@test.com",
                Token = "valid-reset-token",
                NewPassword = "NewPassword123",
                ConfirmPassword = "NewPassword123"
            };

            var result = await controller.ResetPassword(request);

            Assert.IsType<OkObjectResult>(result);

            var updatedStudent = await context.Students.FirstAsync();
            var updatedToken = await context.PasswordResetTokens.FirstAsync();

            var hasher = new PasswordHasher<Student>();

            var verification = hasher.VerifyHashedPassword(
                updatedStudent,
                updatedStudent.PasswordHash,
                "NewPassword123");

            Assert.NotEqual(
                PasswordVerificationResult.Failed,
                verification);

            Assert.True(updatedToken.IsUsed);
        }
    }
}
