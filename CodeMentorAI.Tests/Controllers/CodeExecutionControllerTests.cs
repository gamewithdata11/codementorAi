
using CodeMentorAI.Controllers;
using CodeMentorAI.DTOs;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CodeMentorAI.Tests.Controllers
{
    public class CodeExecutionControllerTests
    {
        private readonly Mock<ICodeExecutionService> _mockService;
        private readonly CodeExecutionController _controller;

        public CodeExecutionControllerTests()
        {
            _mockService = new Mock<ICodeExecutionService>();

            _controller = new CodeExecutionController(
                _mockService.Object,
                NullLogger<CodeExecutionController>.Instance);
        }

        private static CodeExecutionRequest CreateRequest(
            string code = "Console.WriteLine(\"Hello\");",
            string language = "C#")
        {
            return new CodeExecutionRequest
            {
                Code = code,
                Language = language
            };
        }

        [Fact]
        public async Task RunCode_ReturnsOk_WhenExecutionSucceeds()
        {
            var request = CreateRequest();

            var response = new CodeExecutionResponse
            {
                Status = "Accepted",
                Output = "Hello"
            };

            _mockService
                .Setup(s => s.ExecuteCodeAsync(request))
                .ReturnsAsync(response);

            var result = await _controller.RunCode(request);

            var okResult = Assert.IsType<OkObjectResult>(result);

            Assert.Same(response, okResult.Value);

            _mockService.Verify(
                s => s.ExecuteCodeAsync(request),
                Times.Once);
        }

        [Fact]
        public async Task RunCode_ReturnsBadRequest_WhenCodeIsEmpty()
        {
            var request = CreateRequest(code: " ");

            var result = await _controller.RunCode(request);

            Assert.IsType<BadRequestObjectResult>(result);

            _mockService.Verify(
                s => s.ExecuteCodeAsync(It.IsAny<CodeExecutionRequest>()),
                Times.Never);
        }

        [Theory]
        [InlineData("C++")]
        [InlineData("JavaScript")]
        [InlineData("Ruby")]
        [InlineData("")]
        public async Task RunCode_ReturnsBadRequest_WhenLanguageIsUnsupported(
            string language)
        {
            var request = CreateRequest(language: language);

            var result = await _controller.RunCode(request);

            Assert.IsType<BadRequestObjectResult>(result);

            _mockService.Verify(
                s => s.ExecuteCodeAsync(It.IsAny<CodeExecutionRequest>()),
                Times.Never);
        }

        [Theory]
        [InlineData("C#")]
        [InlineData("Python")]
        [InlineData("Java")]
        public async Task RunCode_ReturnsOk_ForSupportedLanguages(
            string language)
        {
            var request = CreateRequest(language: language);

            _mockService
                .Setup(s => s.ExecuteCodeAsync(request))
                .ReturnsAsync(new CodeExecutionResponse
                {
                    Status = "Accepted",
                    Output = "Success"
                });

            var result = await _controller.RunCode(request);

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task RunCode_ReturnsBadGateway_WhenJudge0RequestFails()
        {
            var request = CreateRequest();

            _mockService
                .Setup(s => s.ExecuteCodeAsync(request))
                .ThrowsAsync(new HttpRequestException("Judge0 unavailable"));

            var result = await _controller.RunCode(request);

            var statusResult = Assert.IsType<ObjectResult>(result);

            Assert.Equal(502, statusResult.StatusCode);
        }

        [Fact]
        public async Task RunCode_ReturnsGatewayTimeout_WhenExecutionTimesOut()
        {
            var request = CreateRequest();

            _mockService
                .Setup(s => s.ExecuteCodeAsync(request))
                .ThrowsAsync(new TaskCanceledException("Execution timeout"));

            var result = await _controller.RunCode(request);

            var statusResult = Assert.IsType<ObjectResult>(result);

            Assert.Equal(504, statusResult.StatusCode);
        }

        [Fact]
        public async Task RunCode_ReturnsInternalServerError_WhenUnexpectedExceptionOccurs()
        {
            var request = CreateRequest();

            _mockService
                .Setup(s => s.ExecuteCodeAsync(request))
                .ThrowsAsync(new InvalidOperationException("Unexpected error"));

            var result = await _controller.RunCode(request);

            var statusResult = Assert.IsType<ObjectResult>(result);

            Assert.Equal(500, statusResult.StatusCode);
        }
    }
}
