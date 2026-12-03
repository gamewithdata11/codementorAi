using CodeMentorAI.DTOs;

namespace CodeMentorAI.Services
{
    public interface ICodeExecutionService
    {
        Task<CodeExecutionResponse> ExecuteCodeAsync(
            CodeExecutionRequest request);
    }
}
