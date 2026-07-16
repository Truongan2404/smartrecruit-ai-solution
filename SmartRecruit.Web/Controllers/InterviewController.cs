using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRecruit.Web.Data;
using SmartRecruit.Web.Data.Entities;
using SmartRecruit.Web.Models;

namespace SmartRecruit.Web.Controllers;

// Policy toàn cục trong Program.cs đã bắt buộc đăng nhập cho mọi controller
// (Admin/Recruiter/Viewer đều xem được), nên ở đây chỉ cần khoá thêm
// [Authorize(Roles = "Admin,Recruiter")] cho các action GHI dữ liệu.
public class InterviewController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public InterviewController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    // ---------- Trang tổng hợp: danh sách + drawer "Tiến hành" + modal "Đặt lịch mới" ----------
    [HttpGet]
    public async Task<IActionResult> Index(string? status, string? search, int page = 1, int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100;

        var query = _dbContext.InterviewSessions
            .Include(s => s.Candidate).ThenInclude(c => c!.JobDescription)
            .Include(s => s.InterviewerUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<InterviewStatus>(status, true, out var statusEnum))
        {
            query = query.Where(s => s.Status == statusEnum);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(s => s.Candidate!.FullName.Contains(search));
        }

        query = query.OrderByDescending(s => s.ScheduledAt);

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages < 1) totalPages = 1;
        if (page > totalPages) page = totalPages;

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new InterviewSessionListItemViewModel
            {
                Id = s.Id,
                CandidateId = s.CandidateId,
                CandidateName = s.Candidate!.FullName,
                JobTitle = s.Candidate.JobDescription!.Title,
                ScheduledAt = s.ScheduledAt,
                Mode = s.Mode.ToString(),
                Status = s.Status.ToString(),
                Recommendation = s.Recommendation.ToString(),
                InterviewerName = s.InterviewerUser != null ? s.InterviewerUser.FullName : null,
                TotalQuestions = _dbContext.InterviewQuestions.Count(q => q.CandidateId == s.CandidateId),
                AskedCount = s.Answers.Count(a => a.Asked)
            })
            .ToListAsync();

        var candidateOptions = await _dbContext.Candidates
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CandidateOption
            {
                Id = c.Id,
                FullName = c.FullName,
                JobTitle = c.JobDescription != null ? c.JobDescription.Title : ""
            })
            .ToListAsync();

        var vm = new InterviewIndexViewModel
        {
            Items = items,
            Status = status,
            Search = search,
            CurrentPage = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            TotalCount = totalCount,
            CandidateOptions = candidateOptions,
            InterviewerOptions = await GetInterviewerOptionsAsync()
        };

        return View(vm);
    }

    // ---------- Lên lịch phỏng vấn (dùng khi vào thẳng từ hồ sơ ứng viên) ----------
    [HttpGet]
    public async Task<IActionResult> Schedule(int candidateId)
    {
        var candidate = await _dbContext.Candidates
            .Include(c => c.JobDescription)
            .FirstOrDefaultAsync(c => c.Id == candidateId);

        if (candidate is null) return NotFound();

        var vm = new InterviewScheduleViewModel
        {
            CandidateId = candidate.Id,
            CandidateName = candidate.FullName,
            JobTitle = candidate.JobDescription?.Title ?? "",
            InterviewerOptions = await GetInterviewerOptionsAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Recruiter")]
    public async Task<IActionResult> Schedule(InterviewScheduleViewModel model)
    {
        var candidate = await _dbContext.Candidates
            .Include(c => c.JobDescription)
            .FirstOrDefaultAsync(c => c.Id == model.CandidateId);

        if (candidate is null) return NotFound();

        if (!ModelState.IsValid)
        {
            model.CandidateName = candidate.FullName;
            model.JobTitle = candidate.JobDescription?.Title ?? "";
            model.InterviewerOptions = await GetInterviewerOptionsAsync();
            return View(model);
        }

        var mode = Enum.TryParse<InterviewMode>(model.Mode, true, out var m) ? m : InterviewMode.Online;

        var session = new InterviewSession
        {
            CandidateId = model.CandidateId,
            ScheduledAt = model.ScheduledAt,
            Mode = mode,
            InterviewerUserId = string.IsNullOrEmpty(model.InterviewerUserId)
                ? _userManager.GetUserId(User)
                : model.InterviewerUserId
        };

        _dbContext.InterviewSessions.Add(session);
        await _dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // ---------- Tiến hành phỏng vấn (trang đầy đủ - fallback khi vào link trực tiếp) ----------
    [HttpGet]
    public async Task<IActionResult> Conduct(int id)
    {
        var vm = await BuildConductViewModelAsync(id);
        if (vm is null) return NotFound();

        return View(vm);
    }

    // ---------- Tiến hành phỏng vấn (partial - nạp vào drawer bằng fetch từ trang Index) ----------
    [HttpGet]
    public async Task<IActionResult> ConductPanel(int id)
    {
        var vm = await BuildConductViewModelAsync(id);
        if (vm is null) return NotFound();

        return PartialView("_ConductPanel", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Recruiter")]
    public async Task<IActionResult> Conduct(int id, InterviewConductViewModel model)
    {
        var session = await _dbContext.InterviewSessions
            .Include(s => s.Answers)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session is null) return NotFound();

        // Phòng trường hợp AI sinh thêm câu hỏi sau khi buổi phỏng vấn đã được tạo
        await EnsureAnswersExistAsync(session);

        foreach (var item in model.Answers)
        {
            var answer = session.Answers.FirstOrDefault(a => a.InterviewQuestionId == item.InterviewQuestionId);
            if (answer is null) continue;

            answer.Asked = item.Asked;
            answer.ActualAnswerNote = item.ActualAnswerNote;
            answer.Rating = Enum.TryParse<InterviewRating>(item.Rating, true, out var r) ? r : InterviewRating.NotRated;
        }

        session.OverallNote = model.OverallNote;
        session.Recommendation = Enum.TryParse<InterviewRecommendation>(model.Recommendation, true, out var rec)
            ? rec : InterviewRecommendation.Pending;
        session.Status = InterviewStatus.Completed;
        session.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Recruiter")]
    public async Task<IActionResult> Cancel(int id)
    {
        var session = await _dbContext.InterviewSessions.FindAsync(id);
        if (session is null) return NotFound();

        session.Status = InterviewStatus.Cancelled;
        session.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    private async Task<List<InterviewerOption>> GetInterviewerOptionsAsync()
    {
        var admins = await _userManager.GetUsersInRoleAsync("Admin");
        var recruiters = await _userManager.GetUsersInRoleAsync("Recruiter");

        return admins.Concat(recruiters)
            .DistinctBy(u => u.Id)
            .OrderBy(u => u.FullName)
            .Select(u => new InterviewerOption { Id = u.Id, FullName = u.FullName })
            .ToList();
    }

    /// <summary>
    /// Đảm bảo mỗi InterviewQuestion (AI gợi ý) của candidate đều có 1 InterviewAnswer
    /// tương ứng trong session — tạo mới nếu thiếu.
    /// </summary>
    private async Task EnsureAnswersExistAsync(InterviewSession session)
    {
        var questionIds = await _dbContext.InterviewQuestions
            .Where(q => q.CandidateId == session.CandidateId)
            .Select(q => q.Id)
            .ToListAsync();

        var existingIds = session.Answers.Select(a => a.InterviewQuestionId).ToHashSet();

        foreach (var qid in questionIds.Where(qid => !existingIds.Contains(qid)))
        {
            session.Answers.Add(new InterviewAnswer
            {
                InterviewSessionId = session.Id,
                InterviewQuestionId = qid,
                Rating = InterviewRating.NotRated
            });
        }
    }

    private async Task<InterviewConductViewModel?> BuildConductViewModelAsync(int id)
    {
        var session = await _dbContext.InterviewSessions
            .Include(s => s.Candidate).ThenInclude(c => c!.JobDescription)
            .Include(s => s.Candidate).ThenInclude(c => c!.InterviewQuestions)
            .Include(s => s.Answers)
            .Include(s => s.InterviewerUser)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session is null) return null;

        await EnsureAnswersExistAsync(session);
        if (_dbContext.ChangeTracker.HasChanges())
        {
            await _dbContext.SaveChangesAsync();
        }

        var answers = session.Candidate!.InterviewQuestions.Select(q =>
        {
            var a = session.Answers.FirstOrDefault(x => x.InterviewQuestionId == q.Id);
            return new InterviewAnswerItemViewModel
            {
                InterviewQuestionId = q.Id,
                Question = q.Question,
                SuggestedAnswer = q.SuggestedAnswer,
                Asked = a?.Asked ?? false,
                ActualAnswerNote = a?.ActualAnswerNote,
                Rating = (a?.Rating ?? InterviewRating.NotRated).ToString()
            };
        }).ToList();

        return new InterviewConductViewModel
        {
            SessionId = session.Id,
            CandidateName = session.Candidate.FullName,
            JobTitle = session.Candidate.JobDescription?.Title ?? "",
            ScheduledAt = session.ScheduledAt,
            Status = session.Status.ToString(),
            Mode = session.Mode.ToString(),
            InterviewerName = session.InterviewerUser?.FullName,
            Answers = answers,
            OverallNote = session.OverallNote ?? "",
            Recommendation = session.Recommendation.ToString()
        };
    }
}