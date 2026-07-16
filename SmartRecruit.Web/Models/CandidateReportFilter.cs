namespace SmartRecruit.Web.Models;

public class CandidateReportFilter
{
    public int? JobDescriptionId { get; set; }
    public string? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class CandidateReportRowViewModel
{
    public string FullName { get; set; } = "";
    public string JobTitle { get; set; } = "";
    public int? Score { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class CandidateReportViewModel
{
    public CandidateReportFilter Filter { get; set; } = new();
    public List<CandidateReportRowViewModel> PreviewRows { get; set; } = new();
    public int TotalCount { get; set; }
    public double AverageScore { get; set; }
    public List<(int Id, string Title)> JobDescriptions { get; set; } = new();
}