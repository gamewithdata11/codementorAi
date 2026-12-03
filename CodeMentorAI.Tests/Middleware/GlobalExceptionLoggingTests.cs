using CodeMentorAI.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CodeMentorAI.Tests.Middleware
{
    public class GlobalExceptionLoggingTests
    {
        [Fact]
        public async Task Middleware_ShouldLogError_WhenUnhandledExceptionOccurs()
        {
            // Arrange
            var loggerProvider = new TestLoggerProvider();

            var loggerFactory = LoggerFactory.Create(builder =>
            {
                builder.AddProvider(loggerProvider);
            });

            var logger = loggerFactory.CreateLogger<
                GlobalExceptionHandlingMiddleware>();

            RequestDelegate next = _ =>
                throw new InvalidOperationException("Test exception");

            var middleware = new GlobalExceptionHandlingMiddleware(
                next,
                logger);

            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();

            // Act
            await middleware.InvokeAsync(context);

            // Assert
            Assert.Contains(
                loggerProvider.Logs,
                log => log.Level == LogLevel.Error);

            Assert.Contains(
                loggerProvider.Logs,
                log => log.Message.Contains(
                    "Unhandled exception occurred"));
        }

        private class TestLoggerProvider : ILoggerProvider
        {
            public List<LogEntry> Logs { get; } = new();

            public ILogger CreateLogger(string categoryName)
            {
                return new TestLogger(Logs);
            }

            public void Dispose()
            {
            }
        }

        private class TestLogger : ILogger
        {
            private readonly List<LogEntry> _logs;

            public TestLogger(List<LogEntry> logs)
            {
                _logs = logs;
            }

            public IDisposable BeginScope<TState>(TState state)
                where TState : notnull
            {
                return NullScope.Instance;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                _logs.Add(new LogEntry
                {
                    Level = logLevel,
                    Message = formatter(state, exception),
                    Exception = exception
                });
            }
        }

        private class LogEntry
        {
            public LogLevel Level { get; set; }
            public string Message { get; set; } = string.Empty;
            public Exception? Exception { get; set; }
        }

        private class NullScope : IDisposable
        {
            public static NullScope Instance { get; } = new();

            public void Dispose()
            {
            }
        }
    }
}