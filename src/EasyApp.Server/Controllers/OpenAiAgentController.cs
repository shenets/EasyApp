using EasyApp.Shared.Services;
using Microsoft.AspNetCore.Mvc;

namespace EasyApp.Server.Controllers;

[ApiController]
[Route("api/ai/openai")]
public sealed class OpenAiAgentController(OpenAiAgentService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(OpenAiAgentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OpenAiAgentResponse>> RunAsync(
        [FromBody] OpenAiAgentRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Prompt))
        {
            return BadRequest("Prompt is required.");
        }

        var content = await service.RunAsync(request.Prompt, cancellationToken);
        return Ok(new OpenAiAgentResponse(content));
    }
}

public sealed record OpenAiAgentRequest(string Prompt);

public sealed record OpenAiAgentResponse(string Content);
