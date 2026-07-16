namespace SmartRecruit.Web.Models;

public class JobDescriptionCandidateSummaryViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int CandidateCount { get; set; }
    public DateTime CreatedAt { get; set; }
}