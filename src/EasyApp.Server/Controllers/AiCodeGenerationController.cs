using EasyApp.Shared.Services;
using Microsoft.AspNetCore.Mvc;

namespace EasyApp.Server.Controllers;

[ApiController]
[Route("api/ai/code-generation")]
public sealed class AiCodeGenerationController(AiCodeGenerationService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(CodeGenerationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CodeGenerationResponse>> GenerateAsync(
        [FromBody] CodeGenerationRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Prompt))
        {
            return BadRequest("Prompt is required.");
        }

        var code = await service.GenerateAsync(request.Prompt, cancellationToken);
        return Ok(new CodeGenerationResponse(code));
    }
}

public sealed record CodeGenerationRequest(string Prompt);

public sealed record CodeGenerationResponse(string Content);
