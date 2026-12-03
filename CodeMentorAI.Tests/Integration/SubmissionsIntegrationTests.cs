
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class SubmissionsIntegrationTests
    {
        private const string TestJwtKey =
            "integration-test-key-12345678901234567890";

        private const string TestIssuer =
            "CodeMentorAI.Tests";

        private const string TestAudience =
            "CodeMentorAI.Tests";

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

        private static async Task SeedStudentsAsync(
            CustomWebApplicationFactory factory)
        {
            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var hasher = new PasswordHasher<Student>();

            context.Students.AddRange(
                new Student
                {
                    StudentId = 1,
                    FullName = "Student One",
                    Email = "student1@test.com",
                    PasswordHash = hasher.HashPassword(
                        null!, "TestPassword123"),
                    CreatedAt = DateTime.UtcNow
                },
                new Student
                {
                    StudentId = 2,
                    FullName = "Student Two",
                    Email = "student2@test.com",
                    PasswordHash = hasher.HashPassword(
                        null!, "TestPassword123"),
                    CreatedAt = DateTime.UtcNow
                });

            await context.SaveChangesAsync();
        }

        private static async Task SeedSubmissionsAsync(
            CustomWebApplicationFactory factory)
        {
            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            context.Submissions.AddRange(
                new Submission
                {
                    SubmissionId = 1,
                    StudentId = 1,
                    Code = "Console.WriteLine(1);",
                    Language = "C#",
                    Topic = "Basics",
                    SubmittedAt = DateTime.UtcNow.AddDays(-2)
                },
                new Submission
                {
                    SubmissionId = 2,
                    StudentId = 1,
                    Code = "print(2)",
                    Language = "Python",
                    Topic = "Loops",
                    SubmittedAt = DateTime.UtcNow.AddDays(-1)
                },
                new Submission
                {
                    SubmissionId = 3,
                    StudentId = 2,
                    Code = "System.out.println(3);",
                    Language = "Java",
                    Topic = "Arrays",
                    SubmittedAt = DateTime.UtcNow
                });

            await context.SaveChangesAsync();
        }

        // TEST 1: Unauthorized submission
        [Fact]
        public async Task SubmitCode_WithoutJwt_ReturnsUnauthorized()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var request = new SubmissionRequest
            {
                Code = "Console.WriteLine(\"Hello\");",
                Language = "C#",
                Topic = "Basics"
            };

            var response = await client.PostAsJsonAsync(
                "/api/Submissions",
                request);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        // TEST 2: Successful code submission
        [Fact]
        public async Task SubmitCode_WithValidJwt_SavesSubmission()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var request = new SubmissionRequest
            {
                Code = "Console.WriteLine(\"Hello World\");",
                Language = "C#",
                Topic = "C# Basics"
            };

            var response = await client.PostAsJsonAsync(
                "/api/Submissions",
                request);

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            var root = json.RootElement;

            Assert.Equal(
                "Code submitted successfully!",
                root.GetProperty("message").GetString());

            Assert.Equal(
                1,
                root.GetProperty("studentId").GetInt32());

            Assert.Equal(
                "C#",
                root.GetProperty("language").GetString());

            Assert.Equal(
                "C# Basics",
                root.GetProperty("topic").GetString());

            // Verify submission was saved in database
            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var savedSubmission = await context.Submissions
                .FirstOrDefaultAsync(s => s.StudentId == 1);

            Assert.NotNull(savedSubmission);

            Assert.Equal(
                request.Code,
                savedSubmission.Code);
        }

        // TEST 3: Retrieve student's submissions
        [Fact]
        public async Task GetSubmissions_WithValidJwt_ReturnsStudentSubmissions()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);
            await SeedSubmissionsAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync(
                "/api/Submissions");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            var submissions = json.RootElement;

            Assert.Equal(2, submissions.GetArrayLength());

            // Newest submission should appear first
            Assert.Equal(
                2,
                submissions[0].GetProperty("submissionId").GetInt32());

            Assert.Equal(
                "Python",
                submissions[0].GetProperty("language").GetString());

            Assert.Equal(
                1,
                submissions[1].GetProperty("submissionId").GetInt32());
        }

        // TEST 4: Empty submissions
        [Fact]
        public async Task GetSubmissions_WithNoData_ReturnsEmptyArray()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync(
                "/api/Submissions");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            Assert.Empty(
                json.RootElement.EnumerateArray());
        }

        // TEST 5: Student data isolation
        [Fact]
        public async Task GetSubmissions_ReturnsOnlyAuthenticatedStudentsData()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);
            await SeedSubmissionsAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync(
                "/api/Submissions");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            foreach (var submission in json.RootElement.EnumerateArray())
            {
                Assert.NotEqual(
                    3,
                    submission.GetProperty("submissionId").GetInt32());

                Assert.NotEqual(
                    "Java",
                    submission.GetProperty("language").GetString());
            }
        }
    }
}
