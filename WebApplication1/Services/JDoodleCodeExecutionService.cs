
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using CodeMentorAI.DTOs;

namespace CodeMentorAI.Services
{
    public class JDoodleCodeExecutionService : ICodeExecutionService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public JDoodleCodeExecutionService(
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<CodeExecutionResponse> ExecuteCodeAsync(
            CodeExecutionRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.Language))
                throw new ArgumentException("Programming language is required.");

            if (string.IsNullOrWhiteSpace(request.Code))
                throw new ArgumentException("Source code is required.");

            string clientId =
                _configuration["JDoodle:ClientId"]
                ?? throw new InvalidOperationException(
                    "JDoodle Client ID is missing.");

            string clientSecret =
                _configuration["JDoodle:ClientSecret"]
                ?? throw new InvalidOperationException(
                    "JDoodle Client Secret is missing.");

            string language = request.Language.Trim().ToLowerInvariant();

            string jdoodleLanguage = language switch
            {
                "python" => "python3",
                "java" => "java",
                "c#" => "csharp",
                _ => throw new ArgumentException(
                    "Unsupported programming language.")
            };

            var payload = new
            {
                clientId,
                clientSecret,
                script = request.Code,
                stdin = request.Input ?? "",
                language = jdoodleLanguage,
                versionIndex = "0"
            };

            using var response = await _httpClient.PostAsJsonAsync(
                "execute", payload);

            response.EnsureSuccessStatusCode();

            using JsonDocument document =
                await JsonDocument.ParseAsync(
                    await response.Content.ReadAsStreamAsync());

            JsonElement result = document.RootElement;

            string output = GetString(result, "output");
            int statusCode = GetInt(result, "statusCode");

            return new CodeExecutionResponse
            {
                Status = statusCode == 200 ? "Completed" : "Error",
                Output = output,
                Error = statusCode == 200
                    ? ""
                    : output,
                CompilationOutput = "",
                ExecutionTime = GetDouble(result, "cpuTime"),
                MemoryUsed = GetDouble(result, "memory")
            };
        }

        private static string GetString(
            JsonElement element, string property)
        {
            if (element.TryGetProperty(property, out var value))
                return value.ToString();

            return "";
        }

        private static int GetInt(
            JsonElement element, string property)
        {
            if (element.TryGetProperty(property, out var value) &&
                int.TryParse(value.ToString(), out int number))
                return number;

            return 0;
        }

        private static double? GetDouble(
            JsonElement element, string property)
        {
            if (element.TryGetProperty(property, out var value) &&
                double.TryParse(
                    value.ToString(),
                    CultureInfo.InvariantCulture,
                    out double number))
                return number;

            return null;
        }
    }
}
