# AI configuration

The server supports the `openai` and `ollama` providers through the chat endpoint.

## Ollama

Configure these non-secret settings in `appsettings.Development.json` or environment variables:

- `Ollama__BaseUrl` — Ollama HTTP endpoint. Use `http://localhost:11434` when the Docker port is published to the host. Use the Docker service name when the API runs in the same Docker network.
- `Ollama__Model` — model name, for example `qwen2.5-coder:1.5b`.

## OpenAI

Configure the model and secret outside committed configuration:

- `OpenAI__Model` — model name.
- `OpenAI__Endpoint` — optional custom endpoint, such as an Azure OpenAI endpoint.
- `OpenAI__ApiKey` — API key stored in User Secrets, an environment variable, or the approved secret store. Never commit it to JSON, source code, logs, or requests.

## AI file tool

`AiTools__FileRoot` defines the root directory available to the read-only `file.read` tool. Paths outside this directory are rejected and files larger than 128 KB are rejected.

The chat history is stored in process memory. It is limited to 20 messages per conversation, 1,000 conversations, and a 30-minute inactivity lifetime. It is lost when the server restarts and is not shared between server replicas.
