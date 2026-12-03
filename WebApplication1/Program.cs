
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

using Asp.Versioning;
using CodeMentorAI.Data;
using CodeMentorAI.Middleware;
using CodeMentorAI.Services;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

using Serilog;

var builder = WebApplication.CreateBuilder(args);
// CORS Configuration for Angular Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularFrontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Configure Serilog
builder.Host.UseSerilog((context, configuration) =>
{
    configuration
        .MinimumLevel.Information()
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File(
            path: "Logs/codementorai-.log",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 14,
            fileSizeLimitBytes: 10 * 1024 * 1024,
            rollOnFileSizeLimit: true,
            outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
        );
});

// Register services
builder.Services.AddScoped<ISmtpTransport, SmtpTransport>();
builder.Services.AddScoped<ISmtpClientWrapper, SmtpClientWrapper>();
builder.Services.AddScoped<IEmailTransport, SmtpEmailTransport>();
builder.Services.AddScoped<IEmailService, GmailEmailService>();

builder.Services.AddHostedService<PasswordResetTokenCleanupService>();

// Gemini Code Review Service
builder.Services.AddHttpClient<
    ICodeReviewService,
    GeminiCodeReviewService>(client =>
    {
        client.Timeout = TimeSpan.FromMinutes(3);
    });

// JDoodle Code Execution Service
builder.Services.AddHttpClient<
    ICodeExecutionService,
    JDoodleCodeExecutionService>(client =>
    {
        client.BaseAddress =
            new Uri("https://api.jdoodle.com/v1/");

        client.Timeout = TimeSpan.FromSeconds(60);
    });

// Configure API rate limiting
bool isTesting = builder.Environment.IsEnvironment("Testing");

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    // Login Policy: 5 requests per minute
    options.AddPolicy("LoginPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Register Policy: 5 requests per 15 minutes in production.
    // Higher limit in Testing prevents validation tests from
    // exhausting the registration rate limit.
    options.AddPolicy("RegisterPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = isTesting ? 100 : 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Submission Policy: 10 requests per minute
    options.AddPolicy("SubmissionPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value
                ?? context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Email Verification Policy: 3 requests per 15 minutes
    options.AddPolicy("EmailVerificationPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // AI Code Review Policy: 3 requests per minute
    options.AddPolicy("CodeReviewPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value
                ?? context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Forgot Password Policy: 3 requests per 15 minutes
    options.AddPolicy("ForgotPasswordPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Reset Password Policy: 5 requests per 15 minutes
    options.AddPolicy("ResetPasswordPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// API Versioning Configuration
builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;

        options.ApiVersionReader =
            new UrlSegmentApiVersionReader();
    })
    .AddMvc()
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });

// Register Controllers
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger Configuration
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token here."
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});

// JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme =
        JwtBearerDefaults.AuthenticationScheme;

    options.DefaultChallengeScheme =
        JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    var jwtKey = builder.Configuration["Jwt:Key"]
        ?? throw new InvalidOperationException("JWT Key is missing.");

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],

        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey)),

        ClockSkew = TimeSpan.Zero
    };

    // Validate JWT TokenVersion against the database
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var studentIdValue = context.Principal?
                .FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var tokenVersionValue = context.Principal?
                .FindFirst("TokenVersion")?.Value;

            if (!int.TryParse(studentIdValue, out int studentId) ||
                !int.TryParse(tokenVersionValue, out int tokenVersion))
            {
                context.Fail("Invalid authentication token.");
                return;
            }

            var dbContext = context.HttpContext.RequestServices
                .GetRequiredService<AppDbContext>();

            var currentVersion = await dbContext.Students
                .AsNoTracking()
                .Where(s => s.StudentId == studentId)
                .Select(s => (int?)s.TokenVersion)
                .FirstOrDefaultAsync();

            if (currentVersion == null ||
                currentVersion.Value != tokenVersion)
            {
                context.Fail(
                    "Authentication token is no longer valid.");
            }
        }
    };
});

// SQL Server Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// Build Application
var app = builder.Build();

// Serilog startup messages
Log.Information("CodeMentorAI Serilog application starting");

app.Logger.LogInformation(
    "CodeMentorAI application started successfully");

// Global Exception Handling
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

// HTTP Pipeline

// Swagger enabled in Development and Testing
if (app.Environment.IsDevelopment() ||
    app.Environment.IsEnvironment("Testing"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseHttpsRedirection();

app.UseSerilogRequestLogging();

app.UseRouting();

// Allow Angular frontend to access backend APIs
app.UseCors("AngularFrontend");

app.UseAuthentication();

// Rate limiting enabled in all environments
app.UseRateLimiter();

app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
