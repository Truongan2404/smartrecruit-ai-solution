using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartRecruit.Web.Data;
using SmartRecruit.Web.Data.Entities;
using SmartRecruit.Web.Hubs;

namespace SmartRecruit.Web.Services;

public class CandidateService : ICandidateService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IPythonAiServiceClient _pythonAiServiceClient;
    private readonly IHubContext<CandidateStatusHub> _hubContext;
    private readonly ILogger<CandidateService> _logger;

    public CandidateService(
        ApplicationDbContext dbContext,
        IPythonAiServiceClient pythonAiServiceClient,
        IHubContext<CandidateStatusHub> hubContext,
        ILogger<CandidateService> logger)
    {
        _dbContext = dbContext;
        _pythonAiServiceClient = pythonAiServiceClient;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task<int> ProcessCandidateAsync(
        int jobDescriptionId,
        string fullName,
        IFormFile cvFile,
        CancellationToken cancellationToken = default)
    {
        // Kiểm tra JobDescription có tồn tại không
        var jobDescription = await _dbContext.JobDescriptions
            .FirstOrDefaultAsync(j => j.Id == jobDescriptionId, cancellationToken)
            ?? throw new InvalidOperationException($"Không tìm thấy JobDescription với Id = {jobDescriptionId}");

        // Tạo bản ghi Candidate ở trạng thái Pending trước
        // (để Dashboard có thể hiển thị "đang xử lý" ngay, không cần chờ AI xong)
        var candidate = new Candidate
        {
            FullName = fullName,
            OriginalFileName = cvFile.FileName,
            JobDescriptionId = jobDescriptionId,
            Status = CandidateStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Candidates.Add(candidate);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Báo Dashboard biết đã nhận CV, đang xử lý
        await _hubContext.Clients.Group($"job-{jobDescriptionId}")
            .SendAsync("CandidateStatusUpdated", new { candidateId = candidate.Id, status = "Processing" }, cancellationToken);

        try
        {
            candidate.Status = CandidateStatus.Processing;
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Gọi sang Python AI Service
            // Sử dụng CancellationToken.None để tiến trình phân tích CV không bị ngắt giữa chừng bởi UI Timeout
            var aiResult = await _pythonAiServiceClient.AnalyzeAsync(
                jobDescription.Content,
                cvFile,
                CancellationToken.None);

            // Map kết quả vào Candidate
            candidate.Score = aiResult.Score;
            candidate.ProsJson = JsonSerializer.Serialize(aiResult.Pros);
            candidate.ConsJson = JsonSerializer.Serialize(aiResult.Cons);
            candidate.Status = CandidateStatus.Completed;
            candidate.ProcessedAt = DateTime.UtcNow;

            // Thêm 5 câu hỏi phỏng vấn
            foreach (var q in aiResult.Questions)
            {
                candidate.InterviewQuestions.Add(new InterviewQuestion
                {
                    Question = q.Question,
                    SuggestedAnswer = q.SuggestedAnswer
                });
            }

            // Dùng CancellationToken.None để đảm bảo lưu dữ liệu phân tích thành công
            await _dbContext.SaveChangesAsync(CancellationToken.None);

            _logger.LogInformation("Đã xử lý xong Candidate Id={CandidateId}, Score={Score}", candidate.Id, candidate.Score);

            // Báo Dashboard đã xử lý xong (SignalR)
            await _hubContext.Clients.Group($"job-{jobDescriptionId}")
                .SendAsync("CandidateStatusUpdated", new { candidateId = candidate.Id, status = "Completed", score = candidate.Score }, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xử lý Candidate Id={CandidateId}", candidate.Id);

            // Dùng CancellationToken.None trong catch để cập nhật trạng thái 'Failed' xuống DB thành công
            candidate.Status = CandidateStatus.Failed;
            await _dbContext.SaveChangesAsync(CancellationToken.None);

            await _hubContext.Clients.Group($"job-{jobDescriptionId}")
                .SendAsync("CandidateStatusUpdated", new { candidateId = candidate.Id, status = "Failed" }, CancellationToken.None);

            throw;
        }

        return candidate.Id;
    }
}