using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRecruit.Web.Data;
using SmartRecruit.Web.Data.Entities;
using SmartRecruit.Web.Models;

namespace SmartRecruit.Web.Controllers;

[Authorize] // Bắt buộc đăng nhập mới xem được Dashboard (Admin, Recruiter, Viewer đều xem được)
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public DashboardController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        var candidates = await _dbContext.Candidates
            .Include(c => c.JobDescription)
            // TODO: nếu Candidate chưa có CreatedAt thì đổi sang OrderByDescending(c => c.Id)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var completedCandidates = candidates
            .Where(c => c.Status == CandidateStatus.Completed && c.Score.HasValue)
            .ToList();

        var passedCount = completedCandidates.Count(c => c.Score!.Value >= 70);

        var model = new DashboardViewModel
        {
            TotalJobDescriptions = await _dbContext.JobDescriptions.CountAsync(),
            TotalCandidates = candidates.Count,
            ProcessingCount = candidates.Count(c => c.Status == CandidateStatus.Processing),
            CompletedCount = candidates.Count(c => c.Status == CandidateStatus.Completed),
            // TODO: đổi CandidateStatus.Failed cho đúng tên giá trị enum "lỗi" của bạn
            ErrorCount = candidates.Count(c => c.Status == CandidateStatus.Failed),

            AverageScore = completedCandidates.Any()
                ? Math.Round(completedCandidates.Average(c => c.Score!.Value), 0)
                : 0,

            PassedCount = passedCount,
            PassedPercentage = completedCandidates.Any()
                ? Math.Round(passedCount * 100.0 / completedCandidates.Count, 0)
                : 0,

            StatusDistribution = candidates
                .GroupBy(c => c.Status.ToString())
                .ToDictionary(g => g.Key, g => g.Count()),

            ScoreDistribution = new Dictionary<string, int>
            {
                ["0-20"] = completedCandidates.Count(c => c.Score!.Value <= 20),
                ["21-40"] = completedCandidates.Count(c => c.Score!.Value is > 20 and <= 40),
                ["41-60"] = completedCandidates.Count(c => c.Score!.Value is > 40 and <= 60),
                ["61-80"] = completedCandidates.Count(c => c.Score!.Value is > 60 and <= 80),
                ["81-100"] = completedCandidates.Count(c => c.Score!.Value > 80),
            },

            TopCandidates = completedCandidates
                .OrderByDescending(c => c.Score)
                .Take(5)
                .Select(c => new TopCandidateItem
                {
                    Id = c.Id,
                    FullName = c.FullName,
                    JobTitle = c.JobDescription?.Title ?? "",
                    Score = c.Score!.Value
                })
                .ToList(),

            TopJobs = await _dbContext.JobDescriptions
                .Select(j => new TopJobItem
                {
                    Id = j.Id,
                    Title = j.Title,
                    CandidateCount = j.Candidates.Count
                })
                .OrderByDescending(j => j.CandidateCount)
                .Take(5)
                .ToListAsync(),

            RecentActivities = BuildRecentActivities(candidates)
        };

        return View(model);
    }

    /// <summary>
    /// Gộp các sự kiện gần đây: ứng viên vừa được chấm điểm, CV mới nộp (gộp theo lô 5 phút),
    /// và CV xử lý lỗi. Sắp xếp theo thời gian mới nhất, lấy 8 mục.
    /// </summary>
    private static List<RecentActivityItem> BuildRecentActivities(List<Candidate> candidates)
    {
        var activities = new List<RecentActivityItem>();

        // Ứng viên vừa được chấm điểm
        activities.AddRange(candidates
            .Where(c => c.Status == CandidateStatus.Completed && c.Score.HasValue)
            .Select(c => new RecentActivityItem
            {
                Type = RecentActivityType.Completed,
                Message = $"{c.FullName} vừa được chấm điểm {c.Score} cho vị trí {c.JobDescription?.Title}",
                // TODO: đổi c.CreatedAt thành c.UpdatedAt nếu entity có trường này
                Timestamp = c.CreatedAt
            }));

        // CV xử lý lỗi
        activities.AddRange(candidates
            .Where(c => c.Status == CandidateStatus.Failed)
            .Select(c => new RecentActivityItem
            {
                Type = RecentActivityType.Error,
                Message = $"CV của {c.FullName} xử lý lỗi, không trích xuất được nội dung",
                Timestamp = c.CreatedAt
            }));

        // CV mới nộp, gộp theo lô (cùng vị trí, trong vòng 5 phút) để không rời rạc từng dòng
        activities.AddRange(candidates
            .GroupBy(c => new { c.JobDescriptionId, Batch = c.CreatedAt.Ticks / TimeSpan.FromMinutes(5).Ticks })
            .Select(g => new RecentActivityItem
            {
                Type = RecentActivityType.Uploaded,
                Message = g.Count() == 1
                    ? $"1 CV mới được nộp cho vị trí {g.First().JobDescription?.Title}"
                    : $"{g.Count()} CV mới được nộp hàng loạt cho vị trí {g.First().JobDescription?.Title}",
                Timestamp = g.Max(c => c.CreatedAt)
            }));

        return activities
            .OrderByDescending(a => a.Timestamp)
            .Take(8)
            .ToList();
    }
}