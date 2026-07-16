using System.Text.Json.Serialization;

namespace SmartRecruit.Web.DTOs;

public class AiAnalysisResponseDto
{
    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("pros")]
    public List<string> Pros { get; set; } = new();

    [JsonPropertyName("cons")]
    public List<string> Cons { get; set; } = new();

    [JsonPropertyName("questions")]
    public List<InterviewQuestionDto> Questions { get; set; } = new();
}

public class InterviewQuestionDto
{
    [JsonPropertyName("question")]
    public string Question { get; set; } = string.Empty;

    [JsonPropertyName("suggested_answer")]
    public string SuggestedAnswer { get; set; } = string.Empty;
}