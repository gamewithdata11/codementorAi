using System.Net;
using System.Net.Mail;
using Moq;
using CodeMentorAI.Services;
using Xunit;

namespace CodeMentorAI.Tests
{
    public class SmtpEmailTransportTests
    {
        [Fact]
        public async Task SendAsync_CallsWrapperWithCorrectParameters()
        {
            // Arrange
            var mockWrapper = new Mock<ISmtpClientWrapper>();

            mockWrapper
                .Setup(x => x.SendAsync(
                    It.IsAny<MailMessage>(),
                    It.IsAny<string>(),
                    It.IsAny<int>(),
                    It.IsAny<NetworkCredential>()))
                .Returns(Task.CompletedTask);

            var transport = new SmtpEmailTransport(mockWrapper.Object);

            var message = new MailMessage(
                "sender@example.com",
                "receiver@example.com",
                "Test Subject",
                "Test Body");

            var credentials = new NetworkCredential(
                "testuser",
                "testpassword");

            // Act
            await transport.SendAsync(
                message,
                "smtp.example.com",
                587,
                credentials);

            // Assert
            mockWrapper.Verify(x => x.SendAsync(
                message,
                "smtp.example.com",
                587,
                credentials),
                Times.Once);
        }

        [Fact]
        public async Task SendAsync_PropagatesWrapperException()
        {
            // Arrange
            var mockWrapper = new Mock<ISmtpClientWrapper>();

            mockWrapper
                .Setup(x => x.SendAsync(
                    It.IsAny<MailMessage>(),
                    It.IsAny<string>(),
                    It.IsAny<int>(),
                    It.IsAny<NetworkCredential>()))
                .ThrowsAsync(new InvalidOperationException("SMTP failure"));

            var transport = new SmtpEmailTransport(mockWrapper.Object);

            var message = new MailMessage(
                "sender@example.com",
                "receiver@example.com",
                "Test Subject",
                "Test Body");

            var credentials = new NetworkCredential(
                "testuser",
                "testpassword");

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => transport.SendAsync(
                    message,
                    "smtp.example.com",
                    587,
                    credentials));

            Assert.Equal("SMTP failure", exception.Message);
        }
    }
}