using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CodeMentorAI.DTOs;
using CodeMentorAI.Services;

namespace CodeMentorAI.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    [Authorize]
    public class CodeExecutionController : ControllerBase
    {
        private readonly ICodeExecutionService _executionService;
        private readonly ILogger<CodeExecutionController> _logger;

        public CodeExecutionController(
            ICodeExecutionService executionService,
            ILogger<CodeExecutionController> logger)
        {
            _executionService = executionService;
            _logger = logger;
        }

        [HttpPost("run")]
        public async Task<IActionResult> RunCode(
            [FromBody] CodeExecutionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return BadRequest(new
                {
                    message = "Please provide code to execute."
                });
            }

            var supportedLanguages = new[]
            {
                "C#", "Python", "Java"
            };

            if (!supportedLanguages.Contains(
                request.Language?.Trim(),
                StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    message = "Supported languages: C#, Python and Java."
                });
            }

            try
            {
                var result =
                    await _executionService.ExecuteCodeAsync(request);

                return Ok(result);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Judge0 API request failed.");

                return StatusCode(502, new
                {
                    message = "Code execution service is temporarily unavailable."
                });
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Judge0 execution timed out.");

                return StatusCode(504, new
                {
                    message = "Code execution timed out. Please try again."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Code execution failed.");

                return StatusCode(500, new
                {
                    message = "Unable to execute code."
                });
            }
        }
    }
}