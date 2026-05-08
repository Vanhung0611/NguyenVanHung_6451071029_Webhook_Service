using PAge_API.Models;

namespace PAge_API.Services
{
    public interface IAiAnalyzerService
    {
        Task<AiAnalysisResult> AnalyzeAsync(string content);
    }
}