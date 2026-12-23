using HireFlow.Api.Domain;
using HireFlow.Api.Dtos;
using HireFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HireFlow.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Candidate)]
[Route("api/v1/resume-assistant")]
public class ResumeAssistantController(ResumeAssistant assistant, ILogger<ResumeAssistantController> logger) : ControllerBase
{
    public const string RateLimit = "resume-assistant";

    [HttpPost]
    [EnableRateLimiting(RateLimit)]
    public async Task<ActionResult<AssistResult>> Suggest(AssistRequest request, CancellationToken cancellation)
    {
        if (!assistant.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "AI suggestions are not set up on this server yet.");

        try
        {
            var suggestion = await assistant.Suggest(request, cancellation);
            if (suggestion.Length > 0) return new AssistResult(suggestion);
            logger.LogWarning("OpenAI returned no text");
        }
        catch (HttpRequestException e)
        {
            logger.LogWarning(e, "OpenAI request failed with status {Status}", e.StatusCode);
        }
        catch (TaskCanceledException e) when (!cancellation.IsCancellationRequested)
        {
            logger.LogWarning(e, "OpenAI request timed out");
        }
        return StatusCode(StatusCodes.Status502BadGateway, "The AI service did not return a suggestion. Please try again.");
    }
}
