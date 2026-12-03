
using CodeMentorAI.Controllers;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections;
using System.Security.Claims;
using Xunit;

namespace CodeMentorAI.Tests.Controllers
{
    public class PracticeHistoryControllerTests
    {
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        private static PracticeHistoryController CreateController(
            AppDbContext context,
            string? studentId = "1")
        {
            var controller = new PracticeHistoryController(context);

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

        [Fact]
        public async Task GetPracticeHistory_ReturnsUnauthorized_WhenStudentIdInvalid()
        {
            using var context = CreateContext();

            var controller = CreateController(context, "invalid");

            var result = await controller.GetPracticeHistory();

            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task GetPracticeHistory_ReturnsOnlyStudentHistory_OrderedByLatestReview()
        {
            using var context = CreateContext();

            context.Submissions.AddRange(
                new Submission
                {
                    SubmissionId = 1,
                    StudentId = 1,
                    Code = "Code 1",
                    Language = "C#",
                    Topic = "Basics",
                    SubmittedAt = DateTime.UtcNow.AddDays(-3)
                },
                new Submission
                {
                    SubmissionId = 2,
                    StudentId = 1,
                    Code = "Code 2",
                    Language = "Python",
                    Topic = "Loops",
                    SubmittedAt = DateTime.UtcNow.AddDays(-2)
                },
                new Submission
                {
                    SubmissionId = 3,
                    StudentId = 2,
                    Code = "Code 3",
                    Language = "Java",
                    Topic = "OOP",
                    SubmittedAt = DateTime.UtcNow
                });

            context.Reviews.AddRange(
                new Review
                {
                    ReviewId = 1,
                    SubmissionId = 1,
                    Score = 80,
                    ReviewedAt = DateTime.UtcNow.AddDays(-2)
                },
                new Review
                {
                    ReviewId = 2,
                    SubmissionId = 2,
                    Score = 95,
                    ReviewedAt = DateTime.UtcNow.AddDays(-1)
                },
                new Review
                {
                    ReviewId = 3,
                    SubmissionId = 3,
                    Score = 100,
                    ReviewedAt = DateTime.UtcNow
                });

            await context.SaveChangesAsync();

            var controller = CreateController(context, "1");

            var result = await controller.GetPracticeHistory();

            var okResult = Assert.IsType<OkObjectResult>(result);

            var history = Assert.IsAssignableFrom<IEnumerable>(
                okResult.Value).Cast<object>().ToList();

            // Only two records belong to student 1.
            Assert.Equal(2, history.Count);

            // Most recently reviewed submission comes first.
            Assert.Equal(
                2,
                history[0].GetType()
                    .GetProperty("submissionId")!
                    .GetValue(history[0]));

            Assert.Equal(
                1,
                history[1].GetType()
                    .GetProperty("submissionId")!
                    .GetValue(history[1]));

            Assert.Equal(
                95,
                history[0].GetType()
                    .GetProperty("score")!
                    .GetValue(history[0]));

            Assert.Equal(
                "Python",
                history[0].GetType()
                    .GetProperty("language")!
                    .GetValue(history[0]));
        }

        [Fact]
        public async Task GetPracticeHistory_ReturnsEmptyList_WhenNoReviewsExist()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var result = await controller.GetPracticeHistory();

            var okResult = Assert.IsType<OkObjectResult>(result);

            var history = Assert.IsAssignableFrom<IEnumerable>(
                okResult.Value);

            Assert.Empty(history.Cast<object>());
        }
    }
}
