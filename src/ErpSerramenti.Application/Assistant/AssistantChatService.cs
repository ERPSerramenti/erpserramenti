using ErpSerramenti.Application.Abstractions;
using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Servizio di conversazione con l'assistente AI.
/// Gestisce lo storico dei messaggi, l'esecuzione degli strumenti e la conferma
/// delle operazioni di scrittura prima della loro esecuzione.
/// </summary>
/// <param name="settings">Servizio per il caricamento delle impostazioni AI e la creazione del client.</param>
/// <param name="registry">Registro degli strumenti disponibili per l'assistente.</param>
/// <param name="clock">Servizio orologio per ottenere la data corrente.</param>
public sealed class AssistantChatService(
    AiSettingsService settings,
    AssistantToolRegistry registry,
    IClock clock)
{
    private const int LocalHistoryMaxChars = 18000;

    private readonly List<ChatMessage> _history = [];
    private readonly HashSet<string> _areas = new(StringComparer.OrdinalIgnoreCase);

    private FunctionCallContent? _pendingCall;
    private AssistantTool? _pendingTool;
    private List<AIContent>? _pendingResults;

    /// <summary>
    /// Indica se è presente un'azione in attesa di conferma da parte dell'utente.
    /// </summary>
    public bool HasPendingConfirmation => _pendingCall is not null;

    /// <summary>
    /// Resetta completamente lo stato della conversazione: storico, aree e azioni in sospeso.
    /// </summary>
    public void Reset()
    {
        _history.Clear();
        _areas.Clear();
        _pendingCall = null;
        _pendingTool = null;
        _pendingResults = null;
    }

    /// <summary>
    /// Invia un messaggio di testo all'assistente e ottiene la risposta.
    /// </summary>
    /// <param name="text">Il testo inviato dall'utente.</param>
    /// <param name="cancellationToken">Token di annullamento.</param>
    /// <returns>La risposta dell'assistente, eventualmente con un'azione in attesa di conferma.</returns>
    /// <exception cref="InvalidOperationException">Lanciata se c'è già una conferma in sospeso.</exception>
    public async Task<AssistantReply> SendAsync(string text, CancellationToken ct)
    {
        if (HasPendingConfirmation)
            throw new InvalidOperationException("Rispondi prima alla conferma in sospeso.");

        foreach (var area in AssistantAreaSelector.Select(text))
            _areas.Add(area);

        if (_history.Count == 0)
            _history.Add(new ChatMessage(ChatRole.System, SystemPrompt()));

        _history.Add(new ChatMessage(ChatRole.User, text));

        return await RunAsync(ct);
    }

    /// <summary>
    /// Conferma o annulla l'azione in attesa e continua la conversazione.
    /// </summary>
    /// <param name="approved">Se <c>true</c> esegue lo strumento, altrimenti annulla.</param>
    /// <param name="cancellationToken">Token di annullamento.</param>
    /// <returns>La risposta dell'assistente dopo la risoluzione della conferma.</returns>
    /// <exception cref="InvalidOperationException">Lanciata se non c'è nessuna conferma in sospeso.</exception>
    public async Task<AssistantReply> ConfirmAsync(bool approved, CancellationToken ct)
    {
        if (_pendingCall is null || _pendingTool is null)
            throw new InvalidOperationException("Nessuna conferma in sospeso.");

        var call = _pendingCall;
        var tool = _pendingTool;

        FunctionResultContent result;
        if (approved)
        {
            result = await InvokeToolAsync(tool, call, ct);
        }
        else
        {
            result = new FunctionResultContent(call.CallId, "L'utente ha annullato l'operazione: non è stata eseguita.");
        }

        _pendingResults!.Add(result);
        _history.Add(new ChatMessage(ChatRole.Tool, _pendingResults));

        _pendingCall = null;
        _pendingTool = null;
        _pendingResults = null;

        return await RunAsync(ct);
    }

    private async Task<AssistantReply> RunAsync(CancellationToken ct)
    {
        // I modelli locali hanno un contesto piccolo (16k token): si tolgono gli scambi più vecchi.
        var current = await settings.LoadAsync(ct);
        if (current.Provider == AiProviderKind.Local)
            ChatHistoryTrimmer.Trim(_history, LocalHistoryMaxChars);

        var mark = _history.Count;
        try
        {
            return await RunLoopAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            // Se la chiamata all'AI fallisce a metà, toglie i messaggi incompleti
            // (chiamate a funzioni senza risultato) così la conversazione resta valida.
            _history.RemoveRange(mark, _history.Count - mark);
            _pendingCall = null;
            _pendingTool = null;
            _pendingResults = null;
            throw new InvalidOperationException(AiErrorMessages.Describe(ex, current.Provider, current), ex);
        }
    }

    private async Task<AssistantReply> RunLoopAsync(CancellationToken ct)
    {
        var aiSettings = await settings.LoadAsync(ct);
        using var client = await settings.CreateClientAsync(ct);

        var tools = aiSettings.Provider == AiProviderKind.Local
            ? registry.ForAreas(_areas)
            : registry.All;

        var options = new ChatOptions
        {
            Tools = tools.Select(t => (AITool)t.Function).ToList()
        };

        for (var i = 0; i < 8; i++)
        {
            var response = await client.GetResponseAsync(_history, options, ct);
            _history.AddRange(response.Messages);

            var calls = response.Messages
                .SelectMany(m => m.Contents)
                .OfType<FunctionCallContent>()
                .ToList();

            if (calls.Count == 0)
                return new AssistantReply(
                    string.IsNullOrEmpty(response.Text) ? "Fatto." : response.Text,
                    null);

            var results = new List<AIContent>();
            FunctionCallContent? pendingCall = null;
            AssistantTool? pendingTool = null;

            foreach (var call in calls)
            {
                var tool = registry.Find(call.Name);
                if (tool is null)
                {
                    results.Add(new FunctionResultContent(call.CallId, "Funzione sconosciuta."));
                    continue;
                }

                if (tool.RequiresConfirmation)
                {
                    if (pendingCall is null)
                    {
                        pendingCall = call;
                        pendingTool = tool;
                    }
                    else
                    {
                        results.Add(new FunctionResultContent(call.CallId, "Non eseguita: conferma una modifica alla volta."));
                    }
                }
                else
                {
                    var result = await InvokeToolAsync(tool, call, ct);
                    results.Add(result);
                }
            }

            if (pendingCall is not null && pendingTool is not null)
            {
                _pendingCall = pendingCall;
                _pendingTool = pendingTool;
                _pendingResults = results;

                return new AssistantReply(
                    response.Text ?? string.Empty,
                    new PendingAction(
                        pendingTool.Name,
                        pendingTool.Function.Description,
                        AssistantArgumentFormatter.Format(pendingTool.Function, pendingCall.Arguments)));
            }

            _history.Add(new ChatMessage(ChatRole.Tool, results));
        }

        return new AssistantReply(
            "Mi sono fermato: la richiesta richiede troppi passaggi. Prova a dividerla.",
            null);
    }

    private static async Task<FunctionResultContent> InvokeToolAsync(
        AssistantTool tool,
        FunctionCallContent call,
        CancellationToken ct)
    {
        try
        {
            var result = await tool.Function.InvokeAsync(
                new AIFunctionArguments(call.Arguments ?? new Dictionary<string, object?>()),
                ct);
            return new FunctionResultContent(call.CallId, result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new FunctionResultContent(call.CallId, "Errore: " + ex.Message);
        }
    }

    private string SystemPrompt()
    {
        var date = clock.Now.ToString("dddd d MMMM yyyy", new System.Globalization.CultureInfo("it-IT"));
        return $"Sei l'assistente di ErpSerramenti, il gestionale per serramentisti. Oggi è {date}. Rispondi in italiano, in modo breve e chiaro, con testo semplice senza tabelle. Usa sempre le funzioni per leggere o modificare i dati: non inventare mai codici, id, prezzi o clienti. Se mancano dati obbligatori chiedili all'utente. Per le modifiche il programma chiede conferma all'utente da solo: chiama direttamente la funzione senza chiedere tu conferma. Gli id servono solo alle funzioni: all'utente mostra codici e nomi. Se l'utente vuole vedere un elenco completo o lavorare a mano, apri la schermata giusta con open_screen.";
    }
}
