
using CodeMentorAI.Controllers;
using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Xunit;

namespace CodeMentorAI.Tests.Controllers
{
    public class DashboardControllerTests
    {
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        private static DashboardController CreateController(
            AppDbContext context,
            string? studentId = "1")
        {
            var controller = new DashboardController(context);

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
                FullName = "Test Student",
                Email = $"student{id}@test.com",
                PasswordHash = new PasswordHasher<Student>()
                    .HashPassword(null!, "OldPassword123"),
                CreatedAt = DateTime.UtcNow
            };
        }

        // ==========================================
        // GET DASHBOARD TESTS
        // ==========================================

        [Fact]
        public async Task GetDashboard_ReturnsUnauthorized_WhenStudentIdInvalid()
        {
            using var context = CreateContext();
            var controller = CreateController(context, "invalid");

            var result = await controller.GetDashboard();

            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public async Task GetDashboard_ReturnsNotFound_WhenStudentDoesNotExist()
        {
            using var context = CreateContext();
            var controller = CreateController(context, "1");

            var result = await controller.GetDashboard();

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task GetDashboard_ReturnsStudentInformation()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var result = await controller.GetDashboard();

            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);

            var studentProperty = okResult.Value.GetType()
                .GetProperty("student");

            Assert.NotNull(studentProperty);

            var student = studentProperty!.GetValue(okResult.Value);

            Assert.NotNull(student);

            Assert.Equal(
                "Test Student",
                student!.GetType()
                    .GetProperty("fullName")!
                    .GetValue(student));
        }

        [Fact]
        public async Task GetDashboard_ReturnsCorrectStatistics()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());

            context.Submissions.AddRange(
                new Submission
                {
                    SubmissionId = 1,
                    StudentId = 1,
                    Code = "print(1)",
                    Language = "Python",
                    Topic = "Basics"
                },
                new Submission
                {
                    SubmissionId = 2,
                    StudentId = 1,
                    Code = "print(2)",
                    Language = "Python",
                    Topic = "Loops"
                });

            context.Reviews.AddRange(
                new Review
                {
                    ReviewId = 1,
                    SubmissionId = 1,
                    Score = 80
                },
                new Review
                {
                    ReviewId = 2,
                    SubmissionId = 2,
                    Score = 90
                });

            context.StudentSkills.Add(
                new StudentSkill
                {
                    SkillId = 1,
                    StudentId = 1,
                    Topic = "Python",
                    TotalAttempts = 2,
                    AverageScore = 85
                });

            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var result = await controller.GetDashboard();

            var okResult = Assert.IsType<OkObjectResult>(result);

            var statisticsProperty = okResult.Value!.GetType()
                .GetProperty("statistics");

            var statistics = statisticsProperty!.GetValue(okResult.Value)!;

            Assert.Equal(2,
                statistics.GetType()
                    .GetProperty("totalSubmissions")!
                    .GetValue(statistics));

            Assert.Equal(2,
                statistics.GetType()
                    .GetProperty("totalReviews")!
                    .GetValue(statistics));

            Assert.Equal(85.0,
                statistics.GetType()
                    .GetProperty("averageScore")!
                    .GetValue(statistics));

            Assert.Equal(1,
                statistics.GetType()
                    .GetProperty("skillsLearned")!
                    .GetValue(statistics));
        }

        [Fact]
        public async Task GetDashboard_ReturnsZeroAverage_WhenNoReviewsExist()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var result = await controller.GetDashboard();

            var okResult = Assert.IsType<OkObjectResult>(result);

            var statistics = okResult.Value!.GetType()
                .GetProperty("statistics")!
                .GetValue(okResult.Value)!;

            Assert.Equal(0.0,
                statistics.GetType()
                    .GetProperty("averageScore")!
                    .GetValue(statistics));
        }

        [Fact]
        public async Task GetDashboard_ReturnsMaximumFiveRecentSubmissions()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());

            for (int i = 1; i <= 7; i++)
            {
                context.Submissions.Add(new Submission
                {
                    SubmissionId = i,
                    StudentId = 1,
                    Code = $"code {i}",
                    Language = "C#",
                    Topic = $"Topic {i}",
                    SubmittedAt = DateTime.UtcNow.AddMinutes(i)
                });
            }

            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var result = await controller.GetDashboard();

            var okResult = Assert.IsType<OkObjectResult>(result);

            var recentProperty = okResult.Value!.GetType()
                .GetProperty("recentSubmissions");

            var recent = recentProperty!.GetValue(okResult.Value);

            var submissions = Assert.IsAssignableFrom<System.Collections.IEnumerable>(
                recent);

            Assert.Equal(5, submissions.Cast<object>().Count());
        }

        // ==========================================
        // UPDATE PROFILE TESTS
        // ==========================================

        [Fact]
        public async Task UpdateProfile_ReturnsUnauthorized_WhenStudentIdInvalid()
        {
            using var context = CreateContext();
            var controller = CreateController(context, "invalid");

            var request = new UpdateStudentProfileRequest
            {
                FullName = "Updated Student"
            };

            var result = await controller.UpdateProfile(request);

            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public async Task UpdateProfile_ReturnsNotFound_WhenStudentDoesNotExist()
        {
            using var context = CreateContext();
            var controller = CreateController(context);

            var request = new UpdateStudentProfileRequest
            {
                FullName = "Updated Student"
                
            };

            var result = await controller.UpdateProfile(request);

            Assert.IsType<NotFoundObjectResult>(result);
        }


        [Fact]
        public async Task UpdateProfile_UpdatesStudentSuccessfully()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new UpdateStudentProfileRequest
            {
                FullName = "  Updated Student  "
                
            };

            var result = await controller.UpdateProfile(request);

            Assert.IsType<OkObjectResult>(result);

            var updatedStudent = await context.Students
                .FirstAsync(s => s.StudentId == 1);

            Assert.Equal("Updated Student", updatedStudent.FullName);
            Assert.Equal("student1@test.com", updatedStudent.Email);
        }

        // ==========================================
        // CHANGE PASSWORD TESTS
        // ==========================================

        [Fact]
        public async Task ChangePassword_ReturnsUnauthorized_WhenStudentIdInvalid()
        {
            using var context = CreateContext();
            var controller = CreateController(context, "invalid");

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "OldPassword123",
                NewPassword = "NewPassword123",
                ConfirmPassword = "NewPassword123"
            };

            var result = await controller.ChangePassword(request);

            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public async Task ChangePassword_ReturnsNotFound_WhenStudentDoesNotExist()
        {
            using var context = CreateContext();
            var controller = CreateController(context);

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "OldPassword123",
                NewPassword = "NewPassword123",
                ConfirmPassword = "NewPassword123"
            };

            var result = await controller.ChangePassword(request);

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task ChangePassword_ReturnsBadRequest_WhenCurrentPasswordIncorrect()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "WrongPassword123",
                NewPassword = "NewPassword123",
                ConfirmPassword = "NewPassword123"
            };

            var result = await controller.ChangePassword(request);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task ChangePassword_ReturnsBadRequest_WhenNewPasswordSameAsCurrent()
        {
            using var context = CreateContext();

            context.Students.Add(CreateStudent());
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "OldPassword123",
                NewPassword = "OldPassword123",
                ConfirmPassword = "OldPassword123"
            };

            var result = await controller.ChangePassword(request);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task ChangePassword_UpdatesPasswordSuccessfully()
        {
            using var context = CreateContext();

            var student = CreateStudent();
            context.Students.Add(student);
            await context.SaveChangesAsync();

            var controller = CreateController(context);

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "OldPassword123",
                NewPassword = "NewPassword123",
                ConfirmPassword = "NewPassword123"
            };

            var result = await controller.ChangePassword(request);

            Assert.IsType<OkObjectResult>(result);

            var updatedStudent = await context.Students
                .FirstAsync(s => s.StudentId == 1);

            var hasher = new PasswordHasher<Student>();

            var verification = hasher.VerifyHashedPassword(
                updatedStudent,
                updatedStudent.PasswordHash,
                "NewPassword123");

            Assert.NotEqual(
                PasswordVerificationResult.Failed,
                verification);
        }
    }
}
