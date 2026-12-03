
using System.Net;
using System.Net.Mail;
using System.Linq;
using CodeMentorAI.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CodeMentorAI.Tests;

public class GmailEmailServiceTests
{
    private static GmailEmailService CreateService(
        Dictionary<string, string?>? settings = null,
        IEmailTransport? transport = null)
    {
        settings ??= new Dictionary<string, string?>();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        return new GmailEmailService(
            configuration,
            NullLogger<GmailEmailService>.Instance,
            transport);
    }

    private static Dictionary<string, string?> ValidSettings()
    {
        return new Dictionary<string, string?>
        {
            ["EmailSettings:SmtpServer"] = "smtp.gmail.com",
            ["EmailSettings:SmtpPort"] = "587",
            ["EmailSettings:SenderName"] = "CodeMentorAI",
            ["EmailSettings:SenderEmail"] = "sender@example.com",
            ["EmailSettings:Username"] = "sender@example.com",
            ["EmailSettings:AppPassword"] = "test-password"
        };
    }

    // TEST 1: Missing SMTP server
    [Fact]
    public async Task SendEmailAsync_MissingSmtpServer_ThrowsException()
    {
        var settings = ValidSettings();
        settings.Remove("EmailSettings:SmtpServer");

        var service = CreateService(settings);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendEmailAsync(
                "student@example.com", "Test", "Hello"));

        Assert.Equal("SMTP server is missing.", exception.Message);
    }

    // TEST 2: Missing SMTP port
    [Fact]
    public async Task SendEmailAsync_MissingSmtpPort_ThrowsException()
    {
        var settings = ValidSettings();
        settings.Remove("EmailSettings:SmtpPort");

        var service = CreateService(settings);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendEmailAsync(
                "student@example.com", "Test", "Hello"));

        Assert.Equal("SMTP port is missing.", exception.Message);
    }

    // TEST 3: Invalid SMTP port
    [Fact]
    public async Task SendEmailAsync_InvalidSmtpPort_ThrowsFormatException()
    {
        var settings = ValidSettings();
        settings["EmailSettings:SmtpPort"] = "invalid";

        var service = CreateService(settings);

        await Assert.ThrowsAsync<FormatException>(
            () => service.SendEmailAsync(
                "student@example.com", "Test", "Hello"));
    }

    // TEST 4: Missing sender email
    [Fact]
    public async Task SendEmailAsync_MissingSenderEmail_ThrowsException()
    {
        var settings = ValidSettings();
        settings.Remove("EmailSettings:SenderEmail");

        var service = CreateService(settings);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendEmailAsync(
                "student@example.com", "Test", "Hello"));

        Assert.Equal("Sender email is missing.", exception.Message);
    }

    // TEST 5: Missing SMTP username
    [Fact]
    public async Task SendEmailAsync_MissingUsername_ThrowsException()
    {
        var settings = ValidSettings();
        settings.Remove("EmailSettings:Username");

        var service = CreateService(settings);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendEmailAsync(
                "student@example.com", "Test", "Hello"));

        Assert.Equal("SMTP username is missing.", exception.Message);
    }

    // TEST 6: Missing SMTP app password
    [Fact]
    public async Task SendEmailAsync_MissingAppPassword_ThrowsException()
    {
        var settings = ValidSettings();
        settings.Remove("EmailSettings:AppPassword");

        var service = CreateService(settings);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendEmailAsync(
                "student@example.com", "Test", "Hello"));

        Assert.Equal("SMTP App Password is missing.", exception.Message);
    }

    // TEST 7: Successful email delivery
    [Fact]
    public async Task SendEmailAsync_ValidSettings_SendsEmailSuccessfully()
    {
        var transport = new Mock<IEmailTransport>();

        transport
            .Setup(x => x.SendAsync(
                It.IsAny<MailMessage>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<NetworkCredential>()))
            .Returns(Task.CompletedTask);

        var service = CreateService(
            ValidSettings(),
            transport.Object);

        await service.SendEmailAsync(
            "student@example.com",
            "Test Subject",
            "<h1>Hello Student</h1>");

        transport.Verify(x => x.SendAsync(
            It.Is<MailMessage>(m =>
                m.To.Any(a => a.Address == "student@example.com") &&
                m.Subject == "Test Subject" &&
                m.Body == "<h1>Hello Student</h1>" &&
                m.IsBodyHtml),
            "smtp.gmail.com",
            587,
            It.Is<NetworkCredential>(c =>
                c.UserName == "sender@example.com" &&
                c.Password == "test-password")),
            Times.Once);
    }

    // TEST 8: Transport failure
    [Fact]
    public async Task SendEmailAsync_TransportFails_ThrowsException()
    {
        var transport = new Mock<IEmailTransport>();

        transport
            .Setup(x => x.SendAsync(
                It.IsAny<MailMessage>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<NetworkCredential>()))
            .ThrowsAsync(
                new InvalidOperationException("SMTP unavailable"));

        var service = CreateService(
            ValidSettings(),
            transport.Object);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendEmailAsync(
                "student@example.com",
                "Test",
                "Hello"));

        Assert.Equal("SMTP unavailable", exception.Message);
    }

    // TEST 9: Verify transport is called exactly once
    [Fact]
    public async Task SendEmailAsync_ValidSettings_CallsTransportOnce()
    {
        var transport = new Mock<IEmailTransport>();

        transport
            .Setup(x => x.SendAsync(
                It.IsAny<MailMessage>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<NetworkCredential>()))
            .Returns(Task.CompletedTask);

        var service = CreateService(
            ValidSettings(),
            transport.Object);

        await service.SendEmailAsync(
            "student@example.com",
            "Subject",
            "Body");

        transport.Verify(
            x => x.SendAsync(
                It.IsAny<MailMessage>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<NetworkCredential>()),
            Times.Once);
    }
    [Fact]
    public async Task SendEmailAsync_MissingSenderName_UsesDefaultName()
    {
        var settings = ValidSettings();
        settings.Remove("EmailSettings:SenderName");

        var transport = new Mock<IEmailTransport>();

        MailMessage? capturedMessage = null;

        transport
            .Setup(x => x.SendAsync(
                It.IsAny<MailMessage>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<NetworkCredential>()))
            .Callback<MailMessage, string, int, NetworkCredential>(
                (message, server, port, credentials) =>
                {
                    capturedMessage = message;
                })
            .Returns(Task.CompletedTask);

        var service = new GmailEmailService(
            new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build(),
            NullLogger<GmailEmailService>.Instance,
            transport.Object);

        await service.SendEmailAsync(
            "student@example.com",
            "Test",
            "Hello");

        Assert.NotNull(capturedMessage);
        Assert.Equal(
            "CodeMentorAI",
            capturedMessage.From!.DisplayName);

        capturedMessage.Dispose();
    }
}
