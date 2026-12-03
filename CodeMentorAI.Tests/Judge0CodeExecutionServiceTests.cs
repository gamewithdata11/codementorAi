
using System.Net;
using System.Text;
using Moq;
using Moq.Protected;
using CodeMentorAI.DTOs;
using CodeMentorAI.Services;
using Xunit;

namespace CodeMentorAI.Tests;

public class Judge0CodeExecutionServiceTests
{
    private static HttpClient CreateClient(
        Mock<HttpMessageHandler> handler)
    {
        return new HttpClient(handler.Object)
        {
            BaseAddress = new Uri("https://example.test/")
        };
    }

    private static HttpResponseMessage JsonResponse(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json")
        };
    }

    private static Mock<HttpMessageHandler> CreateSuccessfulHandler(
        string languageJson,
        string output = "Hello")
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())

            // Get available languages
            .ReturnsAsync(JsonResponse(languageJson))

            // Submit code
            .ReturnsAsync(JsonResponse(
                """{"token":"test-token"}"""))

            // Get execution result
            .ReturnsAsync(JsonResponse(
                $$"""
                {
                    "status":{"description":"Accepted"},
                    "stdout":{{System.Text.Json.JsonSerializer.Serialize(output)}},
                    "stderr":null,
                    "compile_output":null,
                    "time":0.01,
                    "memory":1234
                }
                """));

        return handler;
    }

    [Fact]
    public async Task PythonCode_ReturnsSuccessfulOutput()
    {
        var handler = CreateSuccessfulHandler(
            """[{"id":71,"name":"Python (3.8.1)"}]""",
            "2\n");

        var service = new Judge0CodeExecutionService(
            CreateClient(handler));

        var result = await service.ExecuteCodeAsync(
            new CodeExecutionRequest
            {
                Language = "python",
                Code = "print(1 + 1)",
                Input = ""
            });

        Assert.Equal("Accepted", result.Status);
        Assert.Equal("2\n", result.Output);
        Assert.Equal("", result.Error);
        Assert.Equal(0.01, result.ExecutionTime);
        Assert.Equal(1234, result.MemoryUsed);
    }

    [Theory]
    [InlineData("c#", "C# (Mono 6.12.0)", 50)]
    [InlineData("java", "Java (OpenJDK 17.0.6)", 62)]
    public async Task CSharpOrJava_ReturnsExecutionResult(
        string language,
        string languageName,
        int languageId)
    {
        var handler = CreateSuccessfulHandler(
            $"[{{\"id\":{languageId},\"name\":\"{languageName}\"}}]");

        var service = new Judge0CodeExecutionService(
            CreateClient(handler));

        var result = await service.ExecuteCodeAsync(
            new CodeExecutionRequest
            {
                Language = language,
                Code = "Hello",
                Input = ""
            });

        Assert.Equal("Accepted", result.Status);
        Assert.Equal("Hello", result.Output);
        Assert.Equal(0.01, result.ExecutionTime);
        Assert.Equal(1234, result.MemoryUsed);
    }

    [Fact]
    public async Task UnsupportedLanguage_ThrowsInvalidOperationException()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":"Python 3"}]"""));

        var service = new Judge0CodeExecutionService(
            CreateClient(handler));

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ExecuteCodeAsync(
                    new CodeExecutionRequest
                    {
                        Language = "ruby",
                        Code = "puts 'Hello'",
                        Input = ""
                    }));

        Assert.Equal(
            "Unsupported language or language unavailable in Judge0.",
            exception.Message);
    }

    [Fact]
    public async Task Judge0Unavailable_ThrowsHttpRequestException()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(
                HttpStatusCode.ServiceUnavailable));

        var service = new Judge0CodeExecutionService(
            CreateClient(handler));

        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.ExecuteCodeAsync(
                new CodeExecutionRequest
                {
                    Language = "python",
                    Code = "print(1 + 1)",
                    Input = ""
                }));
    }

    [Fact]
    public async Task MissingSubmissionToken_ThrowsInvalidOperationException()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())

            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":"Python 3"}]"""))

            .ReturnsAsync(JsonResponse(
                """{"message":"Submission failed"}"""));

        var service = new Judge0CodeExecutionService(
            CreateClient(handler));

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ExecuteCodeAsync(
                    new CodeExecutionRequest
                    {
                        Language = "python",
                        Code = "print(1 + 1)",
                        Input = ""
                    }));

        Assert.Equal(
            "Judge0 did not return a submission token.",
            exception.Message);
    }

    [Fact]
    public async Task EmptyLanguage_ThrowsArgumentException()
    {
        var service = new Judge0CodeExecutionService(
            new HttpClient());

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.ExecuteCodeAsync(
                new CodeExecutionRequest
                {
                    Language = "",
                    Code = "print(1)",
                    Input = ""
                }));
    }

    [Fact]
    public async Task EmptyCode_ThrowsArgumentException()
    {
        var service = new Judge0CodeExecutionService(
            new HttpClient());

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.ExecuteCodeAsync(
                new CodeExecutionRequest
                {
                    Language = "python",
                    Code = "",
                    Input = ""
                }));
    }

    [Fact]
    public async Task NullRequest_ThrowsArgumentNullException()
    {
        var service = new Judge0CodeExecutionService(
            new HttpClient());

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => service.ExecuteCodeAsync(null!));
    }

    [Fact]
    public async Task NullLanguageList_ThrowsInvalidOperationException()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(JsonResponse("null"));

        var service = new Judge0CodeExecutionService(CreateClient(handler));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ExecuteCodeAsync(new CodeExecutionRequest
            {
                Language = "python",
                Code = "print(1)"
            }));

        Assert.Equal(
            "Unable to retrieve Judge0 languages.",
            exception.Message);
    }

    [Fact]
    public async Task PythonThreeLanguageName_ReturnsExecutionResult()
    {
        var handler = CreateSuccessfulHandler(
            """[{"id":71,"name":"Python 3.11.0"}]""");

        var service = new Judge0CodeExecutionService(CreateClient(handler));

        var result = await service.ExecuteCodeAsync(new CodeExecutionRequest
        {
            Language = " PYTHON ",
            Code = "print('Hello')"
        });

        Assert.Equal("Accepted", result.Status);
        Assert.Equal("Hello", result.Output);
    }

    [Theory]
    [InlineData("""{"token":123}""")]
    [InlineData("""{"token":""}""")]
    [InlineData("""{"token":null}""")]
    public async Task InvalidSubmissionToken_ThrowsInvalidOperationException(
        string tokenJson)
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":"Python 3"}]"""))
            .ReturnsAsync(JsonResponse(tokenJson));

        var service = new Judge0CodeExecutionService(CreateClient(handler));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ExecuteCodeAsync(new CodeExecutionRequest
            {
                Language = "python",
                Code = "print(1)"
            }));
    }

    [Fact]
    public async Task QueuedAndProcessingSubmission_ContinuesPolling()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())

            // Language list
            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":"Python 3"}]"""))

            // Submission token
            .ReturnsAsync(JsonResponse(
                """{"token":"test-token"}"""))

            // First polling response
            .ReturnsAsync(JsonResponse(
                """{"status":{"description":"In Queue"}}"""))

            // Second polling response
            .ReturnsAsync(JsonResponse(
                """{"status":{"description":"Processing"}}"""))

            // Final response
            .ReturnsAsync(JsonResponse(
                """{"status":{"description":"Accepted"},"stdout":"Done"}"""));

        var service = new Judge0CodeExecutionService(CreateClient(handler));

        var result = await service.ExecuteCodeAsync(new CodeExecutionRequest
        {
            Language = "python",
            Code = "print('Done')"
        });

        Assert.Equal("Accepted", result.Status);
        Assert.Equal("Done", result.Output);

        handler.Protected().Verify(
            "SendAsync",
            Times.Exactly(5),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task MissingOutputFields_ReturnsEmptyValuesAndNullMetrics()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":"Python 3"}]"""))
            .ReturnsAsync(JsonResponse(
                """{"token":"test-token"}"""))
            .ReturnsAsync(JsonResponse(
                """{"status":{"description":"Accepted"}}"""));

        var service = new Judge0CodeExecutionService(CreateClient(handler));

        var result = await service.ExecuteCodeAsync(new CodeExecutionRequest
        {
            Language = "python",
            Code = "print(1)"
        });

        Assert.Equal("Accepted", result.Status);
        Assert.Equal("", result.Output);
        Assert.Equal("", result.Error);
        Assert.Equal("", result.CompilationOutput);
        Assert.Null(result.ExecutionTime);
        Assert.Null(result.MemoryUsed);
    }

    [Fact]
    public async Task NonStringOutputFields_ReturnEmptyValues()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":"Python 3"}]"""))
            .ReturnsAsync(JsonResponse(
                """{"token":"test-token"}"""))
            .ReturnsAsync(JsonResponse(
                """
                {
                    "status":{"description":"Accepted"},
                    "stdout":123,
                    "stderr":false,
                    "compile_output":{}
                }
                """));

        var service = new Judge0CodeExecutionService(CreateClient(handler));

        var result = await service.ExecuteCodeAsync(new CodeExecutionRequest
        {
            Language = "python",
            Code = "print(1)"
        });

        Assert.Equal("", result.Output);
        Assert.Equal("", result.Error);
        Assert.Equal("", result.CompilationOutput);
    }

    [Fact]
    public async Task NonNumericMetrics_ReturnNullValues()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":"Python 3"}]"""))
            .ReturnsAsync(JsonResponse(
                """{"token":"test-token"}"""))
            .ReturnsAsync(JsonResponse(
                """
                {
                    "status":{"description":"Accepted"},
                    "time":"fast",
                    "memory":false
                }
                """));

        var service = new Judge0CodeExecutionService(CreateClient(handler));

        var result = await service.ExecuteCodeAsync(new CodeExecutionRequest
        {
            Language = "python",
            Code = "print(1)"
        });

        Assert.Null(result.ExecutionTime);
        Assert.Null(result.MemoryUsed);
    }

    [Fact]
    public async Task InvalidPollingResult_ThrowsInvalidOperationException()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":"Python 3"}]"""))
            .ReturnsAsync(JsonResponse(
                """{"token":"test-token"}"""))
            .ReturnsAsync(JsonResponse("""[]"""));

        var service = new Judge0CodeExecutionService(CreateClient(handler));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ExecuteCodeAsync(new CodeExecutionRequest
            {
                Language = "python",
                Code = "print(1)"
            }));

        Assert.Equal(
            "Judge0 returned an invalid execution result.",
            exception.Message);
    }

    [Fact]
    public async Task SubmissionHttpError_ThrowsHttpRequestException()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":"Python 3"}]"""))
            .ReturnsAsync(new HttpResponseMessage(
                HttpStatusCode.BadRequest));

        var service = new Judge0CodeExecutionService(CreateClient(handler));

        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.ExecuteCodeAsync(new CodeExecutionRequest
            {
                Language = "python",
                Code = "print(1)"
            }));
    }
    [Fact]
    public async Task NullLanguageName_ThrowsUnsupportedLanguageException()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":null}]"""));

        var service = new Judge0CodeExecutionService(
            CreateClient(handler));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ExecuteCodeAsync(new CodeExecutionRequest
            {
                Language = "python",
                Code = "print(1)"
            }));

        Assert.Equal(
            "Unsupported language or language unavailable in Judge0.",
            exception.Message);
    }
    [Fact]
    public async Task PollResult_MissingStatusProperty_ThrowsKeyNotFoundException()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":"Python 3"}]"""))
            .ReturnsAsync(JsonResponse(
                """{"token":"test-token"}"""))
            .ReturnsAsync(JsonResponse(
                """{"stdout":"Hello","stderr":null}"""));

        var service = new Judge0CodeExecutionService(
            CreateClient(handler));

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.ExecuteCodeAsync(new CodeExecutionRequest
            {
                Language = "python",
                Code = "print('Hello')"
            }));
    }
    [Fact]
    public async Task PythonParenthesisLanguageName_ReturnsExecutionResult()
    {
        var handler = CreateSuccessfulHandler(
            """[{"id":71,"name":"Python (3.12.0)"}]""",
            "Hello");

        var service = new Judge0CodeExecutionService(
            CreateClient(handler));

        var result = await service.ExecuteCodeAsync(
            new CodeExecutionRequest
            {
                Language = "python",
                Code = "print('Hello')"
            });

        Assert.Equal("Accepted", result.Status);
        Assert.Equal("Hello", result.Output);
    }
    [Fact]
    public async Task PollingTimeout_ReturnsProcessingResponse()
    {
        var handler = new Mock<HttpMessageHandler>();
        int callCount = 0;

        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync((HttpRequestMessage request, CancellationToken token) =>
            {
                callCount++;

                if (callCount == 1)
                {
                    return JsonResponse(
                        """[{"id":71,"name":"Python 3"}]""");
                }

                if (callCount == 2)
                {
                    return JsonResponse(
                        """{"token":"test-token"}""");
                }

                return JsonResponse(
                    """{"status":{"description":"In Queue"}}""");
            });

        var service = new Judge0CodeExecutionService(
            CreateClient(handler));

        var result = await service.ExecuteCodeAsync(
            new CodeExecutionRequest
            {
                Language = "python",
                Code = "print('Hello')"
            });

        Assert.Equal("Processing", result.Status);
        Assert.Equal("", result.Output);
        Assert.Equal(
            "Execution is taking longer than expected. Please try again.",
            result.Error);
    }
    [Fact]
    public async Task NullStatusDescription_ReturnsUnknownStatus()
    {
        var handler = new Mock<HttpMessageHandler>();

        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(JsonResponse(
                """[{"id":71,"name":"Python 3"}]"""))
            .ReturnsAsync(JsonResponse(
                """{"token":"test-token"}"""))
            .ReturnsAsync(JsonResponse(
                """{"status":{"description":null}}"""));

        var service = new Judge0CodeExecutionService(
            CreateClient(handler));

        var result = await service.ExecuteCodeAsync(
            new CodeExecutionRequest
            {
                Language = "python",
                Code = "print(1)"
            });

        Assert.Equal("Unknown", result.Status);
    }
}
