using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRecruit.Web.Data.Entities;

public enum InterviewMode
{
    Online,
    Offline
}

public enum InterviewStatus
{
    Scheduled,
    Completed,
    Cancelled
}

public enum InterviewRecommendation
{
    Pending,
    Recommend,
    Consider,
    Reject
}

public class InterviewSession
{
    public int Id { get; set; }

    public int CandidateId { get; set; }
    [ForeignKey(nameof(CandidateId))]
    public Candidate? Candidate { get; set; }

    public DateTime ScheduledAt { get; set; }
    public InterviewMode Mode { get; set; } = InterviewMode.Online;
    public InterviewStatus Status { get; set; } = InterviewStatus.Scheduled;
    public InterviewRecommendation Recommendation { get; set; } = InterviewRecommendation.Pending;

    public string? OverallNote { get; set; }

    // Người phụ trách phỏng vấn — FK tới AspNetUsers (ApplicationUser)
    public string? InterviewerUserId { get; set; }
    [ForeignKey(nameof(InterviewerUserId))]
    public ApplicationUser? InterviewerUser { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<InterviewAnswer> Answers { get; set; } = new List<InterviewAnswer>();
}