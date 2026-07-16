using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRecruit.Web.Data.Entities;

public class InterviewQuestion
{
    public int Id { get; set; }

    public string Question { get; set; } = string.Empty;
    public string SuggestedAnswer { get; set; } = string.Empty;

    // Foreign key tới Candidate
    public int CandidateId { get; set; }

    [ForeignKey(nameof(CandidateId))]
    public Candidate? Candidate { get; set; }
}