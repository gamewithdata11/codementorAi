
using CodeMentorAI.DTOs;

namespace CodeMentorAI.Services
{
    public interface ICodeReviewService
    {
        Task<CodeReviewResult> ReviewCodeAsync(
            string code,
            string language,
            string? topic,
            CancellationToken cancellationToken = default
        );
    }
}
