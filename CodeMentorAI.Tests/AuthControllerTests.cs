
using CodeMentorAI.Controllers;
using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace CodeMentorAI.Tests;

public class AuthControllerTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static IConfiguration CreateConfiguration()
    {
        var settings = new Dictionary<string, string?>
        {
            ["AppSettings:BaseUrl"] = "https://localhost:7185",
            ["Jwt:Key"] =
                "ThisIsATestJwtSigningKeyLongEnoughForHmacSha256_123456789",
            ["Jwt:Issuer"] = "CodeMentorAI",
            ["Jwt:Audience"] = "CodeMentorAIStudents",
            ["Jwt:ExpiryMinutes"] = "60"
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }

    private static Mock<IEmailService> CreateEmailMock()
    {
        var emailMock = new Mock<IEmailService>();

        emailMock
            .Setup(x => x.SendEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        return emailMock;
    }

    private static AuthController CreateController(
        AppDbContext context,
        Mock<IEmailService> emailMock)
    {
        return new AuthController(
            context,
            CreateConfiguration(),
            emailMock.Object);
    }

    private static Student CreateStudent(
        string email,
        string password,
        bool verified)
    {
        var student = new Student
        {
            FullName = "Test Student",
            Email = email,
            IsEmailVerified = verified,
            CreatedAt = DateTime.UtcNow
        };

        var hasher = new PasswordHasher<Student>();

        student.PasswordHash = hasher.HashPassword(
            student,
            password);

        return student;
    }

    [Fact]
    public async Task Register_NewStudent_ReturnsOk()
    {
        using var context = CreateContext();
        var emailMock = CreateEmailMock();

        var controller = CreateController(context, emailMock);

        var request = new RegisterRequest
        {
            FullName = "Test Student",
            Email = "student@example.com",
            Password = "Password123"
        };

        var result = await controller.Register(request);

        Assert.IsType<OkObjectResult>(result);

        var student = await context.Students
            .FirstOrDefaultAsync(s => s.Email == request.Email);

        Assert.NotNull(student);
        Assert.False(student.IsEmailVerified);
        Assert.NotEmpty(student.PasswordHash);
        Assert.NotNull(student.EmailVerificationTokenHash);

        emailMock.Verify(
            x => x.SendEmailAsync(
                request.Email,
                "Verify Your CodeMentorAI Email",
                It.IsAny<string>()),
            Times.Once);
    }

    [Fact]
    public async Task Register_ExistingEmail_ReturnsBadRequest()
    {
        using var context = CreateContext();

        context.Students.Add(CreateStudent(
            "student@example.com",
            "Password123",
            true));

        await context.SaveChangesAsync();

        var emailMock = CreateEmailMock();
        var controller = CreateController(context, emailMock);

        var request = new RegisterRequest
        {
            FullName = "Another Student",
            Email = "student@example.com",
            Password = "Password123"
        };

        var result = await controller.Register(request);

        Assert.IsType<BadRequestObjectResult>(result);

        emailMock.Verify(
            x => x.SendEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsUnauthorized()
    {
        using var context = CreateContext();

        var emailMock = CreateEmailMock();
        var controller = CreateController(context, emailMock);

        var request = new LoginRequest
        {
            Email = "unknown@example.com",
            Password = "Password123"
        };

        var result = await controller.Login(request);

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        using var context = CreateContext();

        context.Students.Add(CreateStudent(
            "student@example.com",
            "CorrectPassword123",
            true));

        await context.SaveChangesAsync();

        var emailMock = CreateEmailMock();
        var controller = CreateController(context, emailMock);

        var request = new LoginRequest
        {
            Email = "student@example.com",
            Password = "WrongPassword123"
        };

        var result = await controller.Login(request);

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task Login_UnverifiedEmail_ReturnsForbidden()
    {
        using var context = CreateContext();

        context.Students.Add(CreateStudent(
            "student@example.com",
            "Password123",
            false));

        await context.SaveChangesAsync();

        var emailMock = CreateEmailMock();
        var controller = CreateController(context, emailMock);

        var request = new LoginRequest
        {
            Email = "student@example.com",
            Password = "Password123"
        };

        var result = await controller.Login(request);

        var statusResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(403, statusResult.StatusCode);
    }

    [Fact]
    public async Task Login_VerifiedStudent_ReturnsJwtToken()
    {
        using var context = CreateContext();

        context.Students.Add(CreateStudent(
            "student@example.com",
            "Password123",
            true));

        await context.SaveChangesAsync();

        var emailMock = CreateEmailMock();
        var controller = CreateController(context, emailMock);

        var request = new LoginRequest
        {
            Email = "student@example.com",
            Password = "Password123"
        };

        var result = await controller.Login(request);

        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.NotNull(okResult.Value);

        var tokenProperty = okResult.Value.GetType()
            .GetProperty("token");

        Assert.NotNull(tokenProperty);

        var token = tokenProperty.GetValue(okResult.Value) as string;

        Assert.False(string.IsNullOrWhiteSpace(token));
    }
}
