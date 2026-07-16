using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRecruit.Web.Data;
using SmartRecruit.Web.Data.Entities;
using SmartRecruit.Web.Models;

namespace SmartRecruit.Web.Controllers;

[Authorize] // Bắt buộc đăng nhập mới xem được danh sách JD (Admin, Recruiter, Viewer đều xem được)
public class JobDescriptionController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public JobDescriptionController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index(string? search, string sort = "newest", int page = 1, int pageSize = 10, int? edit = null)
    {
        // Chặn input bất thường từ query string
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 10;
        if (!JobDescriptionIndexViewModel.ValidSortKeys.Contains(sort)) sort = "newest";

        var vm = await BuildIndexViewModelAsync(search, sort, page, pageSize);

        if (edit.HasValue)
        {
            var job = await _dbContext.JobDescriptions
                .Where(j => j.Id == edit.Value)
                .Select(j => new JobDescriptionViewModel
                {
                    Id = j.Id,
                    Title = j.Title,
                    Content = j.Content,
                    CreatedAt = j.CreatedAt,
                    CandidateCount = j.Candidates.Count
                })
                .FirstOrDefaultAsync();

            if (job is not null) vm.Form = job;
        }

        return View(vm);
    }

    /// <summary>
    /// Gộp Create + Edit thành 1 action: Id == 0 -> tạo mới, Id > 0 -> cập nhật.
    /// Nếu ModelState invalid, render lại Index kèm bảng dữ liệu + form vừa nhập (không mất dữ liệu đã gõ).
    /// </summary>
    [Authorize(Roles = "Admin,Recruiter")] // Chỉ Admin và Nhà tuyển dụng được tạo/sửa JD
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([Bind(Prefix = "Form")] JobDescriptionViewModel model, string? search, string sort = "newest", int page = 1, int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 10;
        if (!JobDescriptionIndexViewModel.ValidSortKeys.Contains(sort)) sort = "newest";

        if (!ModelState.IsValid)
        {
            var vm = await BuildIndexViewModelAsync(search, sort, page, pageSize);
            vm.Form = model;
            return View(nameof(Index), vm);
        }

        if (model.Id == 0)
        {
            var entity = new JobDescription
            {
                Title = model.Title,
                Content = model.Content,
                CreatedAt = DateTime.UtcNow
            };
            _dbContext.JobDescriptions.Add(entity);
        }
        else
        {
            var job = await _dbContext.JobDescriptions.FindAsync(model.Id);
            if (job is null) return NotFound();

            job.Title = model.Title;
            job.Content = model.Content;
        }

        await _dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(Index), new { search, sort, page, pageSize });
    }

    [Authorize(Roles = "Admin,Recruiter")] // Chỉ Admin và Nhà tuyển dụng được xóa JD
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var job = await _dbContext.JobDescriptions.FindAsync(id);
        if (job is null) return NotFound();

        // Transaction để đảm bảo tính toàn vẹn dữ liệu khi xóa nhiều bảng
        using var transaction = await _dbContext.Database.BeginTransactionAsync();
        try
        {
            // 1. Lấy danh sách Id của các Candidates thuộc Job này
            var candidateIds = await _dbContext.Candidates
                .Where(c => c.JobDescriptionId == id)
                .Select(c => c.Id)
                .ToListAsync();

            if (candidateIds.Any())
            {
                // 2. Lấy Id các InterviewSession của những candidate này
                var sessionIds = await _dbContext.InterviewSessions
                    .Where(s => candidateIds.Contains(s.CandidateId))
                    .Select(s => s.Id)
                    .ToListAsync();

                // 3. Xóa InterviewAnswer trước tiên
                //    Vì InterviewAnswer -> InterviewQuestion là DeleteBehavior.Restrict,
                //    nếu không xóa Answer trước thì xóa InterviewQuestion ở bước 5 sẽ vỡ FK constraint.
                if (sessionIds.Any())
                {
                    var relatedAnswers = _dbContext.InterviewAnswers
                        .Where(a => sessionIds.Contains(a.InterviewSessionId));
                    _dbContext.InterviewAnswers.RemoveRange(relatedAnswers);
                }

                // 4. Xóa InterviewSession của các candidate này
                var relatedSessions = _dbContext.InterviewSessions
                    .Where(s => candidateIds.Contains(s.CandidateId));
                _dbContext.InterviewSessions.RemoveRange(relatedSessions);

                // 5. Xóa tất cả câu hỏi phỏng vấn của các ứng viên đó
                var relatedQuestions = _dbContext.InterviewQuestions
                    .Where(q => candidateIds.Contains(q.CandidateId));
                _dbContext.InterviewQuestions.RemoveRange(relatedQuestions);

                // 6. Xóa tất cả ứng viên thuộc Job này
                var relatedCandidates = _dbContext.Candidates
                    .Where(c => c.JobDescriptionId == id);
                _dbContext.Candidates.RemoveRange(relatedCandidates);
            }

            _dbContext.JobDescriptions.Remove(job);

            // Xác nhận lưu mọi thay đổi xuống database
            await _dbContext.SaveChangesAsync();

            // Commit Transaction thành công
            await transaction.CommitAsync();
        }
        catch (Exception)
        {
            // Nếu có lỗi, rollback toàn bộ để tránh mất dữ liệu 
            await transaction.RollbackAsync();
            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<JobDescriptionIndexViewModel> BuildIndexViewModelAsync(string? search, string sort, int page, int pageSize)
    {
        var query = _dbContext.JobDescriptions.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(j =>
                j.Title.ToLower().Contains(keyword) ||
                j.Content.ToLower().Contains(keyword));
        }

        query = sort switch
        {
            "oldest" => query.OrderBy(j => j.CreatedAt),
            "candidates_desc" => query.OrderByDescending(j => j.Candidates.Count).ThenByDescending(j => j.CreatedAt),
            "candidates_asc" => query.OrderBy(j => j.Candidates.Count).ThenByDescending(j => j.CreatedAt),
            "title_asc" => query.OrderBy(j => j.Title),
            _ => query.OrderByDescending(j => j.CreatedAt) // "newest" (mặc định)
        };

        var totalCount = await query.CountAsync();

        // Nếu người dùng đang ở trang vượt quá tổng số trang, kéo về trang cuối
        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (page > totalPages) page = totalPages;

        var jobs = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(j => new JobDescriptionViewModel
            {
                Id = j.Id,
                Title = j.Title,
                Content = j.Content,
                CreatedAt = j.CreatedAt,
                CandidateCount = j.Candidates.Count
            })
            .ToListAsync();

        return new JobDescriptionIndexViewModel
        {
            Items = jobs,
            Search = search,
            Sort = sort,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}