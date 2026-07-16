using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartRecruit.Web.Services;

namespace SmartRecruit.Web.Controllers.Api;

public class UploadCandidateRequest
{
    public int JobDescriptionId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public IFormFile CvFile { get; set; } = default!;
}

[ApiController]
[Route("api/candidates")]
[Authorize(Roles = "Admin,Recruiter")] // Chỉ Admin và Nhà tuyển dụng được nộp CV, chấm điểm AI
public class CandidateApiController : ControllerBase
{
    private static readonly string[] AllowedExtensions = { ".pdf", ".docx" };
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5MB

    private readonly ICandidateService _candidateService;
    private readonly ILogger<CandidateApiController> _logger;

    public CandidateApiController(ICandidateService candidateService, ILogger<CandidateApiController> logger)
    {
        _candidateService = candidateService;
        _logger = logger;
    }

    [HttpPost("upload")]
    [RequestSizeLimit(MaxFileSizeBytes + 1024)] // Chặn sớm ở tầng Kestrel, cộng thêm chút để chừa cho phần metadata form
    public async Task<IActionResult> Upload([FromForm] UploadCandidateRequest request, CancellationToken cancellationToken)
    {
        // Validate: file có được gửi lên không
        if (request.CvFile is null || request.CvFile.Length == 0)
        {
            return BadRequest(new { error = "Vui lòng chọn file CV." });
        }

        // Validate: định dạng file
        var extension = Path.GetExtension(request.CvFile.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return BadRequest(new { error = "Chỉ chấp nhận file định dạng .pdf hoặc .docx." });
        }

        // Validate: dung lượng file dưới 5MB
        if (request.CvFile.Length > MaxFileSizeBytes)
        {
            return BadRequest(new { error = "File vượt quá dung lượng cho phép (5MB)." });
        }

        // Validate: tên ứng viên và JobDescriptionId
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return BadRequest(new { error = "Vui lòng nhập họ tên ứng viên." });
        }

        if (request.JobDescriptionId <= 0)
        {
            return BadRequest(new { error = "JobDescriptionId không hợp lệ." });
        }

        try
        {
            var candidateId = await _candidateService.ProcessCandidateAsync(
                request.JobDescriptionId,
                request.FullName,
                request.CvFile,
                cancellationToken);

            return Ok(new { candidateId, message = "Đã tiếp nhận và xử lý CV thành công." });
        }
        catch (InvalidOperationException ex)
        {
            // Ví dụ: không tìm thấy JobDescriptionId
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi không mong đợi khi xử lý upload CV.");
            return StatusCode(500, new { error = "Đã có lỗi xảy ra trong quá trình xử lý CV." });
        }
    }
}