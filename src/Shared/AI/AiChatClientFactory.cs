using Microsoft.Extensions.AI;

namespace EasyApp.Shared.AI;

public interface IAiChatClientFactory
{
    IChatClient Get(string provider);
}

public sealed class AiChatClientFactory(
    Func<IChatClient> openAiClientFactory,
    Func<IChatClient> ollamaClientFactory) : IAiChatClientFactory
{
    public IChatClient Get(string provider) => provider.ToLowerInvariant() switch
    {
        AiProviders.OpenAi => openAiClientFactory(),
        AiProviders.Ollama => ollamaClientFactory(),
        _ => throw new ArgumentException($"Unsupported AI provider: {provider}", nameof(provider))
    };
}
