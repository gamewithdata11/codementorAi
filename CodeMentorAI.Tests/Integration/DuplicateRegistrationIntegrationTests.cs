using System.Net;
using System.Net.Http.Json;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class DuplicateRegistrationIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public DuplicateRegistrationIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Register_ShouldReturnBadRequest_WhenEmailAlreadyExists()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var student = new Student
            {
                FullName = "Existing Student",
                Email = $"duplicate_{Guid.NewGuid()}@test.com",
                IsEmailVerified = true
            };

            student.PasswordHash =
                new PasswordHasher<Student>().HashPassword(
                    student, "OriginalPassword@123");

            db.Students.Add(student);
            await db.SaveChangesAsync();

            var originalStudentId = student.StudentId;
            var originalPasswordHash = student.PasswordHash;

            // Act
            var response = await _client.PostAsJsonAsync(
                "api/Auth/register",
                new
                {
                    FullName = "Another Student",
                    Email = student.Email,
                    Password = "NewPassword@123"
                });

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);

            var students = db.Students
                .Where(s => s.Email == student.Email)
                .ToList();

            Assert.Single(students);

            Assert.Equal(
                originalStudentId,
                students[0].StudentId);

            Assert.Equal(
                originalPasswordHash,
                students[0].PasswordHash);

            Assert.Equal(
                "Existing Student",
                students[0].FullName);
        }
    }
}