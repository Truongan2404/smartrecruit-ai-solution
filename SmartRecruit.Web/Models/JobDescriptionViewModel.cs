using System.ComponentModel.DataAnnotations;

namespace SmartRecruit.Web.Models;

public class JobDescriptionViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề công việc")]
    [MaxLength(200)]
    [Display(Name = "Tiêu đề công việc")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mô tả công việc")]
    [Display(Name = "Mô tả công việc (JD)")]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public int CandidateCount { get; set; }
}