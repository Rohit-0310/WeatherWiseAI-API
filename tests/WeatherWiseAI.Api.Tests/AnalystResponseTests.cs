using WeatherWiseAI.Infrastructure.Gemini.Services;
using System.Text.Json;

namespace WeatherWiseAI.Api.Tests;

public class AnalystResponseTests
{
    [Theory]
    [InlineData("Hot", "upper,lower,footwear")]
    [InlineData("Pleasant", "full-body,footwear")]
    [InlineData("Rain", "upper,lower,footwear,outerwear")]
    [InlineData("Cold", "upper,lower,footwear,outerwear,accessory")]
    public void CompleteOutfitRetainsEverySlot(string condition, string slots)
    {
        var outfit = slots.Split(',').Select(category => new { category, name = category, reason = condition });
        var json = JsonSerializer.Serialize(new { summary = condition, clothing = "Layers", activity = "Read",
            details = new { outfit, clothingTips = new[] { "Keep dry." }, activities = new[] {
                new { name = "Reading", reason = "Stay dry.", setting = "indoor" } } } });
        var result = AnalystResponseParser.Parse(json)!;
        Assert.Equal(slots.Split(','), result.Details!.Outfit.Select(x => x.Category));
        Assert.Single(result.Details.Activities);
    }

    [Fact]
    public void IncompleteOrMalformedSectionsPreserveProseAndValidSiblings()
    {
        var result = AnalystResponseParser.Parse("""
            {"summary":"Cool","clothing":"Add a layer.","activity":"Read","details":{
            "outfit":[false,{"name":"Hat","category":"accessory","reason":"Shade"}],
            "activities":"invalid","clothingTips":[null,5,"Carry an umbrella."]}}
            """)!;
        Assert.Empty(result.Details!.Outfit);
        Assert.Empty(result.Details.Activities);
        Assert.Equal("Carry an umbrella.", Assert.Single(result.Details.ClothingTips));
        Assert.Equal("Cool", result.Summary);
        Assert.Null(AnalystResponseParser.Parse("""{"summary":"Cool","clothing":"Layers","activity":"Walk"}""")!.Details);
    }
}
