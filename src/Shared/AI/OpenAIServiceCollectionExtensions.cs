using System.ClientModel;

using EasyApp.Shared.Services;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenAI;
using OpenAI.Chat;
using OllamaSharp;

namespace EasyApp.Shared.AI;

public static class OpenAIServiceCollectionExtensions
{
    public static IServiceCollection AddOpenAIAgent(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<ChatClient>(serviceProvider =>
        {
            var apiKey = configuration["OpenAI:ApiKey"]
                ?? throw new InvalidOperationException("OpenAI:ApiKey is required.");
            var model = configuration["OpenAI:Model"]
                ?? throw new InvalidOperationException("OpenAI:Model is required.");
            var endpoint = configuration["OpenAI:Endpoint"];
            var options = endpoint is null
                ? null
                : new OpenAIClientOptions { Endpoint = new Uri(endpoint) };
            return new ChatClient(model, new ApiKeyCredential(apiKey), options);
        });

        services.AddSingleton<OpenAiAgentService>(serviceProvider =>
        {
            var agent = new ChatClientAgent(
                serviceProvider.GetRequiredService<ChatClient>().AsIChatClient(),
                "OpenAIAgent",
                "Answers user prompts using OpenAI",
                AiAgentInstructions.Chat);

            return new OpenAiAgentService(agent);
        });

        services.AddSingleton<IAiChatClientFactory>(serviceProvider =>
            new AiChatClientFactory(
                () => serviceProvider.GetRequiredService<ChatClient>().AsIChatClient(),
                () => serviceProvider.GetRequiredService<OllamaApiClient>()));

        return services;
    }
}
