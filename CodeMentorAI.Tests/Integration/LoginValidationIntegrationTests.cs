using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class LoginValidationIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public LoginValidationIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Login_ShouldReturnBadRequest_WhenEmailIsMissing()
        {
            var response = await _client.PostAsJsonAsync(
                "api/Auth/login",
                new
                {
                    Email = "",
                    Password = "Password@123"
                });

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        [Fact]
        public async Task Login_ShouldReturnBadRequest_WhenPasswordIsMissing()
        {
            var response = await _client.PostAsJsonAsync(
                "api/Auth/login",
                new
                {
                    Email = "student@test.com",
                    Password = ""
                });

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        [Fact]
        public async Task Login_ShouldReturnBadRequest_WhenEmailIsInvalid()
        {
            var response = await _client.PostAsJsonAsync(
                "api/Auth/login",
                new
                {
                    Email = "invalid-email",
                    Password = "Password@123"
                });

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }
    }
}