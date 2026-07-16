namespace SmartRecruit.Web.Models;

public class CandidateViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int? Score { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}