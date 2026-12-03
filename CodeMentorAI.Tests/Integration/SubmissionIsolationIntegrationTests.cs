using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class SubmissionIsolationIntegrationTests
    {
        [Fact]
        public async Task GetSubmissions_ShouldReturnOnlyCurrentStudentData()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var passwordHasher = new PasswordHasher<Student>();

            var student1 = new Student
            {
                FullName = "Student One",
                Email = "student1@test.com",
                IsEmailVerified = true,
                CreatedAt = DateTime.UtcNow
            };

            student1.PasswordHash = passwordHasher.HashPassword(
                student1, "TestPassword123!");

            var student2 = new Student
            {
                FullName = "Student Two",
                Email = "student2@test.com",
                IsEmailVerified = true,
                CreatedAt = DateTime.UtcNow
            };

            student2.PasswordHash = passwordHasher.HashPassword(
                student2, "TestPassword123!");

            context.Students.AddRange(student1, student2);
            await context.SaveChangesAsync();

            context.Submissions.AddRange(
                new Submission
                {
                    StudentId = student1.StudentId,
                    Code = "Student One Code",
                    Language = "C#",
                    Topic = "OOP"
                },
                new Submission
                {
                    StudentId = student2.StudentId,
                    Code = "Student Two Code",
                    Language = "Python",
                    Topic = "ML"
                });

            await context.SaveChangesAsync();

            // Login as Student One
            var loginResponse = await client.PostAsJsonAsync(
                "/api/Auth/login",
                new
                {
                    email = "student1@test.com",
                    password = "TestPassword123!"
                });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginData = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginData);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginData!.Token);

            // Act
            var response = await client.GetAsync("/api/Submissions");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var json = await response.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(json);
            var submissions = document.RootElement;

            Assert.Equal(1, submissions.GetArrayLength());

            Assert.Equal(
                "Student One Code",
                submissions[0].GetProperty("code").GetString());

            Assert.DoesNotContain("Student Two Code", json);
        }

        private class LoginResponse
        {
            public string Token { get; set; } = string.Empty;
        }
    }
}