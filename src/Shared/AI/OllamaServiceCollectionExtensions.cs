using EasyApp.Shared.Services;
using Microsoft.Agents.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OllamaSharp;

namespace EasyApp.Shared.AI;

public static class OllamaServiceCollectionExtensions
{
    public static IServiceCollection AddOllamaAgent(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<OllamaApiClient>(serviceProvider =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var baseUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
            var model = configuration["Ollama:Model"] ?? throw new InvalidOperationException("Ollama:Model is required.");
            return new OllamaApiClient(new Uri(baseUrl), model);
        });

        services.AddSingleton<AIAgent>(serviceProvider =>
            new ChatClientAgent(
                serviceProvider.GetRequiredService<OllamaApiClient>(),
                "CodeGenerationAgent",
                "Generates production-ready code",
                AiAgentInstructions.CodeGeneration));

        services.AddSingleton<AiCodeGenerationService>();
        return services;
    }
}
