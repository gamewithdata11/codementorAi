
using CodeMentorAI.Controllers;
using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Security.Claims;
using Xunit;

namespace CodeMentorAI.Tests.Controllers
{
    public class CodeReviewControllerTests
    {
        private readonly Mock<ICodeReviewService> _mockReviewService;

        public CodeReviewControllerTests()
        {
            _mockReviewService = new Mock<ICodeReviewService>();
        }

        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        private CodeReviewController CreateController(
            AppDbContext context,
            string? studentId = "1")
        {
            var controller = new CodeReviewController(
                context,
                _mockReviewService.Object);

            var claims = new List<Claim>();

            if (studentId != null)
            {
                claims.Add(new Claim(
                    ClaimTypes.NameIdentifier, studentId));
            }

            var identity = new ClaimsIdentity(
                claims, "TestAuthentication");

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            };

            return controller;
        }

        private static Submission CreateSubmission(
            int submissionId = 1,
            int studentId = 1,
            string topic = "C#")
        {
            return new Submission
            {
                SubmissionId = submissionId,
                StudentId = studentId,
                Code = "Console.WriteLine(\"Hello\");",
                Language = "C#",
                Topic = topic,
                SubmittedAt = DateTime.UtcNow
            };
        }

        private static CodeReviewResult CreateAIResult(int score = 90)
        {
            return new CodeReviewResult
            {
                Score = score,
                Feedback = "Good code quality",
                Strengths = "Readable code",
                Improvements = "Improve error handling",
                CorrectedCode = "Console.WriteLine(\"Hello World\");",
                CorrectionExplanation = "Improved output"
            };
        }

        // ==========================================
        // AUTHENTICATION AND SUBMISSION TESTS
        // ==========================================

        [Fact]
        public async Task ReviewSubmission_ReturnsUnauthorized_WhenStudentIdInvalid()
        {
            using var context = CreateContext();

            var controller = CreateController(context, "invalid");

            var result = await controller.ReviewSubmission(1);

            Assert.IsType<UnauthorizedObjectResult>(result);

            _mockReviewService.Verify(
                s => s.ReviewCodeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string?>()),
                Times.Never);
        }

        [Fact]
        public async Task ReviewSubmission_ReturnsNotFound_WhenSubmissionDoesNotExist()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var result = await controller.ReviewSubmission(1);

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task ReviewSubmission_ReturnsNotFound_WhenSubmissionBelongsToAnotherStudent()
        {
            using var context = CreateContext();

            context.Submissions.Add(CreateSubmission(
                submissionId: 1,
                studentId: 2));

            await context.SaveChangesAsync();

            var controller = CreateController(context, "1");

            var result = await controller.ReviewSubmission(1);

            Assert.IsType<NotFoundObjectResult>(result);

            _mockReviewService.Verify(
                s => s.ReviewCodeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string?>()),
                Times.Never);
        }

        // ==========================================
        // SUCCESSFUL CODE REVIEW TESTS
        // ==========================================

        [Fact]
        public async Task ReviewSubmission_ReturnsOk_WhenReviewSucceeds()
        {
            using var context = CreateContext();

            context.Submissions.Add(CreateSubmission());

            await context.SaveChangesAsync();

            var aiResult = CreateAIResult();

            _mockReviewService
                .Setup(s => s.ReviewCodeAsync(
                    "Console.WriteLine(\"Hello\");",
                    "C#",
                    "C#"))
                .ReturnsAsync(aiResult);

            var controller = CreateController(context);

            var result = await controller.ReviewSubmission(1);

            var okResult = Assert.IsType<OkObjectResult>(result);

            Assert.NotNull(okResult.Value);

            var savedReview = await context.Reviews
                .FirstOrDefaultAsync();

            Assert.NotNull(savedReview);
            Assert.Equal(90, savedReview.Score);
            Assert.Equal("Good code quality", savedReview.Feedback);
            Assert.Equal("Readable code", savedReview.Strengths);
            Assert.Equal("Improve error handling", savedReview.Improvements);

            _mockReviewService.Verify(
                s => s.ReviewCodeAsync(
                    "Console.WriteLine(\"Hello\");",
                    "C#",
                    "C#"),
                Times.Once);
        }

        [Fact]
        public async Task ReviewSubmission_CreatesNewStudentSkill_WhenTopicIsNew()
        {
            using var context = CreateContext();

            context.Submissions.Add(CreateSubmission(
                topic: "Python"));

            await context.SaveChangesAsync();

            _mockReviewService
                .Setup(s => s.ReviewCodeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string?>()))
                .ReturnsAsync(CreateAIResult(90));

            var controller = CreateController(context);

            var result = await controller.ReviewSubmission(1);

            Assert.IsType<OkObjectResult>(result);

            var skill = await context.StudentSkills
                .FirstOrDefaultAsync();

            Assert.NotNull(skill);
            Assert.Equal(1, skill.TotalAttempts);
            Assert.Equal(90.0, skill.AverageScore);
            Assert.Equal("Python", skill.Topic);
            Assert.NotNull(skill.LastPracticedAt);
        }

        [Fact]
        public async Task ReviewSubmission_UpdatesExistingSkillAndAverageScore()
        {
            using var context = CreateContext();

            context.Submissions.Add(CreateSubmission(
                topic: "C#"));

            context.StudentSkills.Add(new StudentSkill
            {
                StudentId = 1,
                Topic = "C#",
                TotalAttempts = 2,
                AverageScore = 80
            });

            await context.SaveChangesAsync();

            _mockReviewService
                .Setup(s => s.ReviewCodeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string?>()))
                .ReturnsAsync(CreateAIResult(100));

            var controller = CreateController(context);

            var result = await controller.ReviewSubmission(1);

            Assert.IsType<OkObjectResult>(result);

            var skill = await context.StudentSkills
                .FirstAsync();

            Assert.Equal(3, skill.TotalAttempts);

            Assert.Equal(
                86.66666666666667,
                skill.AverageScore,
                5);

            Assert.NotNull(skill.LastPracticedAt);
        }

        // ==========================================
        // TOPIC NORMALIZATION TESTS
        // ==========================================

        [Fact]
        public async Task ReviewSubmission_UsesGeneral_WhenTopicIsEmpty()
        {
            using var context = CreateContext();

            context.Submissions.Add(CreateSubmission(
                topic: ""));

            await context.SaveChangesAsync();

            _mockReviewService
                .Setup(s => s.ReviewCodeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    ""))
                .ReturnsAsync(CreateAIResult(75));

            var controller = CreateController(context);

            var result = await controller.ReviewSubmission(1);

            Assert.IsType<OkObjectResult>(result);

            var skill = await context.StudentSkills
                .FirstOrDefaultAsync();

            Assert.NotNull(skill);
            Assert.Equal("General", skill.Topic);
            Assert.Equal(75.0, skill.AverageScore);
            Assert.Equal(1, skill.TotalAttempts);
        }

        [Fact]
        public async Task ReviewSubmission_TrimsTopic_WhenTopicContainsExtraSpaces()
        {
            using var context = CreateContext();

            context.Submissions.Add(CreateSubmission(
                topic: "  Python  "));

            await context.SaveChangesAsync();

            _mockReviewService
                .Setup(s => s.ReviewCodeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    "  Python  "))
                .ReturnsAsync(CreateAIResult(85));

            var controller = CreateController(context);

            var result = await controller.ReviewSubmission(1);

            Assert.IsType<OkObjectResult>(result);

            var skill = await context.StudentSkills
                .FirstOrDefaultAsync();

            Assert.NotNull(skill);
            Assert.Equal("Python", skill.Topic);
            Assert.Equal(85.0, skill.AverageScore);
        }
    }
}
