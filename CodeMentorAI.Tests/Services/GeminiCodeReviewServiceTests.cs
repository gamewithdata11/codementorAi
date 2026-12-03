
using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using CodeMentorAI.Services;
using CodeMentorAI.DTOs;
using Xunit;

namespace CodeMentorAI.Tests.Services
{
    public class GeminiCodeReviewServiceTests
    {
        private static IConfiguration CreateConfiguration(
            string? apiKey = "test-api-key",
            string? model = "gemini-test-model")
        {
            var settings = new Dictionary<string, string?>();

            if (apiKey != null)
                settings["Gemini:ApiKey"] = apiKey;

            if (model != null)
                settings["Gemini:Model"] = model;

            return new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();
        }

        private static HttpResponseMessage CreateResponse(
            HttpStatusCode status,
            string body)
        {
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(
                    body,
                    Encoding.UTF8,
                    "application/json")
            };
        }

        private static string GeminiResponse(
            string reviewJson)
        {
            return $$"""
            {
                "candidates": [
                    {
                        "content": {
                            "parts": [
                                {
                                    "text": {{System.Text.Json.JsonSerializer.Serialize(reviewJson)}}
                                }
                            ]
                        }
                    }
                ]
            }
            """;
        }

        private static string ValidReviewJson(int score = 85)
        {
            return $$"""
            {
                "score": {{score}},
                "feedback": "Good code",
                "strengths": "Readable code",
                "improvements": "Improve efficiency",
                "correctedCode": "Console.WriteLine(\"Hello\");",
                "correctionExplanation": "Improved readability"
            }
            """;
        }

        private static GeminiCodeReviewService CreateService(
            HttpMessageHandler handler,
            IConfiguration? configuration = null)
        {
            var client = new HttpClient(handler);

            return new GeminiCodeReviewService(
                client,
                configuration ?? CreateConfiguration());
        }

        private sealed class FakeHttpMessageHandler : HttpMessageHandler
        {
            private readonly Queue<HttpResponseMessage> _responses;

            public int RequestCount { get; private set; }

            public string? LastRequestUri { get; private set; }

            public string? LastApiKey { get; private set; }

            public string? LastRequestBody { get; private set; }

            public FakeHttpMessageHandler(
                params HttpResponseMessage[] responses)
            {
                _responses = new Queue<HttpResponseMessage>(responses);
            }

            protected override async Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                RequestCount++;

                LastRequestUri = request.RequestUri?.ToString();

                LastApiKey = request.Headers
                    .GetValues("x-goog-api-key")
                    .FirstOrDefault();

                LastRequestBody = request.Content == null
                    ? null
                    : await request.Content.ReadAsStringAsync(
                        cancellationToken);

                if (_responses.Count == 0)
                    throw new InvalidOperationException(
                        "No fake HTTP response configured.");

                return _responses.Dequeue();
            }
        }

        [Fact]
        public async Task ReviewCodeAsync_ValidResponse_ReturnsReview()
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.OK,
                    GeminiResponse(ValidReviewJson())));

            var service = CreateService(handler);

            var result = await service.ReviewCodeAsync(
                "Console.WriteLine(\"Hello\");",
                "C#",
                "Basics");

            Assert.Equal(85, result.Score);
            Assert.Equal("Good code", result.Feedback);
            Assert.Equal("Readable code", result.Strengths);
            Assert.Equal("Improve efficiency", result.Improvements);
            Assert.NotEmpty(result.CorrectedCode);
            Assert.NotEmpty(result.CorrectionExplanation);

            Assert.Equal(1, handler.RequestCount);
            Assert.Equal("test-api-key", handler.LastApiKey);
            Assert.Contains("gemini-test-model", handler.LastRequestUri);
            Assert.Contains("C#", handler.LastRequestBody);
            Assert.Contains("Basics", handler.LastRequestBody);
        }

        [Theory]
        [InlineData(null, "test-model")]
        [InlineData("", "test-model")]
        [InlineData("test-key", null)]
        [InlineData("test-key", "")]
        public async Task ReviewCodeAsync_MissingConfiguration_ThrowsException(
            string? apiKey,
            string? model)
        {
            var handler = new FakeHttpMessageHandler();

            var service = CreateService(
                handler,
                CreateConfiguration(apiKey, model));

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReviewCodeAsync(
                    "print('Hello')",
                    "Python",
                    null));

            Assert.Equal(0, handler.RequestCount);
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest)]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.Forbidden)]
        public async Task ReviewCodeAsync_NonRetryableError_ThrowsHttpException(
            HttpStatusCode status)
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(status, "API error"));

            var service = CreateService(handler);

            var exception = await Assert.ThrowsAsync<HttpRequestException>(
                () => service.ReviewCodeAsync(
                    "print('Hello')",
                    "Python",
                    null));

            Assert.Contains(
                ((int)status).ToString(),
                exception.Message);

            Assert.Equal(1, handler.RequestCount);
        }

        [Fact]
        public async Task ReviewCodeAsync_ServerErrorThenSuccess_Retries()
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.InternalServerError,
                    "Temporary error"),
                CreateResponse(
                    HttpStatusCode.OK,
                    GeminiResponse(ValidReviewJson())));

            var service = CreateService(handler);

            var result = await service.ReviewCodeAsync(
                "print('Hello')",
                "Python",
                null);

            Assert.Equal(85, result.Score);
            Assert.Equal(2, handler.RequestCount);
        }

        [Fact]
        public async Task ReviewCodeAsync_RateLimitThenSuccess_Retries()
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    (HttpStatusCode)429,
                    "Rate limited"),
                CreateResponse(
                    HttpStatusCode.OK,
                    GeminiResponse(ValidReviewJson())));

            var service = CreateService(handler);

            var result = await service.ReviewCodeAsync(
                "print('Hello')",
                "Python",
                null);

            Assert.Equal(85, result.Score);
            Assert.Equal(2, handler.RequestCount);
        }

        [Fact]
        public async Task ReviewCodeAsync_ThreeServerErrors_ThrowsException()
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.InternalServerError, "Error 1"),
                CreateResponse(
                    HttpStatusCode.InternalServerError, "Error 2"),
                CreateResponse(
                    HttpStatusCode.InternalServerError, "Error 3"));

            var service = CreateService(handler);

            var exception = await Assert.ThrowsAsync<HttpRequestException>(
                () => service.ReviewCodeAsync(
                    "print('Hello')",
                    "Python",
                    null));

            Assert.Contains("500", exception.Message);
            Assert.Equal(3, handler.RequestCount);
        }

        [Fact]
        public async Task ReviewCodeAsync_NoCandidates_ThrowsException()
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.OK,
                    """{"candidates": []}"""));

            var service = CreateService(handler);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReviewCodeAsync("code", "C#", null));

            Assert.Contains("did not return a review", exception.Message);
        }

        [Fact]
        public async Task ReviewCodeAsync_MissingCandidates_ThrowsException()
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.OK,
                    """{"other": "value"}"""));

            var service = CreateService(handler);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReviewCodeAsync("code", "C#", null));
        }

        [Fact]
        public async Task ReviewCodeAsync_MissingContent_ThrowsException()
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.OK,
                    """{"candidates": [{}]}"""));

            var service = CreateService(handler);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReviewCodeAsync("code", "C#", null));

            Assert.Contains("no review content", exception.Message);
        }

        [Fact]
        public async Task ReviewCodeAsync_MissingParts_ThrowsException()
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.OK,
                    """{"candidates":[{"content":{}}]}"""));

            var service = CreateService(handler);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReviewCodeAsync("code", "C#", null));
        }

        [Fact]
        public async Task ReviewCodeAsync_EmptyText_ThrowsException()
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.OK,
                    GeminiResponse("")));

            var service = CreateService(handler);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReviewCodeAsync("code", "C#", null));

            Assert.Contains("empty response", exception.Message);
        }

        [Fact]
        public async Task ReviewCodeAsync_InvalidJson_ThrowsException()
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.OK,
                    GeminiResponse("{invalid json")));

            var service = CreateService(handler);

            await Assert.ThrowsAsync<System.Text.Json.JsonException>(
                () => service.ReviewCodeAsync("code", "C#", null));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(101)]
        public async Task ReviewCodeAsync_InvalidScore_ThrowsException(int score)
        {
            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.OK,
                    GeminiResponse(ValidReviewJson(score))));

            var service = CreateService(handler);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReviewCodeAsync("code", "C#", null));
        }

        [Fact]
        public async Task ReviewCodeAsync_MissingFeedback_ThrowsException()
        {
            const string invalidReview = """
            {
                "score": 80,
                "feedback": "",
                "strengths": "Good",
                "improvements": "Improve",
                "correctedCode": "code",
                "correctionExplanation": "Explanation"
            }
            """;

            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.OK,
                    GeminiResponse(invalidReview)));

            var service = CreateService(handler);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReviewCodeAsync("code", "C#", null));
        }

        [Fact]
        public async Task ReviewCodeAsync_NetworkException_PropagatesException()
        {
            var handler = new ThrowingHttpMessageHandler();

            var service = CreateService(handler);

            await Assert.ThrowsAsync<HttpRequestException>(
                () => service.ReviewCodeAsync("code", "C#", null));
        }

        private sealed class ThrowingHttpMessageHandler : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                throw new HttpRequestException("Network failure");
            }
        }
        // TEST: Missing required review fields
        [Theory]
        [InlineData("strengths")]
        [InlineData("improvements")]
        [InlineData("correctedCode")]
        [InlineData("correctionExplanation")]
        public async Task ReviewCodeAsync_MissingRequiredField_ThrowsException(
            string missingField)
        {
            var review = new Dictionary<string, object>
            {
                ["score"] = 80,
                ["feedback"] = "Good code",
                ["strengths"] = "Good",
                ["improvements"] = "Improve",
                ["correctedCode"] = "code",
                ["correctionExplanation"] = "Explanation"
            };

            review[missingField] = "";

            string invalidReview =
                System.Text.Json.JsonSerializer.Serialize(review);

            var handler = new FakeHttpMessageHandler(
                CreateResponse(
                    HttpStatusCode.OK,
                    GeminiResponse(invalidReview)));

            var service = CreateService(handler);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReviewCodeAsync("code", "C#", null));
        }
    }
}
