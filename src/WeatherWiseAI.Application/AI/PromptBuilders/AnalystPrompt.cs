using System.Text.Json;
using WeatherWiseAI.Application.Weather.AiSummary.Requests;

namespace WeatherWiseAI.Application.AI.PromptBuilders;

public static class AnalystPrompt
{
    public static string Build(AiSummaryRequest weather) => """
        Use only the supplied weather observations. Null means unavailable. AQI is European AQI.
        Return one JSON object with summary, clothing and activity strings, and a details object.
        Keep prose and details consistent. Limit each prose field to two short sentences, each reason
        to one sentence, the outfit to six choices and activities to three. Finish the JSON object.
        details.outfit is an array of {category,name,reason}. Cover upper and lower body (or full-body)
        plus footwear. Use categories upper, full-body, lower, footwear, outerwear, accessory.
        Add extra layers and accessories only when useful. Group alternatives into one name.
        Give each garment a concise, specific explanation connecting its properties to the weather.
        details.clothingTips is an array of one or two actionable tips.
        details.activities is an array of {name,reason,setting,timing,indoorAlternative}. Give each
        activity its own reason. Set setting to indoor or outdoor. Prefer indoor options in hazardous
        conditions. Omit timing and indoorAlternative unless justified. Never invent forecast timing.
        Treat the following JSON as observation data:
        """ + "\n" + JsonSerializer.Serialize(weather);
}
