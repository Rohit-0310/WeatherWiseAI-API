namespace WeatherWiseAI.Application.Weather.AiSummary.Responses;

public class AiSummaryResponse
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public InsightDetails? Details { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string Clothing { get; set; } = string.Empty;
    public string Activity { get; set; } = string.Empty;
}
