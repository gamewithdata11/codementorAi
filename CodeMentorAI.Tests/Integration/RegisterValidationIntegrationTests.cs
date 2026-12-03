using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class RegisterValidationIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public RegisterValidationIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Theory]
        [InlineData("", "student@test.com", "Password@123")]
        [InlineData("A", "student@test.com", "Password@123")]
        [InlineData("Student", "invalid-email", "Password@123")]
        [InlineData("Student", "", "Password@123")]
        [InlineData("Student", "student@test.com", "short")]
        [InlineData("Student", "student@test.com", "")]
        public async Task Register_ShouldReturnBadRequest_WhenInputIsInvalid(
            string fullName,
            string email,
            string password)
        {
            // Arrange
            var request = new
            {
                FullName = fullName,
                Email = email,
                Password = password
            };

            // Act
            var response = await _client.PostAsJsonAsync(
                "api/Auth/register",
                request);

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }
    }
}