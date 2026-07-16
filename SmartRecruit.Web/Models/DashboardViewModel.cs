namespace SmartRecruit.Web.Models;

public class DashboardViewModel
{
    public int TotalJobDescriptions { get; set; }
    public int TotalCandidates { get; set; }
    public double AverageScore { get; set; }
    public int ProcessingCount { get; set; }

    // Giữ lại nếu nơi khác trong app còn dùng (không cần cho view mới)
    public Dictionary<string, int> ScoreDistribution { get; set; } = new();
    public Dictionary<string, int> StatusDistribution { get; set; } = new();

    // ---- Bổ sung cho thiết kế mới ----
    public int CompletedCount { get; set; }      // Hoàn tất
    public int ErrorCount { get; set; }          // Lỗi
    public int PassedCount { get; set; }         // Số ứng viên đạt từ 70 điểm
    public double PassedPercentage { get; set; } // % đạt từ 70 điểm (trên tổng số đã chấm)

    public List<TopCandidateItem> TopCandidates { get; set; } = new();
    public List<TopJobItem> TopJobs { get; set; } = new();
    public List<RecentActivityItem> RecentActivities { get; set; } = new();
}

public class TopCandidateItem
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public int Score { get; set; }
}

public class TopJobItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int CandidateCount { get; set; }
}

public enum RecentActivityType
{
    Completed,  // Vừa được chấm điểm
    Uploaded,   // CV mới được nộp
    Error       // CV xử lý lỗi
}

public class RecentActivityItem
{
    public RecentActivityType Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}