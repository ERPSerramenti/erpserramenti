using Microsoft.Extensions.AI;
using ErpSerramenti.Application.Assistant;
using ErpSerramenti.Application.Abstractions;
using Xunit;

namespace ErpSerramenti.Tests.Application;

/// <summary>
/// Test unitari per <see cref="AssistantChatService"/>.
/// </summary>
public class AssistantChatServiceTests
{
    private static readonly DateTimeOffset FixedNow = new(2025, 1, 15, 10, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Verifica che una risposta testuale semplice restituisca il testo e nessun pending.
    /// </summary>
    [Fact]
    public async Task Send_TextOnly_ReturnsText()
    {
        var responses = new Queue<ChatResponse>([
            new ChatResponse(new ChatMessage(ChatRole.Assistant, "ciao"))
        ]);
        var client = new ScriptedChatClient(responses);
        var sut = CreateSut(client);

        var reply = await sut.SendAsync("salve", CancellationToken.None);

        Assert.Equal("ciao", reply.Text);
        Assert.Null(reply.Pending);
    }

    /// <summary>
    /// Verifica che una chiamata a strumento di lettura venga eseguita automaticamente
    /// e che il servizio continui con la risposta successiva.
    /// </summary>
    [Fact]
    public async Task Send_ReadTool_RunsAndContinues()
    {
        var responses = new Queue<ChatResponse>([
            new ChatResponse(new ChatMessage(ChatRole.Assistant, [
                new FunctionCallContent("c1", "find", new Dictionary<string, object?> { ["text"] = "Ros" })
            ])),
            new ChatResponse(new ChatMessage(ChatRole.Assistant, "fatto"))
        ]);
        var client = new ScriptedChatClient(responses);
        var sut = CreateSut(client);

        var reply = await sut.SendAsync("cerca", CancellationToken.None);

        Assert.Equal("fatto", reply.Text);
        Assert.Null(reply.Pending);
        Assert.Equal(2, client.CallCount);
    }

    /// <summary>
    /// Verifica che una chiamata a strumento di scrittura chieda conferma,
    /// e che dopo <see cref="AssistantChatService.ConfirmAsync"/> lo strumento venga eseguito.
    /// </summary>
    [Fact]
    public async Task Send_WriteTool_AsksConfirmation_ThenRunsOnConfirm()
    {
        var responses = new Queue<ChatResponse>([
            new ChatResponse(new ChatMessage(ChatRole.Assistant, [
                new FunctionCallContent("c1", "create", new Dictionary<string, object?> { ["name"] = "Rossi" })
            ])),
            new ChatResponse(new ChatMessage(ChatRole.Assistant, "creato!"))
        ]);
        var client = new ScriptedChatClient(responses);
        var provider = new FakeProvider();
        var sut = CreateSut(client, provider);

        var reply = await sut.SendAsync("crea cliente", CancellationToken.None);

        Assert.NotNull(reply.Pending);
        Assert.Equal("create", reply.Pending!.ToolName);
        Assert.Empty(provider.Created);
        Assert.True(sut.HasPendingConfirmation);

        var confirmed = await sut.ConfirmAsync(true, CancellationToken.None);

        Assert.Contains("Rossi", provider.Created);
        Assert.Equal("creato!", confirmed.Text);
        Assert.False(sut.HasPendingConfirmation);
    }

    /// <summary>
    /// Verifica che confermando con <c>false</c> lo strumento non venga eseguito
    /// e che venga restituita la seconda risposta dalla coda.
    /// </summary>
    [Fact]
    public async Task Cancel_DoesNotRunTool()
    {
        var responses = new Queue<ChatResponse>([
            new ChatResponse(new ChatMessage(ChatRole.Assistant, [
                new FunctionCallContent("c1", "create", new Dictionary<string, object?> { ["name"] = "Rossi" })
            ])),
            new ChatResponse(new ChatMessage(ChatRole.Assistant, "creato!"))
        ]);
        var client = new ScriptedChatClient(responses);
        var provider = new FakeProvider();
        var sut = CreateSut(client, provider);

        await sut.SendAsync("crea cliente", CancellationToken.None);

        var reply = await sut.ConfirmAsync(false, CancellationToken.None);

        Assert.Empty(provider.Created);
        Assert.Equal("creato!", reply.Text);
    }

    /// <summary>
    /// Verifica che chiamare <see cref="AssistantChatService.SendAsync"/> mentre è presente
    /// una conferma pendente lanci <see cref="InvalidOperationException"/>.
    /// </summary>
    [Fact]
    public async Task Send_WhilePending_Throws()
    {
        var responses = new Queue<ChatResponse>([
            new ChatResponse(new ChatMessage(ChatRole.Assistant, [
                new FunctionCallContent("c1", "create", new Dictionary<string, object?> { ["name"] = "Rossi" })
            ]))
        ]);
        var client = new ScriptedChatClient(responses);
        var sut = CreateSut(client);

        await sut.SendAsync("crea cliente", CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.SendAsync("altra cosa", CancellationToken.None));
    }

    private static AssistantChatService CreateSut(
        IChatClient client,
        FakeProvider? provider = null)
    {
        provider ??= new FakeProvider();
        var settings = new AiSettingsService(
            new FakeStore(),
            new FakeSecrets(),
            new FakeFactory(client));
        var registry = new AssistantToolRegistry([provider]);
        var clock = new FakeClock();
        return new AssistantChatService(settings, registry, clock);
    }

    private sealed class FakeStore : IAiSettingsStore
    {
        /// <summary>
        /// Restituisce le impostazioni predefinite.
        /// </summary>
        public Task<AiSettings> LoadAsync(CancellationToken ct) =>
            Task.FromResult(AiSettings.Default);

        /// <summary>
        /// Non fa nulla.
        /// </summary>
        public Task SaveAsync(AiSettings s, CancellationToken ct) =>
            Task.CompletedTask;
    }

    private sealed class FakeSecrets : ISecretStore
    {
        /// <summary>
        /// Restituisce sempre <c>null</c>.
        /// </summary>
        public Task<string?> GetAsync(string key, CancellationToken ct) =>
            Task.FromResult<string?>(null);

        /// <summary>
        /// Non fa nulla.
        /// </summary>
        public Task SetAsync(string key, string value, CancellationToken ct) =>
            Task.CompletedTask;

        /// <summary>
        /// Non fa nulla.
        /// </summary>
        public Task DeleteAsync(string key, CancellationToken ct) =>
            Task.CompletedTask;
    }

    private sealed class FakeClock : IClock
    {
        /// <summary>
        /// Restituisce una data/ora fissa per i test deterministici.
        /// </summary>
        public DateTimeOffset Now => FixedNow;
    }

    private sealed class FakeFactory : IAiChatClientFactory
    {
        private readonly IChatClient _client;

        public FakeFactory(IChatClient client) => _client = client;

        /// <summary>
        /// Restituisce sempre lo stesso <see cref="IChatClient"/> passato al costruttore.
        /// </summary>
        public IChatClient Create(AiProviderKind provider, AiSettings settings, string? apiKey) => _client;
    }

    private sealed class ScriptedChatClient : IChatClient
    {
        private readonly Queue<ChatResponse> _responses;

        /// <summary>
        /// Numero di volte che <see cref="GetResponseAsync"/> è stato chiamato.
        /// </summary>
        public int CallCount { get; private set; }

        public ScriptedChatClient(Queue<ChatResponse> responses) => _responses = responses;

        /// <summary>
        /// Restituisce in ordine le risposte dalla coda.
        /// </summary>
        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> chatMessages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(_responses.Dequeue());
        }

        /// <summary>
        /// Non supportato nei test.
        /// </summary>
        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> chatMessages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        /// <summary>
        /// Restituisce <c>null</c>.
        /// </summary>
        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        /// <summary>
        /// Non fa nulla.
        /// </summary>
        public void Dispose() { }
    }

    private sealed class FakeProvider : IAssistantToolProvider
    {
        /// <summary>
        /// Lista dei nomi creati tramite lo strumento "create".
        /// </summary>
        public List<string> Created { get; } = [];

        /// <summary>
        /// Restituisce due strumenti: "find" (Read) e "create" (Write) nell'area clienti.
        /// </summary>
        public IEnumerable<AssistantTool> GetTools()
        {
            yield return new AssistantTool(
                AIFunctionFactory.Create(
                    (string text) => "trovato " + text,
                    "find"),
                AssistantToolKind.Read,
                AssistantAreas.Customers);

            yield return new AssistantTool(
                AIFunctionFactory.Create(
                    (string name) => { Created.Add(name); return "creato"; },
                    "create",
                    "Crea un cliente"),
                AssistantToolKind.Write,
                AssistantAreas.Customers);
        }
    }
}
