using Microsoft.AspNetCore.Http.Features;
using System.Text.Json;
using CodeMentorAI.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CodeMentorAI.Tests.Middleware
{
    public class GlobalExceptionHandlingMiddlewareTests
    {
        [Fact]
        public async Task InvokeAsync_UnhandledException_Returns500ProblemDetails()
        {
            // Arrange
            var context = new DefaultHttpContext();
            context.Request.Path = "/api/test";
            context.Response.Body = new MemoryStream();

            RequestDelegate next = _ =>
                throw new InvalidOperationException(
                    "Sensitive internal information");

            var middleware = new GlobalExceptionHandlingMiddleware(
                next,
                NullLogger<GlobalExceptionHandlingMiddleware>.Instance);

            // Act
            await middleware.InvokeAsync(context);

            // Assert
            Assert.Equal(
                StatusCodes.Status500InternalServerError,
                context.Response.StatusCode);

            Assert.StartsWith(
                "application/problem+json",
                context.Response.ContentType);

            context.Response.Body.Position = 0;

            var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
                context.Response.Body,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            Assert.NotNull(problem);
            Assert.Equal(500, problem.Status);

            Assert.Equal(
                "An unexpected server error occurred.",
                problem.Title);

            Assert.Equal(
                "Please try again later.",
                problem.Detail);

            Assert.DoesNotContain(
                "Sensitive internal information",
                problem.Detail!);

            Assert.True(
                problem.Extensions.ContainsKey("traceId"));
        }

        [Fact]
        public async Task InvokeAsync_ClientCancelsRequest_DoesNotReturn500()
        {
            // Arrange
            using var cancellationSource = new CancellationTokenSource();
            cancellationSource.Cancel();

            var context = new DefaultHttpContext
            {
                RequestAborted = cancellationSource.Token
            };

            context.Response.Body = new MemoryStream();

            RequestDelegate next = _ =>
                throw new OperationCanceledException();

            var middleware = new GlobalExceptionHandlingMiddleware(
                next,
                NullLogger<GlobalExceptionHandlingMiddleware>.Instance);

            // Act
            await middleware.InvokeAsync(context);

            // Assert
            Assert.Equal(
                StatusCodes.Status200OK,
                context.Response.StatusCode);

            Assert.Equal(0, context.Response.Body.Length);
        }


        [Fact]
        public async Task InvokeAsync_ResponseAlreadyStarted_RethrowsException()
        {
            // Arrange
            var context = new DefaultHttpContext();

            context.Features.Set<IHttpResponseFeature>(
                new StartedResponseFeature());

            RequestDelegate next = _ =>
                throw new InvalidOperationException("Test exception");

            var middleware = new GlobalExceptionHandlingMiddleware(
                next,
                NullLogger<GlobalExceptionHandlingMiddleware>.Instance);

            // Act and Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => middleware.InvokeAsync(context));
        }

        private sealed class StartedResponseFeature : IHttpResponseFeature
        {
            public int StatusCode { get; set; } = 200;

            public string? ReasonPhrase { get; set; }

            public IHeaderDictionary Headers { get; set; }
                = new HeaderDictionary();

            public Stream Body { get; set; } = Stream.Null;

            public bool HasStarted => true;

            public void OnStarting(Func<object, Task> callback, object state)
            {
            }

            public void OnCompleted(Func<object, Task> callback, object state)
            {
            }
        }
        [Fact]
        public async Task InvokeAsync_OperationCanceledWithoutRequestCancellation_Returns500()
        {
            // Arrange
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();

            RequestDelegate next = _ =>
                throw new OperationCanceledException("Unexpected cancellation");

            var middleware = new GlobalExceptionHandlingMiddleware(
                next,
                NullLogger<GlobalExceptionHandlingMiddleware>.Instance);

            // Act
            await middleware.InvokeAsync(context);

            // Assert
            Assert.Equal(
                StatusCodes.Status500InternalServerError,
                context.Response.StatusCode);

            Assert.StartsWith(
                "application/problem+json",
                context.Response.ContentType);
        }
    }
}
