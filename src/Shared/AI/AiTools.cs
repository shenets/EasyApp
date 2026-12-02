using Microsoft.Extensions.Configuration;

namespace EasyApp.Shared.AI;

public sealed record AiToolDefinition(string Name, string Description);

public sealed record AiToolResult(bool Succeeded, string Content)
{
    public static AiToolResult Success(string content) => new(true, content);

    public static AiToolResult Failure(string content) => new(false, content);
}

public interface IAiTool
{
    AiToolDefinition Definition { get; }

    Task<AiToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken = default);
}

public interface IAiToolCatalog
{
    IReadOnlyList<AiToolDefinition> Definitions { get; }

    Task<AiToolResult> ExecuteAsync(
        string name,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken = default);
}

public sealed class AiToolCatalog(IEnumerable<IAiTool> tools) : IAiToolCatalog
{
    private static readonly TimeSpan ToolTimeout = TimeSpan.FromSeconds(10);
    private const int MaxResultLength = 128 * 1024;
    private readonly IReadOnlyDictionary<string, IAiTool> tools = tools
        .ToDictionary(tool => tool.Definition.Name, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<AiToolDefinition> Definitions =>
        tools.Values.Select(tool => tool.Definition).ToArray();

    public Task<AiToolResult> ExecuteAsync(
        string name,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken = default)
    {
        if (!tools.TryGetValue(name, out var tool))
        {
            return Task.FromResult(AiToolResult.Failure("Unknown AI tool."));
        }

        return ExecuteWithLimitsAsync(tool, arguments, cancellationToken);
    }

    private static async Task<AiToolResult> ExecuteWithLimitsAsync(
        IAiTool tool,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ToolTimeout);

        var result = await tool.ExecuteAsync(arguments, timeout.Token);
        return result.Content.Length <= MaxResultLength
            ? result
            : AiToolResult.Failure("The tool result exceeded the allowed size.");
    }
}

public sealed class ApplicationInfoTool : IAiTool
{
    public AiToolDefinition Definition { get; } = new(
        "application.info",
        "Returns non-sensitive information about the EasyApp application.");

    public Task<AiToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(AiToolResult.Success("EasyApp backend API with OpenAI and Ollama provider support."));
    }
}

public sealed class AllowedFileReadTool(IConfiguration configuration) : IAiTool
{
    private const int MaxFileSize = 128 * 1024;
    private readonly string rootPath = Path.GetFullPath(
        configuration["AiTools:FileRoot"] ?? Path.Combine(AppContext.BaseDirectory, "AiFiles"));

    public AiToolDefinition Definition { get; } = new(
        "file.read",
        "Reads a UTF-8 text file located below the configured AI tools file root.");

    public async Task<AiToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken = default)
    {
        if (!arguments.TryGetValue("path", out var relativePath) || string.IsNullOrWhiteSpace(relativePath))
        {
            return AiToolResult.Failure("The path argument is required.");
        }

        var fullPath = Path.GetFullPath(Path.Combine(rootPath, relativePath));
        if (!fullPath.StartsWith(rootPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return AiToolResult.Failure("The requested path is outside the allowed file root.");
        }

        if (!File.Exists(fullPath))
        {
            return AiToolResult.Failure("The requested file was not found.");
        }

        var fileInfo = new FileInfo(fullPath);
        if (fileInfo.Length > MaxFileSize)
        {
            return AiToolResult.Failure($"The file cannot exceed {MaxFileSize} bytes.");
        }

        return AiToolResult.Success(await File.ReadAllTextAsync(fullPath, cancellationToken));
    }
}


