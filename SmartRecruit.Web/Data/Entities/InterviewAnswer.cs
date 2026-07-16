using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRecruit.Web.Data.Entities;

public enum InterviewRating
{
    NotRated,
    Poor,
    Average,
    Good,
    Excellent
}

public class InterviewAnswer
{
    public int Id { get; set; }

    public int InterviewSessionId { get; set; }
    [ForeignKey(nameof(InterviewSessionId))]
    public InterviewSession? InterviewSession { get; set; }

    // Trỏ tới câu hỏi AI đã gợi ý sẵn cho candidate này (InterviewQuestion đã có từ trước)
    public int InterviewQuestionId { get; set; }
    [ForeignKey(nameof(InterviewQuestionId))]
    public InterviewQuestion? InterviewQuestion { get; set; }

    public bool Asked { get; set; }
    public string? ActualAnswerNote { get; set; }
    public InterviewRating Rating { get; set; } = InterviewRating.NotRated;
}