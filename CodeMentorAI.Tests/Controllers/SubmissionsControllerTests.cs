
using CodeMentorAI.Controllers;
using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Xunit;

namespace CodeMentorAI.Tests.Controllers
{
    public class SubmissionsControllerTests
    {
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        private static SubmissionsController CreateController(
            AppDbContext context,
            string? studentId = "1")
        {
            var controller = new SubmissionsController(context);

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

        private static Student CreateStudent(int id = 1)
        {
            return new Student
            {
                StudentId = id,
                FullName = $"Student {id}",
                Email = $"student{id}@test.com",
                PasswordHash = "TestPasswordHash"
            };
        }

        // ==========================================
        // JWT TEST
        // ==========================================

        [Fact]
        public void Test_ReturnsOk_WhenAuthenticationSucceeds()
        {
            using var context = CreateContext();

            var controller = CreateController(context);

            var result = controller.Test();

            Assert.IsType<OkObjectResult>(result);
        }

        // ==========================================
        // SUBMIT CODE TESTS
        // ==========================================

        [Fact]
        public async Task SubmitCode_ReturnsUnauthorized_WhenStudentIdInvalid()
        {
            using var context = CreateContext();

            var controller = CreateController(context, "invalid");

            var request = new SubmissionRequest
            {
                Code = "Console.WriteLine(\"Hello\");",
                Language = "C#",
                Topic = "Basics"
            };

            var result = await controller.SubmitCode(request);

            Assert.IsType<UnauthorizedObjectResult>(result);

            Assert.Empty(await context.Submissions.ToListAsync());
        }

        [Fact]
        public async Task SubmitCode_ReturnsUnauthorized_WhenStudentDoesNotExist()
        {
            using var context = CreateContext();

            var controller = CreateController(context, "1");

            var request = new SubmissionRequest
            {
                Code = "Console.WriteLine(\"Hello\");",
                Language = "C#",
                Topic = "Basics"
            };

            var result = await controller.SubmitCode(request);

            Assert.IsType<UnauthorizedObjectResult>(result);

            Assert.Empty(await context.Submissions.ToListAsync());
        }

        [Fact]
        public async Task SubmitCode_SavesSubmissionSuccessfully()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new SubmissionRequest
            {
                Code = "Console.WriteLine(\"Hello\");",
                Language = "C#",
                Topic = "Basics"
            };

            var result = await controller.SubmitCode(request);

            Assert.IsType<OkObjectResult>(result);

            var submission = await context.Submissions.FirstAsync();

            Assert.Equal(1, submission.StudentId);
            Assert.Equal(request.Code, submission.Code);
            Assert.Equal(request.Language, submission.Language);
            Assert.Equal(request.Topic, submission.Topic);
        }

        // ==========================================
        // GET MY SUBMISSIONS TESTS
        // ==========================================

        [Fact]
        public async Task GetMySubmissions_ReturnsUnauthorized_WhenStudentIdInvalid()
        {
            using var context = CreateContext();

            var controller = CreateController(context, "invalid");

            var result = await controller.GetMySubmissions();

            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public async Task GetMySubmissions_ReturnsOnlyAuthenticatedStudentSubmissions()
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
                    SubmittedAt = DateTime.UtcNow.AddMinutes(-2)
                },
                new Submission
                {
                    SubmissionId = 2,
                    StudentId = 2,
                    Code = "Code 2",
                    Language = "Python",
                    Topic = "Loops",
                    SubmittedAt = DateTime.UtcNow
                },
                new Submission
                {
                    SubmissionId = 3,
                    StudentId = 1,
                    Code = "Code 3",
                    Language = "Java",
                    Topic = "OOP",
                    SubmittedAt = DateTime.UtcNow.AddMinutes(-1)
                });

            await context.SaveChangesAsync();

            var controller = CreateController(context, "1");

            var result = await controller.GetMySubmissions();

            var okResult = Assert.IsType<OkObjectResult>(result);

            var submissions = Assert.IsAssignableFrom<
                IEnumerable<object>>(okResult.Value);

            var list = submissions.ToList();

            Assert.Equal(2, list.Count);

            // Most recent submission should appear first.
            Assert.Equal(
                3,
                list[0].GetType()
                    .GetProperty("SubmissionId")!
                    .GetValue(list[0]));

            Assert.Equal(
                1,
                list[1].GetType()
                    .GetProperty("SubmissionId")!
                    .GetValue(list[1]));
        }
    }
}
