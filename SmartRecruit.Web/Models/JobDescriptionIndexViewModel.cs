namespace SmartRecruit.Web.Models;

public class JobDescriptionIndexViewModel
{
    public List<JobDescriptionViewModel> Items { get; set; } = new();

    public string? Search { get; set; }
    public string Sort { get; set; } = "newest";

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }

    public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    // Form tạo/sửa JD hiển thị ngay trên trang Index (theo mockup)
    public JobDescriptionViewModel Form { get; set; } = new();
    public bool IsEditing => Form.Id > 0;

    public static readonly HashSet<string> ValidSortKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "newest", "oldest", "candidates_desc", "candidates_asc", "title_asc"
    };
}