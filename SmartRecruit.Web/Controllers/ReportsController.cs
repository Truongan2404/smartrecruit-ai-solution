using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRecruit.Web.Data;
using SmartRecruit.Web.Data.Entities;
using SmartRecruit.Web.Models;

namespace SmartRecruit.Web.Controllers;

[Authorize] // Viewer/Recruiter/Admin đều xem được, chỉ giới hạn xuất nếu cần (xem ghi chú cuối bài)
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public ReportsController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private IQueryable<Candidate> BuildFilteredQuery(CandidateReportFilter filter)
    {
        var query = _dbContext.Candidates.Include(c => c.JobDescription).AsQueryable();

        if (filter.JobDescriptionId.HasValue)
            query = query.Where(c => c.JobDescriptionId == filter.JobDescriptionId);

        if (!string.IsNullOrEmpty(filter.Status) && Enum.TryParse<CandidateStatus>(filter.Status, out var status))
            query = query.Where(c => c.Status == status);

        if (filter.FromDate.HasValue)
            query = query.Where(c => c.CreatedAt >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(c => c.CreatedAt <= filter.ToDate.Value.AddDays(1));

        return query.OrderByDescending(c => c.CreatedAt);
    }

    public async Task<IActionResult> Index(CandidateReportFilter filter)
    {
        var query = BuildFilteredQuery(filter);

        var totalCount = await query.CountAsync();
        var averageScore = await query.Where(c => c.Score != null).AverageAsync(c => (double?)c.Score) ?? 0;

        var jobDescriptions = await _dbContext.JobDescriptions
            .OrderBy(j => j.Title)
            .Select(j => new { j.Id, j.Title })
            .ToListAsync();

        var previewRows = await query
            .Take(50)
            .Select(c => new CandidateReportRowViewModel
            {
                FullName = c.FullName,
                JobTitle = c.JobDescription.Title,
                Score = c.Score,
                Status = c.Status.ToString(),
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();

        var model = new CandidateReportViewModel
        {
            Filter = filter,
            PreviewRows = previewRows,
            TotalCount = totalCount,
            AverageScore = Math.Round(averageScore, 1),
            JobDescriptions = jobDescriptions.Select(j => (j.Id, j.Title)).ToList()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ExportExcel(CandidateReportFilter filter)
    {
        var candidates = await BuildFilteredQuery(filter).ToListAsync();

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Ứng viên");

        string[] headers = { "Họ tên", "Vị trí", "Điểm", "Trạng thái", "Ngày nộp" };
        for (int i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        sheet.Row(1).Style.Font.Bold = true;
        sheet.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#0F6E56");
        sheet.Row(1).Style.Font.FontColor = XLColor.White;

        int row = 2;
        foreach (var c in candidates)
        {
            sheet.Cell(row, 1).Value = c.FullName;
            sheet.Cell(row, 2).Value = c.JobDescription.Title;
            if (c.Score.HasValue)
                sheet.Cell(row, 3).Value = c.Score.Value;
            else
                sheet.Cell(row, 3).Value = "";
            sheet.Cell(row, 4).Value = c.Status.ToString();
            sheet.Cell(row, 5).Value = c.CreatedAt.ToString("dd/MM/yyyy HH:mm");
            row++;
        }

        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var fileName = $"danh-sach-ung-vien-{DateTime.Now:yyyyMMdd-HHmm}.xlsx";
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }
}