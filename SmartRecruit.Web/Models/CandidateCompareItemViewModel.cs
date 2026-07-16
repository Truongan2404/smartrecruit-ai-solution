namespace SmartRecruit.Web.Models;

public class CandidateCompareItemViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int? Score { get; set; }
    public List<string> Pros { get; set; } = new();
    public List<string> Cons { get; set; } = new();
}