
using CodeMentorAI.Controllers;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace CodeMentorAI.Tests.Controllers
{
    public class EmailVerificationControllerTests
    {
        private readonly Mock<IEmailService> _mockEmailService;

        public EmailVerificationControllerTests()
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

        private EmailVerificationController CreateController(
            AppDbContext context,
            string? baseUrl = "https://localhost:7185")
        {
            var settings = new Dictionary<string, string?>();

            if (baseUrl != null)
                settings["AppSettings:BaseUrl"] = baseUrl;

            IConfiguration configuration =
                new ConfigurationBuilder()
                    .AddInMemoryCollection(settings)
                    .Build();

            return new EmailVerificationController(
                context,
                _mockEmailService.Object,
                configuration);
        }

        private static Student CreateStudent(
            bool verified = false)
        {
            return new Student
            {
                StudentId = 1,
                FullName = "Test Student",
                Email = "student@test.com",
                PasswordHash = "TestPasswordHash",
                IsEmailVerified = verified
            };
        }

        // ==========================================
        // VERIFY EMAIL TESTS
        // ==========================================

        [Fact]
        public async Task Verify_ReturnsBadRequest_WhenEmailIsEmpty()
        {
            using var context = CreateContext();
            var controller = CreateController(context);

            var result = await controller.Verify("", "token");

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Verify_ReturnsBadRequest_WhenTokenIsEmpty()
        {
            using var context = CreateContext();
            var controller = CreateController(context);

            var result = await controller.Verify(
                "student@test.com", "");

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Verify_ReturnsBadRequest_WhenStudentDoesNotExist()
        {
            using var context = CreateContext();
            var controller = CreateController(context);

            var result = await controller.Verify(
                "unknown@test.com", "some-token");

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Verify_ReturnsOk_WhenEmailIsAlreadyVerified()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent(verified: true));
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var result = await controller.Verify(
                "student@test.com", "some-token");

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task Verify_ReturnsBadRequest_WhenTokenIsExpired()
        {
            using var context = CreateContext();

            var student = CreateStudent();
            student.EmailVerificationTokenHash =
                PasswordResetTokenHelper.HashToken("valid-token");

            student.EmailVerificationTokenExpiresAt =
                DateTime.UtcNow.AddMinutes(-5);

            context.Students.Add(student);
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var result = await controller.Verify(
                "student@test.com", "valid-token");

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Verify_ReturnsBadRequest_WhenTokenIsIncorrect()
        {
            using var context = CreateContext();

            var student = CreateStudent();
            student.EmailVerificationTokenHash =
                PasswordResetTokenHelper.HashToken("correct-token");

            student.EmailVerificationTokenExpiresAt =
                DateTime.UtcNow.AddMinutes(30);

            context.Students.Add(student);
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var result = await controller.Verify(
                "student@test.com", "wrong-token");

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Verify_VerifiesEmailAndClearsToken_WhenTokenIsValid()
        {
            using var context = CreateContext();

            const string token = "valid-verification-token";

            var student = CreateStudent();
            student.EmailVerificationTokenHash =
                PasswordResetTokenHelper.HashToken(token);

            student.EmailVerificationTokenExpiresAt =
                DateTime.UtcNow.AddMinutes(30);

            context.Students.Add(student);
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var result = await controller.Verify(
                "student@test.com", token);

            Assert.IsType<OkObjectResult>(result);

            var updatedStudent = await context.Students
                .FirstAsync();

            Assert.True(updatedStudent.IsEmailVerified);
            Assert.Null(updatedStudent.EmailVerificationTokenHash);
            Assert.Null(updatedStudent.EmailVerificationTokenExpiresAt);
        }

        // ==========================================
        // RESEND VERIFICATION EMAIL TESTS
        // ==========================================

        [Fact]
        public async Task Resend_ReturnsOk_WhenStudentDoesNotExist()
        {
            using var context = CreateContext();
            var controller = CreateController(context);

            var request = new ResendVerificationRequest
            {
                Email = "unknown@test.com"
            };

            var result = await controller.Resend(request);

            Assert.IsType<OkObjectResult>(result);

            _mockEmailService.Verify(
                e => e.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task Resend_ReturnsOkWithoutSendingEmail_WhenAlreadyVerified()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent(verified: true));
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ResendVerificationRequest
            {
                Email = "student@test.com"
            };

            var result = await controller.Resend(request);

            Assert.IsType<OkObjectResult>(result);

            _mockEmailService.Verify(
                e => e.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task Resend_SendsEmailAndUpdatesToken_WhenStudentIsUnverified()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ResendVerificationRequest
            {
                Email = "student@test.com"
            };

            _mockEmailService
                .Setup(e => e.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            var result = await controller.Resend(request);

            Assert.IsType<OkObjectResult>(result);

            var updatedStudent = await context.Students.FirstAsync();

            Assert.False(updatedStudent.IsEmailVerified);
            Assert.False(string.IsNullOrWhiteSpace(
                updatedStudent.EmailVerificationTokenHash));

            Assert.True(
                updatedStudent.EmailVerificationTokenExpiresAt
                > DateTime.UtcNow);

            _mockEmailService.Verify(
                e => e.SendEmailAsync(
                    "student@test.com",
                    "Verify Your CodeMentorAI Email",
                    It.Is<string>(body =>
                        body.Contains("verify-email.html") &&
                        body.Contains("Test Student"))),
                Times.Once);
        }

        [Fact]
        public async Task Resend_Returns503_WhenEmailServiceFails()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ResendVerificationRequest
            {
                Email = "student@test.com"
            };

            _mockEmailService
                .Setup(e => e.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()))
                .ThrowsAsync(new Exception("SMTP failure"));

            var result = await controller.Resend(request);

            var statusResult = Assert.IsType<ObjectResult>(result);

            Assert.Equal(503, statusResult.StatusCode);
        }

        [Fact]
        public async Task Resend_ThrowsException_WhenBaseUrlIsMissing()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(
                context, baseUrl: null);

            var request = new ResendVerificationRequest
            {
                Email = "student@test.com"
            };

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => controller.Resend(request));
        }
    }
}
