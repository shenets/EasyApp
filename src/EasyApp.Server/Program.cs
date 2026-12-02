using EasyApp.Shared.AI;
using EasyApp.Shared.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddControllers();
builder.Services.AddOllamaAgent(builder.Configuration);
builder.Services.AddOpenAIAgent(builder.Configuration);
builder.Services.AddSingleton<IConversationHistoryStore, InMemoryConversationHistoryStore>();
builder.Services.AddSingleton<IAiTool, ApplicationInfoTool>();
builder.Services.AddSingleton<IAiTool, AllowedFileReadTool>();
builder.Services.AddSingleton<IAiToolCatalog, AiToolCatalog>();
builder.Services.AddScoped<AiConversationService>();

var app = builder.Build();

app.MapDefaultEndpoints();
app.MapControllers();

app.Run();
