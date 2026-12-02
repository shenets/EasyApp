using EasyApp.Shared.AI;
using EasyApp.Shared.Services;
using Microsoft.AspNetCore.Mvc;

namespace EasyApp.Server.Controllers;

[ApiController]
[Route("api/ai/chat")]
public sealed class AiChatController(AiConversationService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(AiChatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AiChatResponse>> RunAsync(
        [FromBody] AiChatRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            ValidateRequest(request);
            return Ok(await service.RunAsync(request, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid AI chat request.",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (HttpRequestException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Title = "AI provider is unavailable.",
                Detail = exception.Message,
                Status = StatusCodes.Status503ServiceUnavailable
            });
        }
    }

    [HttpDelete("{conversationId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Clear(string conversationId)
    {
        if (string.IsNullOrWhiteSpace(conversationId) || conversationId.Length > 128)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid conversation id.",
                Detail = "ConversationId must contain between 1 and 128 characters.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        service.Clear(conversationId);
        return NoContent();
    }

    private static void ValidateRequest(AiChatRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.ConversationId) || request.ConversationId.Length > 128)
        {
            throw new ArgumentException("ConversationId must contain between 1 and 128 characters.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.Prompt) || request.Prompt.Length > 32_000)
        {
            throw new ArgumentException("Prompt must contain between 1 and 32000 characters.", nameof(request));
        }

        if (!AiProviders.IsSupported(request.Provider))
        {
            throw new ArgumentException("Provider must be either 'openai' or 'ollama'.", nameof(request));
        }

        if (!string.Equals(request.Profile, AiAgentProfiles.Chat, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(request.Profile, AiAgentProfiles.CodeGeneration, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Profile must be either 'chat' or 'code-generation'.", nameof(request));
        }
    }
}
