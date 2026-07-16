using System.Text.Json;
using SmartRecruit.Web.DTOs;

namespace SmartRecruit.Web.Services;

public class PythonAiServiceClient : IPythonAiServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PythonAiServiceClient> _logger;

    public PythonAiServiceClient(HttpClient httpClient, ILogger<PythonAiServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<AiAnalysisResponseDto> AnalyzeAsync(
        string jobDescription,
        IFormFile cvFile,
        CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();

        // Field "job_description" — phải khớp tên field FastAPI đang đợi (Form(...))
        content.Add(new StringContent(jobDescription), "job_description");

        // Field "cv_file" — phải khớp tên field FastAPI đang đợi (File(...))
        using var fileStream = cvFile.OpenReadStream();
        using var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(cvFile.ContentType);
        content.Add(fileContent, "cv_file", cvFile.FileName);

        _logger.LogInformation("Đang gửi CV '{FileName}' sang Python AI Service...", cvFile.FileName);

        var response = await _httpClient.PostAsync("/analyze", content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Python AI Service trả lỗi {StatusCode}: {Body}", response.StatusCode, errorBody);
            throw new HttpRequestException($"Python AI Service lỗi: {response.StatusCode} - {errorBody}");
        }

        var jsonResponse = await response.Content.ReadAsStringAsync(cancellationToken);

        var result = JsonSerializer.Deserialize<AiAnalysisResponseDto>(jsonResponse, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        return result ?? throw new InvalidOperationException("Không thể deserialize phản hồi từ Python AI Service");
    }
}