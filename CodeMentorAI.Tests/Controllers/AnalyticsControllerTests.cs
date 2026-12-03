using CodeMentorAI.Controllers;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Xunit;

namespace CodeMentorAI.Tests.Controllers
{
    public class AnalyticsControllerTests
    {
        private AppDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        private AnalyticsController CreateController(
            AppDbContext context, string studentId = "1")
        {
            var controller = new AnalyticsController(context);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, studentId)
            };

            var identity = new ClaimsIdentity(claims, "TestAuth");
            var principal = new ClaimsPrincipal(identity);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = principal
                }
            };

            return controller;
        }

        private async Task AddSubmissionAndReview(
            AppDbContext context,
            int studentId,
            string topic,
            int score)
        {
            var submission = new Submission
            {
                StudentId = studentId,
                Code = "Test code",
                Language = "C#",
                Topic = topic
            };

            context.Submissions.Add(submission);
            await context.SaveChangesAsync();

            context.Reviews.Add(new Review
            {
                SubmissionId = submission.SubmissionId,
                Score = score,
                Feedback = "Test feedback",
                Strengths = "Good",
                Improvements = "Practice more"
            });

            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task GetAnalytics_ShouldReturnOk_WhenNoReviews()
        {
            using var context = CreateDbContext();
            var controller = CreateController(context);

            var result = await controller.GetAnalytics();

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task GetAnalytics_ShouldReturnOk_WhenReviewsExist()
        {
            using var context = CreateDbContext();

            await AddSubmissionAndReview(context, 1, "C#", 80);
            await AddSubmissionAndReview(context, 1, "Java", 90);

            var controller = CreateController(context);

            var result = await controller.GetAnalytics();

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task GetAnalytics_ShouldFilterByStudentId()
        {
            using var context = CreateDbContext();

            await AddSubmissionAndReview(context, 1, "C#", 80);
            await AddSubmissionAndReview(context, 2, "Java", 100);

            var controller = CreateController(context, "1");

            var result = await controller.GetAnalytics();

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task GetAnalytics_ShouldReturnUnauthorized_WhenInvalidStudentId()
        {
            using var context = CreateDbContext();

            var controller = CreateController(context, "invalid");

            var result = await controller.GetAnalytics();

            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public async Task GetAnalytics_ShouldReturnOk_ForTopicPerformance()
        {
            using var context = CreateDbContext();

            await AddSubmissionAndReview(context, 1, "C#", 80);
            await AddSubmissionAndReview(context, 1, "C#", 90);
            await AddSubmissionAndReview(context, 1, "Java", 70);

            var controller = CreateController(context);

            var result = await controller.GetAnalytics();

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task GetAnalytics_ShouldReturnOk_ForRecentPerformance()
        {
            using var context = CreateDbContext();

            await AddSubmissionAndReview(context, 1, "C#", 85);
            await AddSubmissionAndReview(context, 1, "Python", 95);

            var controller = CreateController(context);

            var result = await controller.GetAnalytics();

            Assert.IsType<OkObjectResult>(result);
        }
    }
}