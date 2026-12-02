using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using WeatherWiseAI.Application.AI.PromptBuilders;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WeatherWiseAI.Application.Weather.AiSummary.Interfaces;
using WeatherWiseAI.Application.Weather.AiSummary.Requests;
using WeatherWiseAI.Application.Weather.AiSummary.Responses;
using WeatherWiseAI.Infrastructure.Configuration;
using WeatherWiseAI.Infrastructure.Gemini.DTOs;
using WeatherWiseAI.Shared.Common;

namespace WeatherWiseAI.Infrastructure.Gemini.Services;

public class GeminiAiSummaryService : IAiSummaryService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiAiSummaryService> _logger;

    public GeminiAiSummaryService(HttpClient httpClient, IOptions<GeminiOptions> options, ILogger<GeminiAiSummaryService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<Result<AiSummaryResponse>> GenerateSummaryAsync(AiSummaryRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var prompt = AnalystPrompt.Build(request);

            var geminiRequest = new GeminiRequest
            {
                Contents = new()
                {
                    new GeminiContent
                    {
                        Parts = new()
                        {
                            new GeminiPart { Text = prompt }
                        }
                    }
                },
                GenerationConfig = new GeminiGenerationConfig
                {
                    Temperature = 0.7,
                    MaxOutputTokens = 8192,
                    ResponseMimeType = "application/json"
                }
            };

            var url = $"/v1beta/models/{_options.ModelName}:generateContent";

            using var message = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(geminiRequest) };
            message.Headers.Add("x-goog-api-key", _options.ApiKey);
            using var response = await _httpClient.SendAsync(message, cancellationToken);
            response.EnsureSuccessStatusCode();

            var geminiResponse = await response.Content.ReadFromJsonAsync<GeminiResponse>(cancellationToken: cancellationToken);
            var candidate = geminiResponse?.Candidates?.FirstOrDefault();
            if (candidate?.FinishReason == "MAX_TOKENS") return IncompleteResponse();
            var textResult = string.Concat(candidate?.Content?.Parts?.Select(part => part.Text) ?? []);

            if (string.IsNullOrEmpty(textResult))
            {
                return Result<AiSummaryResponse>.Failure(new ApiError { Message = "Failed to generate AI summary." });
            }

            // Remove markdown code block if present
            textResult = textResult.Trim();
            if (textResult.StartsWith("```json"))
            {
                textResult = textResult.Substring(7);
            }
            if (textResult.StartsWith("```"))
            {
                textResult = textResult.Substring(3);
            }
            if (textResult.EndsWith("```"))
            {
                textResult = textResult.Substring(0, textResult.Length - 3);
            }
            textResult = textResult.Trim();

            AiSummaryResponse? resultObj;
            try
            {
                resultObj = AnalystResponseParser.Parse(textResult);
            }
            catch (System.Text.Json.JsonException)
            {
                return IncompleteResponse();
            }
            if (resultObj == null || string.IsNullOrWhiteSpace(resultObj.Summary) ||
                string.IsNullOrWhiteSpace(resultObj.Clothing) || string.IsNullOrWhiteSpace(resultObj.Activity))
            {
                return Result<AiSummaryResponse>.Failure(new ApiError { Message = "Failed to parse AI summary JSON." });
            }

            return Result<AiSummaryResponse>.Success(resultObj);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating AI summary from Gemini.");
            return Result<AiSummaryResponse>.Failure(new ApiError { Message = "An error occurred while communicating with the AI service." });
        }
    }
    private Result<AiSummaryResponse> IncompleteResponse()
    {
        _logger.LogWarning("Gemini returned incomplete or invalid recommendation JSON.");
        return Result<AiSummaryResponse>.Failure(new ApiError
        {
            Code = "INCOMPLETE_AI_RESPONSE",
            Message = "The AI returned an incomplete insight. Please try again."
        });
    }
}
