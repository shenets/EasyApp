using Microsoft.Agents.AI;

namespace EasyApp.Shared.Services;

public sealed class OpenAiAgentService(AIAgent agent)
{
    public async Task<string> RunAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var response = await agent.RunAsync(prompt, cancellationToken: cancellationToken);
        return response.Text;
    }
}
