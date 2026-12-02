namespace EasyApp.Shared.AI;

public static class AiProviders
{
    public const string OpenAi = "openai";
    public const string Ollama = "ollama";

    public static bool IsSupported(string provider) =>
        string.Equals(provider, OpenAi, StringComparison.OrdinalIgnoreCase)
        || string.Equals(provider, Ollama, StringComparison.OrdinalIgnoreCase);
}

public static class AiAgentProfiles
{
    public const string Chat = "chat";
    public const string CodeGeneration = "code-generation";
}

public sealed record AiChatRequest(
    string ConversationId,
    string Prompt,
    string Provider = AiProviders.OpenAi,
    string Profile = AiAgentProfiles.Chat);

public sealed record AiChatResponse(
    string ConversationId,
    string Content,
    string Provider,
    string Profile);
