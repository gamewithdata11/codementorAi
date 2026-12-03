
using CodeMentorAI.DTOs;
using System.Net.Http.Json;
using System.Text.Json;

namespace CodeMentorAI.Services
{
    public class GeminiCodeReviewService : ICodeReviewService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public GeminiCodeReviewService(
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<CodeReviewResult> ReviewCodeAsync(
            string code,
            string language,
            string? topic,
            CancellationToken cancellationToken = default)
        {
            // 1. Read Gemini configuration
            string? apiKey = _configuration["Gemini:ApiKey"];
            string? model = _configuration["Gemini:Model"];

            if (string.IsNullOrWhiteSpace(apiKey) ||
                string.IsNullOrWhiteSpace(model))
            {
                throw new InvalidOperationException(
                    "Gemini API configuration is missing.");
            }

            // 2. Prepare AI request
            var requestBody = new
            {
                systemInstruction = new
                {
                    parts = new[]
                    {
                        new
                        {
                            text = """
                            You are an expert programming instructor and code reviewer.

                            Analyze the student's submitted code carefully.

                            Review the code for:
                            1. Correctness
                            2. Logical errors
                            3. Syntax errors
                            4. Runtime errors
                            5. Readability
                            6. Efficiency
                            7. Coding best practices

                            Generate a score between 0 and 100.

                            Return ONLY valid JSON using this exact structure:

                            {
                              "score": 85,
                              "feedback": "Overall code review",
                              "strengths": "Good points in the submitted code",
                              "improvements": "Problems and areas that need improvement",
                              "correctedCode": "Complete corrected program as a string",
                              "correctionExplanation": "Explain the errors and how they were corrected"
                            }

                            Important instructions:
                            - Preserve the original programming language.
                            - Provide a complete corrected program, not just a small code fragment.
                            - Correct syntax, logical and runtime errors where possible.
                            - Do not unnecessarily change the student's approach.
                            - Explain each important correction in simple language.
                            - If the original code is already correct, return an improved version or the original code and explain that no major correction was necessary.
                            - Never invent errors that do not exist.
                            - All six JSON fields are required.
                            - Do not include Markdown code fences around the JSON response.
                            - Ensure the corrected code is syntactically valid for the selected programming language.
                            - Preserve correct indentation and quotation marks.
                            - Do not mix syntax from different programming languages.
                            - For Python, use valid Python 3 syntax.
                            - For C#, provide a complete compilable C# program.
                            - For Java, provide a complete compilable Java program.
                            - Check that all brackets, parentheses and quotation marks are properly closed.
                            """
                        }
                    }
                },

                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[]
                        {
                            new
                            {
                                text = $"""
                                Review the following programming submission.

                                Language: {language}
                                Topic: {topic ?? "General Programming"}

                                Code:
                                {code}
                                """
                            }
                        }
                    }
                },

                generationConfig = new
                {
                    responseMimeType = "application/json",
                    temperature = 0.2,
                    maxOutputTokens = 3000
                }
            };

            // 3. Gemini API endpoint
            string endpoint =
                $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";

            HttpResponseMessage? response = null;

            // 4. Retry temporary server errors
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    endpoint);

                request.Headers.Add("x-goog-api-key", apiKey);
                request.Content = JsonContent.Create(requestBody);

                response = await _httpClient.SendAsync(
                    request,
                    cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    break;
                }

                int statusCode = (int)response.StatusCode;

                bool shouldRetry =
                    (statusCode == 429 || statusCode >= 500)
                    && attempt < 3;

                if (!shouldRetry)
                {
                    response.Dispose();

                    throw new HttpRequestException(
                        $"Gemini API request failed with status code {statusCode}.");
                }

                response.Dispose();

                await Task.Delay(
                    TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                    cancellationToken);
            }

            // 5. Process Gemini response
            using var finalResponse = response!;

            using var responseStream =
                await finalResponse.Content.ReadAsStreamAsync(
                    cancellationToken);

            using var document =
                await JsonDocument.ParseAsync(
                    responseStream,
                    cancellationToken: cancellationToken);

            var root = document.RootElement;

            // 6. Check AI response
            if (!root.TryGetProperty(
                    "candidates", out var candidates) ||
                candidates.GetArrayLength() == 0)
            {
                throw new InvalidOperationException(
                    "Gemini did not return a review. The response may have been blocked.");
            }

            var candidate = candidates[0];

            if (!candidate.TryGetProperty(
                    "content", out var content) ||
                !content.TryGetProperty(
                    "parts", out var parts))
            {
                throw new InvalidOperationException(
                    "Gemini returned no review content.");
            }

            // 7. Extract generated text
            string reviewText = string.Join(
                "",
                parts.EnumerateArray()
                    .Where(p => p.TryGetProperty("text", out _))
                    .Select(p => p.GetProperty("text").GetString())
                    .Where(t => !string.IsNullOrWhiteSpace(t))
            );

            if (string.IsNullOrWhiteSpace(reviewText))
            {
                throw new InvalidOperationException(
                    "Gemini returned an empty response.");
            }

            // 8. Convert JSON into CodeReviewResult
            var result =
                JsonSerializer.Deserialize<CodeReviewResult>(
                    reviewText,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

            // 9. Validate AI review
            if (result == null ||
                result.Score < 0 ||
                result.Score > 100 ||
                string.IsNullOrWhiteSpace(result.Feedback) ||
                string.IsNullOrWhiteSpace(result.Strengths) ||
                string.IsNullOrWhiteSpace(result.Improvements) ||
                string.IsNullOrWhiteSpace(result.CorrectedCode) ||
                string.IsNullOrWhiteSpace(result.CorrectionExplanation))
            {
                throw new InvalidOperationException(
                    "Gemini returned an invalid code review.");
            }

            // 10. Return result
            return result;
        }
    }
}
