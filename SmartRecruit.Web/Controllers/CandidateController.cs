using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRecruit.Web.Data;
using SmartRecruit.Web.Models;

namespace SmartRecruit.Web.Controllers;

[Authorize] // Bắt buộc đăng nhập mới xem được ứng viên (Admin, Recruiter, Viewer đều xem được)
public class CandidateController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public CandidateController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Trang chọn vị trí tuyển dụng để xem ứng viên — dùng riêng cho mục
    // "Ứng viên" ở sidebar, KHÔNG dùng chung với JobDescription/Index
    // (trang đó dùng để quản lý/sửa/xóa JD, không phù hợp cho mục đích này).
    [HttpGet]
    public async Task<IActionResult> SelectJob(string? searchTerm, string? sortBy)
    {
        var query = _dbContext.JobDescriptions.AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(j => j.Title.Contains(searchTerm));
        }

        query = sortBy switch
        {
            "oldest" => query.OrderBy(j => j.CreatedAt),
            "title" => query.OrderBy(j => j.Title),
            _ => query.OrderByDescending(j => j.CreatedAt)
        };

        var jobs = await query
            .Select(j => new JobDescriptionCandidateSummaryViewModel
            {
                Id = j.Id,
                Title = j.Title,
                CreatedAt = j.CreatedAt,
                CandidateCount = _dbContext.Candidates.Count(c => c.JobDescriptionId == j.Id)
            })
            .ToListAsync();

        ViewBag.SearchTerm = searchTerm;
        ViewBag.SortBy = sortBy;

        return View(jobs);
    }

    public async Task<IActionResult> Index(
        int? jobDescriptionId,
        string? searchTerm,
        string? sortBy,
        int page = 1,
        int pageSize = 10)
    {
        // Trang này luôn cần gắn với 1 vị trí tuyển dụng cụ thể.
        // Nếu người dùng vào /Candidate mà không kèm jobDescriptionId
        // (ví dụ bấm thẳng từ sidebar), đưa họ về danh sách vị trí
        // tuyển dụng để chọn, thay vì trả lỗi 404.
        if (jobDescriptionId is null)
        {
            return RedirectToAction(nameof(SelectJob));
        }

        var job = await _dbContext.JobDescriptions.FindAsync(jobDescriptionId.Value);
        if (job is null)
        {
            TempData["InfoMessage"] = "Không tìm thấy vị trí tuyển dụng này. Vui lòng chọn lại.";
            return RedirectToAction(nameof(SelectJob));
        }

        var query = _dbContext.Candidates.Where(c => c.JobDescriptionId == jobDescriptionId.Value);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(c => c.FullName.Contains(searchTerm));
        }

        query = sortBy switch
        {
            "score_asc" => query.OrderBy(c => c.Score),
            "score_desc" => query.OrderByDescending(c => c.Score),
            _ => query.OrderByDescending(c => c.CreatedAt)
        };

        int totalItems = await query.CountAsync();
        int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);
        if (page < 1) page = 1;

        var candidates = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CandidateViewModel
            {
                Id = c.Id,
                FullName = c.FullName,
                Score = c.Score,
                Status = c.Status.ToString(),
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();

        ViewBag.JobTitle = job.Title;
        ViewBag.JobDescriptionId = jobDescriptionId.Value;
        ViewBag.SearchTerm = searchTerm;
        ViewBag.SortBy = sortBy;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.PageSize = pageSize;

        return View(candidates);
    }

    public async Task<IActionResult> Details(int id)
    {
        var candidate = await _dbContext.Candidates
            .Include(c => c.JobDescription)
            .Include(c => c.InterviewQuestions)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (candidate is null) return NotFound();

        var model = new CandidateDetailsViewModel
        {
            Id = candidate.Id,
            FullName = candidate.FullName,
            JobTitle = candidate.JobDescription?.Title ?? "",
            Score = candidate.Score,
            Status = candidate.Status.ToString(),
            Pros = string.IsNullOrEmpty(candidate.ProsJson)
                ? new List<string>()
                : JsonSerializer.Deserialize<List<string>>(candidate.ProsJson) ?? new(),
            Cons = string.IsNullOrEmpty(candidate.ConsJson)
                ? new List<string>()
                : JsonSerializer.Deserialize<List<string>>(candidate.ConsJson) ?? new(),
            Questions = candidate.InterviewQuestions.Select(q => new InterviewQuestionViewModel
            {
                Question = q.Question,
                SuggestedAnswer = q.SuggestedAnswer
            }).ToList()
        };

        ViewBag.JobDescriptionId = candidate.JobDescriptionId;

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ViewCv(int id)
    {
        var candidate = await _dbContext.Candidates.FindAsync(id);

        if (candidate is null || string.IsNullOrEmpty(candidate.OriginalFileName))
        {
            return NotFound("Không tìm thấy thông tin tệp tin CV của ứng viên này.");
        }

        string fileName = candidate.OriginalFileName;
        var webDir = Directory.GetCurrentDirectory();
        var solutionDir = Directory.GetParent(webDir)?.FullName;

        string finalPath = "";
        if (!string.IsNullOrEmpty(solutionDir))
        {
            finalPath = Path.Combine(solutionDir, "smartrecruit-ai-service", "app", "storage", fileName);
        }

        if (string.IsNullOrEmpty(finalPath) || !System.IO.File.Exists(finalPath))
        {
            return NotFound($"Hệ thống không tìm thấy tệp tin thực tế '{fileName}' tại thư mục lưu trữ của Python AI. Vui lòng upload lại file mới.");
        }

        // Tự động nhận diện định dạng file (.pdf, .docx...)
        var provider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
        if (!provider.TryGetContentType(finalPath, out var contentType))
        {
            contentType = "application/pdf";
        }

        var fileBytes = await System.IO.File.ReadAllBytesAsync(finalPath);

        // trình duyệt mở trực tiếp
        var contentDisposition = new System.Net.Mime.ContentDisposition
        {
            FileName = fileName,
            Inline = true
        };
        Response.Headers.Append("Content-Disposition", contentDisposition.ToString());

        return File(fileBytes, contentType);
    }

    [Authorize(Roles = "Admin,Recruiter")] // Chỉ Admin và Nhà tuyển dụng được xóa ứng viên
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int jobDescriptionId)
    {
        var candidate = await _dbContext.Candidates.FindAsync(id);
        if (candidate is null) return NotFound();

        using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            var relatedQuestions = _dbContext.InterviewQuestions.Where(q => q.CandidateId == id);
            _dbContext.InterviewQuestions.RemoveRange(relatedQuestions);

            _dbContext.Candidates.Remove(candidate);

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            throw;
        }

        return RedirectToAction(nameof(Index), new { jobDescriptionId = jobDescriptionId });
    }

    [HttpGet]
    public async Task<IActionResult> CompareTop(int jobDescriptionId, int top = 10)
    {
        var job = await _dbContext.JobDescriptions.FindAsync(jobDescriptionId);
        if (job is null) return NotFound();

        var candidates = await _dbContext.Candidates
            .Where(c => c.JobDescriptionId == jobDescriptionId && c.Score.HasValue)
            .OrderByDescending(c => c.Score)
            .Take(top)
            .Select(c => new { c.Id, c.FullName, c.Score, c.ProsJson, c.ConsJson })
            .ToListAsync();

        var result = candidates.Select(c => new CandidateCompareItemViewModel
        {
            Id = c.Id,
            FullName = c.FullName,
            Score = c.Score,
            Pros = string.IsNullOrEmpty(c.ProsJson)
                ? new() : JsonSerializer.Deserialize<List<string>>(c.ProsJson) ?? new(),
            Cons = string.IsNullOrEmpty(c.ConsJson)
                ? new() : JsonSerializer.Deserialize<List<string>>(c.ConsJson) ?? new()
        }).ToList();

        ViewBag.JobTitle = job.Title;

        return PartialView("_CompareCandidates", result);
    }
}