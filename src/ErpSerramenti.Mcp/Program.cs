using ErpSerramenti.Application;
using ErpSerramenti.Application.Assistant;
using ErpSerramenti.Infrastructure;
using ErpSerramenti.Infrastructure.Persistence;
using ErpSerramenti.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

var options = DatabaseSetup.Load();
if (options is null)
{
    await Console.Error.WriteLineAsync(
        "ErpSerramenti non è ancora configurato: apri prima il programma e completa il primo avvio.");
    return 1;
}

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Logging.SetMinimumLevel(LogLevel.Warning);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(options);
builder.Services.AddSingleton<IAssistantNavigator, NoScreenNavigator>();

var holder = new ServiceProviderHolder();

List<McpServerTool> tools;
using (var metadataProvider = builder.Services.BuildServiceProvider())
using (var scope = metadataProvider.CreateScope())
{
    var registry = scope.ServiceProvider.GetRequiredService<AssistantToolRegistry>();
    tools = registry.All
        .Where(t => t.Area != AssistantAreas.Navigation)
        .Select(tool => McpServerTool.Create(
            new ScopedToolFunction(tool.Function, holder),
            new McpServerToolCreateOptions
            {
                Name = tool.Name,
                Description = tool.Function.Description,
                ReadOnly = tool.Kind == AssistantToolKind.Read,
                Destructive = false,
                Idempotent = tool.Kind == AssistantToolKind.Read,
                OpenWorld = false,
            }))
        .ToList();
}

builder.Services
    .AddMcpServer(o => o.ServerInfo = new() { Name = "erpserramenti", Version = "1.0.0" })
    .WithStdioServerTransport()
    .WithTools(tools);

var app = builder.Build();
holder.Provider = app.Services;
await app.RunAsync();
return 0;
