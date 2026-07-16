using System.ComponentModel.DataAnnotations;

namespace SmartRecruit.Web.Data.Entities;

public class JobDescription
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property: 1 JD có nhiều Candidate ứng tuyển
    public ICollection<Candidate> Candidates { get; set; } = new List<Candidate>();
}