
using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class DashboardIntegrationTests
    {
        private const string TestJwtKey =
            "integration-test-key-12345678901234567890";

        private const string TestIssuer =
            "CodeMentorAI.Tests";

        private const string TestAudience =
            "CodeMentorAI.Tests";

        // Generate JWT token for integration testing
        private static string CreateJwtToken(int studentId)
        {
            var claims = new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    studentId.ToString()),

                    new Claim("TokenVersion", "0")
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(TestJwtKey));

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: TestIssuer,
                audience: TestAudience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(10),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler()
                .WriteToken(token);
        }

        // Seed test student into integration database
        private static async Task SeedStudentAsync(
            CustomWebApplicationFactory factory)
        {
            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var student = new Student
            {
                StudentId = 1,
                FullName = "Integration Test Student",
                Email = "integration@test.com",

                PasswordHash = new PasswordHasher<Student>()
                    .HashPassword(null!, "TestPassword123"),

                CreatedAt = DateTime.UtcNow
            };

            context.Students.Add(student);

            await context.SaveChangesAsync();
        }

        // TEST 1: Dashboard without JWT
        [Fact]
        public async Task Dashboard_ReturnsUnauthorized_WithoutJwtToken()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var response = await client.GetAsync(
                "/api/Dashboard");

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        // TEST 2: Dashboard with valid JWT
        [Fact]
        public async Task Dashboard_ReturnsStudentData_WithValidJwtToken()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync(
                "/api/Dashboard");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            Assert.Contains(
                "Integration Test Student",
                responseBody);

            Assert.Contains(
                "integration@test.com",
                responseBody);
        }

        // TEST 3: Update profile with valid JWT
        [Fact]
        public async Task UpdateProfile_WithValidJwt_UpdatesStudentSuccessfully()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var request = new UpdateStudentProfileRequest
            {
                FullName = "Updated Integration Student"
                
            };

            var response = await client.PutAsJsonAsync(
                "/api/Dashboard/profile",
                request);

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var student = await context.Students
                .FirstAsync(s => s.StudentId == 1);

            Assert.Equal(
                "Updated Integration Student",
                student.FullName);

            Assert.Equal(
                "integration@test.com",
                student.Email);
        }

        // TEST 4: Update profile without JWT
        [Fact]
        public async Task UpdateProfile_WithoutJwt_ReturnsUnauthorized()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var request = new UpdateStudentProfileRequest
            {
                FullName = "Updated Student"
            };

            var response = await client.PutAsJsonAsync(
                "/api/Dashboard/profile",
                request);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        // TEST 5: Change password with valid credentials
        [Fact]
        public async Task ChangePassword_WithValidCredentials_ChangesPasswordSuccessfully()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var request = new
            {
                CurrentPassword = "TestPassword123",
                NewPassword = "NewPassword@123",
                ConfirmPassword = "NewPassword@123"
            };

            var response = await client.PostAsJsonAsync(
                "/api/Dashboard/change-password",
                request);

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var student = await context.Students
                .FirstAsync(s => s.StudentId == 1);

            var hasher = new PasswordHasher<Student>();

            var result = hasher.VerifyHashedPassword(
                student,
                student.PasswordHash,
                "NewPassword@123");

            Assert.NotEqual(
                PasswordVerificationResult.Failed,
                result);
        }

        // TEST 6: Change password without JWT
        [Fact]
        public async Task ChangePassword_WithoutJwt_ReturnsUnauthorized()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var request = new
            {
                CurrentPassword = "TestPassword123",
                NewPassword = "NewPassword123",
                ConfirmPassword = "NewPassword123"
            };

            var response = await client.PostAsJsonAsync(
                "/api/Dashboard/change-password",
                request);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        // TEST 7: Change password with incorrect current password
        [Fact]
        public async Task ChangePassword_WithIncorrectCurrentPassword_ReturnsBadRequest()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var request = new
            {
                CurrentPassword = "WrongPassword123",
                NewPassword = "NewPassword123",
                ConfirmPassword = "NewPassword123"
            };

            var response = await client.PostAsJsonAsync(
                "/api/Dashboard/change-password",
                request);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }
        // TEST 8: Judge0 service registration
        [Fact]
        public void Judge0Service_ResolvesSuccessfully()
        {
            using var factory = new CustomWebApplicationFactory();
            using var scope = factory.Services.CreateScope();

            var service = scope.ServiceProvider
                .GetRequiredService<ICodeExecutionService>();

            Assert.NotNull(service);
        }
        // TEST 9: Gemini service registration
        [Fact]
        public void GeminiService_ResolvesSuccessfully()
        {
            using var factory = new CustomWebApplicationFactory();
            using var scope = factory.Services.CreateScope();

            var service = scope.ServiceProvider
                .GetRequiredService<ICodeReviewService>();

            Assert.NotNull(service);
        }
    }
}
