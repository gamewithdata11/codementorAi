using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class StudentSkillsIsolationIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public StudentSkillsIsolationIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task StudentSkills_ShouldReturnOnlyCurrentStudentSkills()
        {
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var passwordHasher = new PasswordHasher<Student>();

            var student1 = new Student
            {
                FullName = "Student One",
                Email = $"student1_{Guid.NewGuid()}@test.com",
                IsEmailVerified = true
            };

            student1.PasswordHash = passwordHasher.HashPassword(
                student1, "Test@123");

            var student2 = new Student
            {
                FullName = "Student Two",
                Email = $"student2_{Guid.NewGuid()}@test.com",
                IsEmailVerified = true
            };

            student2.PasswordHash = passwordHasher.HashPassword(
                student2, "Test@123");

            db.Students.AddRange(student1, student2);
            await db.SaveChangesAsync();

            db.StudentSkills.AddRange(
                new StudentSkill
                {
                    StudentId = student1.StudentId,
                    Topic = "CSharp",
                    TotalAttempts = 5,
                    AverageScore = 85,
                    LastPracticedAt = DateTime.UtcNow
                },
                new StudentSkill
                {
                    StudentId = student2.StudentId,
                    Topic = "Python",
                    TotalAttempts = 3,
                    AverageScore = 90,
                    LastPracticedAt = DateTime.UtcNow
                });

            await db.SaveChangesAsync();

            var loginResponse = await _client.PostAsJsonAsync(
                "api/Auth/login",
                new
                {
                    Email = student1.Email,
                    Password = "Test@123"
                });

            loginResponse.EnsureSuccessStatusCode();

            var loginData = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginData!.Token);

            var response = await _client.GetAsync("api/StudentSkills");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var skills = await response.Content
                .ReadFromJsonAsync<List<SkillResponse>>();

            Assert.NotNull(skills);
            Assert.Single(skills);

            Assert.Equal("CSharp", skills![0].Topic);
            Assert.DoesNotContain(skills, s => s.Topic == "Python");
        }

        private class LoginResponse
        {
            public string Token { get; set; } = string.Empty;
        }

        private class SkillResponse
        {
            public string Topic { get; set; } = string.Empty;
        }
    }
}