using System.Text.Json;
using WeatherWiseAI.Application.Weather.AiSummary.Responses;

namespace WeatherWiseAI.Infrastructure.Gemini.Services;

public static class AnalystResponseParser
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static AiSummaryResponse? Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var summary = Text(root, "summary");
        var clothing = Text(root, "clothing");
        var activity = Text(root, "activity");
        if (summary is null || clothing is null || activity is null) return null;
        var result = new AiSummaryResponse { Summary = summary, Clothing = clothing, Activity = activity };
        var details = Field(root, "details");
        if (details.ValueKind != JsonValueKind.Object) return result;

        var outfit = Items<OutfitItem>(details, "outfit").Where(x => Valid(x.Name, x.Reason) &&
            x.Category is "upper" or "full-body" or "lower" or "footwear" or "outerwear" or "accessory").ToArray();
        var slots = outfit.Select(x => x.Category).ToHashSet();
        bool complete = slots.Contains("footwear") && (slots.Contains("full-body") ||
            slots.Contains("upper") && slots.Contains("lower"));
        var tips = Items<string>(details, "clothingTips").Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().Take(2).ToArray();
        var activities = Items<ActivityItem>(details, "activities").Where(x => Valid(x.Name, x.Reason) &&
            x.Setting is "indoor" or "outdoor").ToArray();
        result.Details = new InsightDetails(complete ? outfit : [], tips, activities);
        return result;
    }

    private static bool Valid(string? name, string? reason) =>
        !string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(reason);

    private static JsonElement Field(JsonElement node, string name)
    {
        if (node.ValueKind == JsonValueKind.Object)
            foreach (var field in node.EnumerateObject())
                if (field.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return field.Value;
        return default;
    }

    private static string? Text(JsonElement node, string name)
    {
        var value = Field(node, name);
        var text = value.ValueKind == JsonValueKind.String ? value.GetString()?.Trim() : null;
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static IEnumerable<T> Items<T>(JsonElement details, string name) where T : class
    {
        var array = Field(details, name);
        if (array.ValueKind != JsonValueKind.Array) yield break;
        foreach (var entry in array.EnumerateArray())
        {
            T? item;
            try { item = entry.Deserialize<T>(Options); }
            catch (JsonException) { continue; }
            if (item is not null) yield return item;
        }
    }
}
