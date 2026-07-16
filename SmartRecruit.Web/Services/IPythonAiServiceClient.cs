using SmartRecruit.Web.DTOs;

namespace SmartRecruit.Web.Services;

public interface IPythonAiServiceClient
{
    Task<AiAnalysisResponseDto> AnalyzeAsync(string jobDescription, IFormFile cvFile, CancellationToken cancellationToken = default);
}