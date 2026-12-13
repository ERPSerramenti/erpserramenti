using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Assistant;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel principale della vista chat per l'interazione con l'assistente AI.
/// </summary>
/// <param name="chat">Servizio di chat con l'assistente.</param>
public partial class ChatViewModel(AssistantChatService chat) : ViewModelBase, ILoadablePage
{
    /// <summary>
    /// Collezione osservabile dei messaggi nella conversazione.
    /// </summary>
    public ObservableCollection<ChatMessageItem> Messages { get; } = [];

    /// <summary>
    /// Elenco dei suggerimenti predefiniti mostrati all'avvio.
    /// </summary>
    public IReadOnlyList<string> Suggestions { get; } =
    [
        "Cerca il cliente Rossi",
        "Crea un preventivo",
        "Quali listini ci sono?",
        "Mostrami le tipologie di finestra",
        "Aggiungi un nuovo profilo telaio"
    ];

    /// <summary>
    /// Testo inserito dall'utente nella casella di input.
    /// </summary>
    [ObservableProperty]
    public partial string Input { get; set; } = string.Empty;

    /// <summary>
    /// Indica se l'assistente sta elaborando una risposta.
    /// </summary>
    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>
    /// Indica se è presente un'operazione in attesa di conferma.
    /// </summary>
    [ObservableProperty]
    public partial bool HasPending { get; set; }

    /// <summary>
    /// Titolo dell'operazione in attesa di conferma.
    /// </summary>
    [ObservableProperty]
    public partial string PendingTitle { get; set; } = string.Empty;

    /// <summary>
    /// Indica se mostrare i suggerimenti predefiniti.
    /// </summary>
    [ObservableProperty]
    public partial bool ShowSuggestions { get; set; } = true;

    /// <summary>
    /// Argomenti dell'operazione in attesa di conferma.
    /// </summary>
    public ObservableCollection<KeyValuePair<string, string>> PendingArguments { get; } = [];

    /// <summary>
    /// Comando per caricare la pagina e mostrare il messaggio di benvenuto.
    /// </summary>
    [RelayCommand]
    private Task Load()
    {
        if (Messages.Count == 0)
            AddWelcome();

        return Task.CompletedTask;
    }

    /// <summary>
    /// Comando per inviare il messaggio dell'utente all'assistente.
    /// </summary>
    [RelayCommand]
    private async Task Send()
    {
        var testo = Input.Trim();
        if (string.IsNullOrEmpty(testo) || IsBusy || HasPending)
            return;

        Input = string.Empty;
        Messages.Add(new ChatMessageItem(true, testo));
        ShowSuggestions = false;

        await RunAsync(() => chat.SendAsync(testo, CancellationToken.None));
    }

    /// <summary>
    /// Comando per inviare un suggerimento predefinito.
    /// </summary>
    /// <param name="text">Il testo del suggerimento da inviare.</param>
    [RelayCommand]
    private async Task SendSuggestion(string text)
    {
        Input = text;
        await Send();
    }

    /// <summary>
    /// Comando per confermare l'operazione in attesa.
    /// </summary>
    [RelayCommand]
    private async Task Confirm()
    {
        if (!HasPending)
            return;

        Messages.Add(new ChatMessageItem(true, "Confermo."));
        HasPending = false;
        PendingArguments.Clear();

        await RunAsync(() => chat.ConfirmAsync(true, CancellationToken.None));
    }

    /// <summary>
    /// Comando per annullare l'operazione in attesa.
    /// </summary>
    [RelayCommand]
    private async Task Cancel()
    {
        if (!HasPending)
            return;

        Messages.Add(new ChatMessageItem(true, "Annulla."));
        HasPending = false;
        PendingArguments.Clear();

        await RunAsync(() => chat.ConfirmAsync(false, CancellationToken.None));
    }

    /// <summary>
    /// Comando per avviare una nuova conversazione, resettando lo stato.
    /// </summary>
    [RelayCommand]
    private void NewConversation()
    {
        chat.Reset();
        Messages.Clear();
        HasPending = false;
        PendingArguments.Clear();
        ShowSuggestions = true;
        Input = string.Empty;
        AddWelcome();
    }

    private void AddWelcome()
    {
        Messages.Add(new ChatMessageItem(
            false,
            "Ciao! Dimmi cosa vuoi fare: cercare un cliente, preparare un preventivo, creare un listino, una tipologia o un profilo…"));
    }

    private async Task RunAsync(Func<Task<AssistantReply>> action)
    {
        IsBusy = true;
        try
        {
            var reply = await action();

            if (!string.IsNullOrEmpty(reply.Text))
                Messages.Add(new ChatMessageItem(false, MarkdownText.ToPlain(reply.Text)));

            if (reply.Pending is not null)
            {
                PendingTitle = reply.Pending.Title;
                PendingArguments.Clear();
                foreach (var arg in reply.Pending.Arguments)
                    PendingArguments.Add(arg);

                HasPending = true;
            }
        }
        catch (Exception ex)
        {
            Messages.Add(new ChatMessageItem(false, ex.Message, IsError: true));
        }
        finally
        {
            IsBusy = false;
        }
    }
}
