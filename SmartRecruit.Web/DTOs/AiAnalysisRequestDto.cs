namespace SmartRecruit.Web.DTOs;

public class AiAnalysisRequestDto
{
    public string JobDescription { get; set; } = string.Empty;
    public IFormFile CvFile { get; set; } = default!;
}