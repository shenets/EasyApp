using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

using EasyApp.Shared.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace EasyApp.Shared.Services;

public sealed class AiConversationService(
    IAiChatClientFactory clientFactory,
    IConversationHistoryStore historyStore,
    IAiToolCatalog toolCatalog,
    ILogger<AiConversationService> logger)
{
    public async Task<AiChatResponse> RunAsync(
        AiChatRequest request,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Prompt))
        {
            throw new ArgumentException("Prompt is required.", nameof(request));
        }

        if (!AiProviders.IsSupported(request.Provider))
        {
            throw new ArgumentException($"Unsupported AI provider: {request.Provider}", nameof(request));
        }

        var instructions = AiAgentInstructions.Get(request.Profile);
        if (string.Equals(request.Profile, AiAgentProfiles.Chat, StringComparison.OrdinalIgnoreCase))
        {
            instructions += $"\nAvailable internal tools: {string.Join(", ", toolCatalog.Definitions.Select(tool => tool.Name))}.";
        }
        var history = historyStore.Get(request.ConversationId);
        var messages = new List<ChatMessage>(history.Count + 2)
        {
            new(ChatRole.System, instructions)
        };

        messages.AddRange(history.Select(message => new ChatMessage(
            message.Role switch
            {
                "user" => ChatRole.User,
                "assistant" => ChatRole.Assistant,
                _ => ChatRole.User
            },
            message.Content)));
        messages.Add(new ChatMessage(ChatRole.User, request.Prompt));

        var content = await RunBoundedAgentLoopAsync(
            request,
            messages,
            cancellationToken);
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new InvalidOperationException("The AI provider returned an empty response.");
        }

        historyStore.Add(request.ConversationId, new ConversationMessage("user", request.Prompt));
        historyStore.Add(request.ConversationId, new ConversationMessage("assistant", content));
        logger.LogInformation(
            "AI conversation completed with provider {Provider}, profile {Profile}, and duration {DurationMs} ms.",
            request.Provider,
            request.Profile,
            stopwatch.ElapsedMilliseconds);

        return new AiChatResponse(request.ConversationId, content, request.Provider, request.Profile);
    }

    public bool Clear(string conversationId) => historyStore.Remove(conversationId);

    private async Task<string> RunBoundedAgentLoopAsync(
        AiChatRequest request,
        List<ChatMessage> messages,
        CancellationToken cancellationToken)
    {
        const int maxIterations = 3;
        var client = clientFactory.Get(request.Provider);
        var executedTools = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var iteration = 0; iteration < maxIterations; iteration++)
        {
            var response = await client.GetResponseAsync(messages, cancellationToken: cancellationToken);
            var content = response.Text;
            var toolRequest = ParseToolRequest(content);
            if (toolRequest is null || !string.Equals(request.Profile, AiAgentProfiles.Chat, StringComparison.OrdinalIgnoreCase))
            {
                return content;
            }

            if (!executedTools.Add(toolRequest.Name))
            {
                throw new InvalidOperationException($"AI tool '{toolRequest.Name}' was requested more than once.");
            }

            var toolResult = await toolCatalog.ExecuteAsync(
                toolRequest.Name,
                toolRequest.Arguments,
                cancellationToken);
            messages.Add(new ChatMessage(ChatRole.Assistant, content));
            messages.Add(new ChatMessage(
                ChatRole.User,
                $"Tool '{toolRequest.Name}' result (success={toolResult.Succeeded}): {toolResult.Content}"));
        }

        throw new InvalidOperationException("The AI agent exceeded the maximum tool execution iterations.");
    }

    private static ToolRequest? ParseToolRequest(string content)
    {
        var match = Regex.Match(
            content,
            "\\[tool:(?<name>[a-zA-Z0-9._-]+)\\s+(?<arguments>\\{.*?\\})\\]",
            RegexOptions.Singleline | RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            return null;
        }

        try
        {
            var arguments = JsonSerializer.Deserialize<Dictionary<string, string>>(match.Groups["arguments"].Value);
            return arguments is null
                ? null
                : new ToolRequest(match.Groups["name"].Value, arguments);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record ToolRequest(string Name, IReadOnlyDictionary<string, string> Arguments);
}
