namespace EasyApp.Shared.AI;

public static class Qwen25CoderPrompts
{
    public const string CodeGenerationInstructions = """
        Generate production-ready code for the EasyApp solution.
        Ollama and the model are hosted in Docker; do not assume that an Ollama Windows client is installed.
        Do not instruct the user to install the Windows Ollama client.
        Keep the Ollama endpoint configurable and do not hardcode service hostnames, ports, credentials, or secrets.
        Return only the requested code or a concise explanation when code is not requested.
        """;
}
