using Microsoft.Agents.AI;

namespace EasyApp.Shared.Services;

public sealed class AiCodeGenerationService(AIAgent agent)
{
    public async Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var response = await agent.RunAsync(prompt, cancellationToken: cancellationToken);
        return response.Text;
    }
}
