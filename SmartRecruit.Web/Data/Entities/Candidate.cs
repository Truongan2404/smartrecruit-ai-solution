using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartRecruit.Web.Data.Entities;

public enum CandidateStatus
{
    Pending,      // Vừa upload, chưa xử lý
    Processing,   // Đang gọi AI phân tích
    Completed,    // Đã có kết quả
    Failed        // Xử lý lỗi (
}

public class Candidate
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? OriginalFileName { get; set; }

    public string? RawCvText { get; set; }  // Text thô trích xuất từ CV

    public int? Score { get; set; }  // 1-100, null nếu chưa xử lý xong

    public string? ProsJson { get; set; }
    public string? ConsJson { get; set; }

    public CandidateStatus Status { get; set; } = CandidateStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }

    // Foreign key tới JobDescription
    public int JobDescriptionId { get; set; }

    [ForeignKey(nameof(JobDescriptionId))]
    public JobDescription? JobDescription { get; set; }

    // Navigation property: 1 Candidate có nhiều câu hỏi phỏng vấn gợi ý
    public ICollection<InterviewQuestion> InterviewQuestions { get; set; } = new List<InterviewQuestion>();
}