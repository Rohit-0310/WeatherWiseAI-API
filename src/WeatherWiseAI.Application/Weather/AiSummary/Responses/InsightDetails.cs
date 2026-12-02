namespace WeatherWiseAI.Application.Weather.AiSummary.Responses;

public record OutfitItem(string Category, string Name, string Reason);
public record ActivityItem(string Name, string Reason, string Setting, string? Timing, string? IndoorAlternative);
public record InsightDetails(OutfitItem[] Outfit, string[] ClothingTips, ActivityItem[] Activities);
