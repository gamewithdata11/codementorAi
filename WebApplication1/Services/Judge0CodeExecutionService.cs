
using System.Net.Http.Json;
using System.Text.Json;
using CodeMentorAI.DTOs;

namespace CodeMentorAI.Services
{
    public class Judge0CodeExecutionService : ICodeExecutionService
    {
        private readonly HttpClient _httpClient;

        public Judge0CodeExecutionService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<CodeExecutionResponse> ExecuteCodeAsync(
            CodeExecutionRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (string.IsNullOrWhiteSpace(request.Language))
            {
                throw new ArgumentException(
                    "Programming language is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Code))
            {
                throw new ArgumentException(
                    "Source code is required.");
            }

            string language = request.Language.Trim().ToLowerInvariant();

            // Get available Judge0 languages
            var languages = await _httpClient.GetFromJsonAsync<JsonElement[]>(
                "languages");

            if (languages == null)
            {
                throw new InvalidOperationException(
                    "Unable to retrieve Judge0 languages.");
            }

            int? languageId = null;

            foreach (var item in languages)
            {
                string name = item.GetProperty("name").GetString() ?? "";
                int id = item.GetProperty("id").GetInt32();

                if (language == "c#" &&
                    name.StartsWith("C#", StringComparison.OrdinalIgnoreCase))
                {
                    languageId = id;
                    break;
                }

                if (language == "python" &&
                    (name.StartsWith("Python 3", StringComparison.OrdinalIgnoreCase) ||
                     name.StartsWith("Python (3", StringComparison.OrdinalIgnoreCase)))
                {
                    languageId = id;
                    break;
                }

                if (language == "java" &&
                    name.StartsWith("Java", StringComparison.OrdinalIgnoreCase))
                {
                    languageId = id;
                    break;
                }
            }

            if (languageId == null)
            {
                throw new InvalidOperationException(
                    "Unsupported language or language unavailable in Judge0.");
            }

            // Prepare code submission
            var submission = new
            {
                source_code = request.Code,
                language_id = languageId.Value,
                stdin = request.Input ?? ""
            };

            var submitResponse = await _httpClient.PostAsJsonAsync(
                "submissions?base64_encoded=false&wait=false",
                submission);

            submitResponse.EnsureSuccessStatusCode();

            var submitResult =
                await submitResponse.Content.ReadFromJsonAsync<JsonElement>();

            // Validate submission token
            if (!submitResult.TryGetProperty(
                    "token", out JsonElement tokenElement) ||
                tokenElement.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(tokenElement.GetString()))
            {
                throw new InvalidOperationException(
                    "Judge0 did not return a submission token.");
            }

            string token = tokenElement.GetString()!;

            // Poll execution result
            for (int attempt = 0; attempt < 30; attempt++)
            {
                await Task.Delay(1000);

                var result = await _httpClient.GetFromJsonAsync<JsonElement>(
                    $"submissions/{Uri.EscapeDataString(token)}?base64_encoded=false");

                if (result.ValueKind != JsonValueKind.Object)
                {
                    throw new InvalidOperationException(
                        "Judge0 returned an invalid execution result.");
                }

                string status = result.GetProperty("status")
                    .GetProperty("description").GetString() ?? "Unknown";

                if (status == "In Queue" || status == "Processing")
                {
                    continue;
                }

                return new CodeExecutionResponse
                {
                    Status = status,
                    Output = GetValue(result, "stdout"),
                    Error = GetValue(result, "stderr"),
                    CompilationOutput = GetValue(result, "compile_output"),
                    ExecutionTime = GetDoubleValue(result, "time"),
                    MemoryUsed = GetDoubleValue(result, "memory")
                };
            }

            return new CodeExecutionResponse
            {
                Status = "Processing",
                Output = "",
                Error = "Execution is taking longer than expected. Please try again."
            };
        }

        private static string GetValue(
            JsonElement element, string property)
        {
            if (element.TryGetProperty(property, out var value) &&
                value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? "";
            }

            return "";
        }

        private static double? GetDoubleValue(
            JsonElement element, string property)
        {
            if (element.TryGetProperty(property, out var value) &&
                value.ValueKind == JsonValueKind.Number &&
                value.TryGetDouble(out double number))
            {
                return number;
            }

            return null;
        }
    }
}
