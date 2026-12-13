using System.ComponentModel;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using ErpSerramenti.Desktop.ViewModels;

namespace ErpSerramenti.Desktop.Views;

/// <summary>
/// Vista della chat per l'interazione con l'assistente AI.
/// </summary>
public partial class ChatView : UserControl
{
    private ChatViewModel? _vm;

    /// <summary>
    /// Inizializza i componenti della vista.
    /// </summary>
    public ChatView()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_vm is not null)
        {
            _vm.Messages.CollectionChanged -= OnMessagesCollectionChanged;
            _vm.PropertyChanged -= OnViewModelPropertyChanged;
        }

        if (DataContext is ChatViewModel vm)
        {
            _vm = vm;
            _vm.Messages.CollectionChanged += OnMessagesCollectionChanged;
            _vm.PropertyChanged += OnViewModelPropertyChanged;
        }
        else
        {
            _vm = null;
        }
    }

    private void OnMessagesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
        {
            Dispatcher.UIThread.Post(
                () => MessagesScroll.ScrollToEnd(),
                DispatcherPriority.Background);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ChatViewModel.HasPending) or nameof(ChatViewModel.IsBusy))
        {
            Dispatcher.UIThread.Post(
                () => MessagesScroll.ScrollToEnd(),
                DispatcherPriority.Background);
        }
    }
}
