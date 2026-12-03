
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

using CodeMentorAI.Data;
using CodeMentorAI.Models;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class StudentSkillsIntegrationTests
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

        private static async Task SeedSkillsAsync(
            CustomWebApplicationFactory factory)
        {
            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            context.StudentSkills.AddRange(
                new StudentSkill
                {
                    SkillId = 1,
                    StudentId = 1,
                    Topic = "C#",
                    TotalAttempts = 10,
                    AverageScore = 95,
                    LastPracticedAt = DateTime.UtcNow
                },
                new StudentSkill
                {
                    SkillId = 2,
                    StudentId = 1,
                    Topic = "Python",
                    TotalAttempts = 5,
                    AverageScore = 80,
                    LastPracticedAt = DateTime.UtcNow.AddDays(-1)
                },
                new StudentSkill
                {
                    SkillId = 3,
                    StudentId = 2,
                    Topic = "Java",
                    TotalAttempts = 8,
                    AverageScore = 99,
                    LastPracticedAt = DateTime.UtcNow
                });

            await context.SaveChangesAsync();
        }

        // TEST 1: Unauthorized access
        [Fact]
        public async Task StudentSkills_WithoutJwt_ReturnsUnauthorized()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var response = await client.GetAsync(
                "/api/StudentSkills");

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        // TEST 2: Retrieve skills successfully
        [Fact]
        public async Task StudentSkills_WithValidJwt_ReturnsStudentSkills()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);
            await SeedSkillsAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync(
                "/api/StudentSkills");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            var skills = json.RootElement;

            Assert.Equal(2, skills.GetArrayLength());

            Assert.Equal(
                "C#",
                skills[0].GetProperty("topic").GetString());

            Assert.Equal(
                95,
                skills[0].GetProperty("averageScore").GetDouble());

            Assert.Equal(
                "Python",
                skills[1].GetProperty("topic").GetString());

            Assert.Equal(
                80,
                skills[1].GetProperty("averageScore").GetDouble());
        }

        // TEST 3: Student has no skills
        [Fact]
        public async Task StudentSkills_WithNoSkills_ReturnsEmptyArray()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync(
                "/api/StudentSkills");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            Assert.Equal(
                0,
                json.RootElement.GetArrayLength());
        }

        // TEST 4: Student data isolation
        [Fact]
        public async Task StudentSkills_ReturnsOnlyAuthenticatedStudentsSkills()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);
            await SeedSkillsAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync(
                "/api/StudentSkills");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            var skills = json.RootElement;

            Assert.Equal(2, skills.GetArrayLength());

            foreach (var skill in skills.EnumerateArray())
            {
                Assert.NotEqual(
                    "Java",
                    skill.GetProperty("topic").GetString());
            }
        }
    }
}
