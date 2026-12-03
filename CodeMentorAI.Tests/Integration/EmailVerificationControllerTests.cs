using CodeMentorAI.Controllers;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class EmailVerificationControllerTests
    {
        [Fact]
        public async Task Verify_MissingEmailOrToken_ReturnsBadRequest()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            var response = await client.GetAsync(
                "/api/EmailVerification/verify?email=&token=");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Verify_StudentNotFound_ReturnsBadRequest()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            var response = await client.GetAsync(
                "/api/EmailVerification/verify?email=missing@example.com&token=abc");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Verify_AlreadyVerified_ReturnsOk()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            await SeedStudent(factory, verified: true);

            var response = await client.GetAsync(
                "/api/EmailVerification/verify?email=test@example.com&token=abc");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Verify_ExpiredToken_ReturnsBadRequest()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            var token = PasswordResetTokenHelper.GenerateToken();

            await SeedStudent(
                factory,
                tokenHash: PasswordResetTokenHelper.HashToken(token),
                expiry: DateTime.UtcNow.AddMinutes(-10));

            var response = await client.GetAsync(
                $"/api/EmailVerification/verify?email=test@example.com&token={token}");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Verify_WrongToken_ReturnsBadRequest()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            var token = PasswordResetTokenHelper.GenerateToken();
            var wrongToken = PasswordResetTokenHelper.GenerateToken();

            await SeedStudent(
                factory,
                tokenHash: PasswordResetTokenHelper.HashToken(token),
                expiry: DateTime.UtcNow.AddMinutes(30));

            var response = await client.GetAsync(
                $"/api/EmailVerification/verify?email=test@example.com&token={wrongToken}");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Verify_ValidToken_VerifiesStudent()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            var token = PasswordResetTokenHelper.GenerateToken();

            await SeedStudent(
                factory,
                tokenHash: PasswordResetTokenHelper.HashToken(token),
                expiry: DateTime.UtcNow.AddMinutes(30));

            var response = await client.GetAsync(
                $"/api/EmailVerification/verify?email=test@example.com&token={token}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var student = await context.Students.FirstAsync();

            Assert.True(student.IsEmailVerified);
            Assert.Null(student.EmailVerificationTokenHash);
            Assert.Null(student.EmailVerificationTokenExpiresAt);
        }
        [Fact]
        public async Task Verify_MissingTokenHash_ReturnsBadRequest()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            await SeedStudent(
                factory,
                tokenHash: null,
                expiry: DateTime.UtcNow.AddMinutes(30));

            var response = await client.GetAsync(
                "/api/EmailVerification/verify?email=test@example.com&token=abc");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        [Fact]
        public async Task Verify_MissingExpiration_ReturnsBadRequest()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            var token = PasswordResetTokenHelper.GenerateToken();

            await SeedStudent(
                factory,
                tokenHash: PasswordResetTokenHelper.HashToken(token),
                expiry: null);

            var response = await client.GetAsync(
                $"/api/EmailVerification/verify?email=test@example.com&token={token}");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        [Fact]
        public async Task Resend_StudentNotFound_ReturnsOk()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                "/api/EmailVerification/resend",
                new ResendVerificationRequest
                {
                    Email = "missing@example.com"
                });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(factory.FakeEmailService.WasCalled);
        }

        [Fact]
        public async Task Resend_AlreadyVerified_ReturnsOk()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            await SeedStudent(factory, verified: true);

            var response = await client.PostAsJsonAsync(
                "/api/EmailVerification/resend",
                new ResendVerificationRequest
                {
                    Email = "test@example.com"
                });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(factory.FakeEmailService.WasCalled);
        }

        [Fact]
        public async Task Resend_EmailSent_ReturnsOk()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            await SeedStudent(factory);

            var response = await client.PostAsJsonAsync(
                "/api/EmailVerification/resend",
                new ResendVerificationRequest
                {
                    Email = "test@example.com"
                });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(factory.FakeEmailService.WasCalled);

            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var student = await context.Students.FirstAsync();

            Assert.NotNull(student.EmailVerificationTokenHash);
            Assert.NotNull(student.EmailVerificationTokenExpiresAt);
        }

        [Fact]
        public async Task Resend_EmailFailure_Returns503()
        {
            using var factory = new TestFactory();
            var client = factory.CreateClient();

            await SeedStudent(factory);
            factory.FakeEmailService.ThrowOnSend = true;

            var response = await client.PostAsJsonAsync(
                "/api/EmailVerification/resend",
                new ResendVerificationRequest
                {
                    Email = "test@example.com"
                });

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        }

        private static async Task SeedStudent(
            TestFactory factory,
            bool verified = false,
            string? tokenHash = null,
            DateTime? expiry = null)
        {
            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            context.Students.Add(new Student
            {
                FullName = "Test Student",
                Email = "test@example.com",
                PasswordHash = "test-hash",
                IsEmailVerified = verified,
                EmailVerificationTokenHash = tokenHash,
                EmailVerificationTokenExpiresAt = expiry
            });

            await context.SaveChangesAsync();
        }

        private class TestFactory : CustomWebApplicationFactory
        {
            public FakeEmailService FakeEmailService { get; } =
                new FakeEmailService();

            protected override void ConfigureWebHost(
                IWebHostBuilder builder)
            {
                base.ConfigureWebHost(builder);

                builder.ConfigureAppConfiguration(
                    (_, configuration) =>
                    {
                        configuration.AddInMemoryCollection(
                            new Dictionary<string, string?>
                            {
                                ["AppSettings:BaseUrl"] =
                                    "https://test.example.com"
                            });
                    });

                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IEmailService>();
                    services.AddSingleton<IEmailService>(FakeEmailService);
                });
            }
        }

        private class FakeEmailService : IEmailService
        {
            public bool WasCalled { get; private set; }
            public bool ThrowOnSend { get; set; }

            public Task SendEmailAsync(
                string toEmail,
                string subject,
                string body)
            {
                WasCalled = true;

                if (ThrowOnSend)
                {
                    throw new Exception("Test email failure");
                }

                return Task.CompletedTask;
            }
        }
    }
}
