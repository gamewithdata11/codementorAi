using System.Net;
using System.Net.Mail;
using CodeMentorAI.Services;
using Xunit;

namespace CodeMentorAI.Tests.Services
{
    public class SmtpClientWrapperTests
    {
        [Fact]
        public async Task SendAsync_DelegatesToTransport()
        {
            // Arrange
            var fakeTransport = new FakeSmtpTransport();
            var wrapper = new SmtpClientWrapper(fakeTransport);

            using var message = new MailMessage(
                "sender@example.com",
                "receiver@example.com",
                "Test Subject",
                "Test Body");

            var credentials = new NetworkCredential(
                "testuser",
                "testpassword");

            // Act
            await wrapper.SendAsync(
                message,
                "smtp.example.com",
                587,
                credentials);

            // Assert
            Assert.True(fakeTransport.WasCalled);
            Assert.Same(message, fakeTransport.Message);
            Assert.Equal("smtp.example.com", fakeTransport.SmtpServer);
            Assert.Equal(587, fakeTransport.SmtpPort);
            Assert.Equal("testuser", fakeTransport.Credentials?.UserName);
            Assert.Equal("testpassword", fakeTransport.Credentials?.Password);
        }

        private class FakeSmtpTransport : ISmtpTransport
        {
            public bool WasCalled { get; private set; }
            public MailMessage? Message { get; private set; }
            public string? SmtpServer { get; private set; }
            public int SmtpPort { get; private set; }
            public NetworkCredential? Credentials { get; private set; }

            public Task SendAsync(
                MailMessage message,
                string smtpServer,
                int smtpPort,
                NetworkCredential credentials)
            {
                WasCalled = true;
                Message = message;
                SmtpServer = smtpServer;
                SmtpPort = smtpPort;
                Credentials = credentials;

                return Task.CompletedTask;
            }
        }
    }
}