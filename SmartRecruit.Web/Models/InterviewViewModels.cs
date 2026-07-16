using System.ComponentModel.DataAnnotations;

namespace SmartRecruit.Web.Models;

// ---------- Danh sách lịch phỏng vấn ----------

public class InterviewSessionListItemViewModel
{
    public int Id { get; set; }
    public int CandidateId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public string Mode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public string? InterviewerName { get; set; }

    // --- Mới: hiển thị tiến độ checklist ngay trong danh sách ---
    public int TotalQuestions { get; set; }
    public int AskedCount { get; set; }
    public int ProgressPercent => TotalQuestions > 0 ? (int)Math.Round(AskedCount * 100.0 / TotalQuestions) : 0;
}

public class InterviewIndexViewModel
{
    public List<InterviewSessionListItemViewModel> Items { get; set; } = new();
    public string? Status { get; set; }
    public string? Search { get; set; }

    // --- Mới: phân trang ---
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }

    // --- Mới: dữ liệu cho modal "Đặt lịch phỏng vấn mới" ngay trên trang Index ---
    public List<CandidateOption> CandidateOptions { get; set; } = new();
    public List<InterviewerOption> InterviewerOptions { get; set; } = new();
}

// --- Mới: dùng cho dropdown chọn ứng viên trong modal đặt lịch ---
public class CandidateOption
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
}

// ---------- Lên lịch phỏng vấn ----------

public class InterviewerOption
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}

public class InterviewScheduleViewModel
{
    public int CandidateId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn ngày giờ phỏng vấn")]
    [Display(Name = "Ngày giờ phỏng vấn")]
    public DateTime ScheduledAt { get; set; } = DateTime.Now.AddDays(1);

    [Display(Name = "Hình thức")]
    public string Mode { get; set; } = "Online";

    [Display(Name = "Người phụ trách")]
    public string? InterviewerUserId { get; set; }

    public List<InterviewerOption> InterviewerOptions { get; set; } = new();
}

// ---------- Tiến hành phỏng vấn (checklist) ----------

public class InterviewAnswerItemViewModel
{
    public int InterviewQuestionId { get; set; }
    public string Question { get; set; } = string.Empty;
    public string SuggestedAnswer { get; set; } = string.Empty;
    public bool Asked { get; set; }
    public string? ActualAnswerNote { get; set; }
    public string Rating { get; set; } = "NotRated";
}

public class InterviewConductViewModel
{
    public int SessionId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public string? InterviewerName { get; set; }

    public List<InterviewAnswerItemViewModel> Answers { get; set; } = new();

    public string OverallNote { get; set; } = string.Empty;
    public string Recommendation { get; set; } = "Pending";
}