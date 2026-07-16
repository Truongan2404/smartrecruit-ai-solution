namespace SmartRecruit.Web.Models;

public class InterviewQuestionViewModel
{
    public string Question { get; set; } = string.Empty;
    public string SuggestedAnswer { get; set; } = string.Empty;
}

public class CandidateDetailsViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public int? Score { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<string> Pros { get; set; } = new();
    public List<string> Cons { get; set; } = new();
    public List<InterviewQuestionViewModel> Questions { get; set; } = new();
}