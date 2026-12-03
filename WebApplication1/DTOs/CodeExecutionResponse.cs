namespace CodeMentorAI.DTOs
{
    public class CodeExecutionResponse
    {
        public string Status { get; set; } = string.Empty;

        public string Output { get; set; } = string.Empty;

        public string Error { get; set; } = string.Empty;

        public string? CompilationOutput { get; set; }

        public double? ExecutionTime { get; set; }

        public double? MemoryUsed { get; set; }
    }
}