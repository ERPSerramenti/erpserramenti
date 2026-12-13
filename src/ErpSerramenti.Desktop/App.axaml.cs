using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using ErpSerramenti.Application;
using ErpSerramenti.Desktop.Services;
using ErpSerramenti.Desktop.ViewModels;
using ErpSerramenti.Desktop.Views;
using ErpSerramenti.Infrastructure;
using ErpSerramenti.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ErpSerramenti.Desktop;

public partial class App : Avalonia.Application
{
    private IHost? _host;
    private IServiceScope? _scope;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Dispatcher.UIThread.UnhandledException += OnUiUnhandledException;

            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    ErrorLog.Write(ex, "AppDomain");
                }
            };

            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                ErrorLog.Write(e.Exception, "Task");
                e.SetObserved();
            };

            // La scelta del database fatta al primo avvio sta nel file dell'utente.
            var saved = DatabaseSetup.Load();
            if (saved is null)
            {
                // Primo avvio: si chiede dove tenere i dati, proponendo quello di appsettings.json se c'è.
                var suggested = new ConfigurationBuilder()
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: true)
                    .Build()
                    .GetSection(DatabaseOptions.SectionName)
                    .Get<DatabaseOptions>();

                var choice = new DatabaseChoiceViewModel(suggested);
                var window = new DatabaseChoiceWindow { DataContext = choice };
                desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                window.Closed += (_, _) =>
                {
                    if (choice.Result is null)
                    {
                        desktop.Shutdown();
                        return;
                    }

                    StartMain(desktop, choice.Result);
                    desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
                    desktop.MainWindow!.Show();
                };
                desktop.MainWindow = window;
            }
            else
            {
                StartMain(desktop, saved);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void StartMain(IClassicDesktopStyleApplicationLifetime desktop, DatabaseOptions dbOptions)
    {
        var builder = Host.CreateApplicationBuilder();

        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(dbOptions);
        builder.Services.AddTransient<ShellViewModel>();
        builder.Services.AddTransient<FinishesViewModel>();
        builder.Services.AddTransient<ArticlesViewModel>();
        builder.Services.AddTransient<GlassesViewModel>();
        builder.Services.AddTransient<TradeProductsViewModel>();
        builder.Services.AddTransient<CostSettingsViewModel>();
        builder.Services.AddTransient<MaterialsViewModel>();
        builder.Services.AddTransient<PriceListsViewModel>();
        builder.Services.AddTransient<PositionEditorViewModel>();
        builder.Services.AddTransient<Func<PositionEditorViewModel>>(sp => () => sp.GetRequiredService<PositionEditorViewModel>());
        builder.Services.AddSingleton<ErpSerramenti.Desktop.Services.AmountsViewStore>(_ => new ErpSerramenti.Desktop.Services.AmountsViewStore());
        builder.Services.AddTransient<SalesDocumentsViewModel>();
        builder.Services.AddTransient<ProductionViewModel>();
        builder.Services.AddTransient<UsersViewModel>();
        builder.Services.AddTransient<AiSettingsViewModel>();
        builder.Services.AddTransient<ChatViewModel>();
        builder.Services.AddSingleton<ErpSerramenti.Desktop.Services.AssistantNavigator>();
        builder.Services.AddSingleton<ErpSerramenti.Application.Assistant.IAssistantNavigator>(sp => sp.GetRequiredService<ErpSerramenti.Desktop.Services.AssistantNavigator>());
        builder.Services.AddTransient<TechnicalCatalogViewModel>();
        builder.Services.AddTransient<OpeningTypesViewModel>();
        builder.Services.AddTransient<OpeningsViewModel>();
        builder.Services.AddTransient<OptionGroupsViewModel>();
        builder.Services.AddTransient<AccessoriesViewModel>();
        builder.Services.AddTransient<HardwareSheetsViewModel>();
        builder.Services.AddTransient<PartiesViewModel>();
        builder.Services.AddTransient<ProfileSystemsViewModel>();

        _host = builder.Build();
        _scope = _host.Services.CreateScope();

        var shell = _scope.ServiceProvider.GetRequiredService<ShellViewModel>();
        desktop.MainWindow = new MainWindow { DataContext = shell };

        desktop.Exit += (_, _) =>
        {
            _scope?.Dispose();
            _host?.Dispose();
        };

        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                await _scope!.ServiceProvider.InitializeDatabaseAsync();
            }
            catch (Exception ex)
            {
                var path = ErrorLog.Write(ex, "Avvio");
                // Messaggio comprensibile se il database non si apre (es. server spento)
                if (desktop.MainWindow is { } owner)
                {
                    _ = new ErrorWindow(
                        "Non riesco ad aprire il database. Se i dati sono su un server, controlla che sia acceso e raggiungibile, poi riapri il programma. "
                        + "Per scegliere di nuovo dove tenere i dati, cancella il file " + DatabaseSetup.SettingsPath + ".",
                        path).ShowDialog(owner);
                }
            }

            await shell.InitializeAsync();
        });
    }



    private void OnUiUnhandledException(object? sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var path = ErrorLog.Write(e.Exception, "UI");
        e.Handled = true;
        ShowError(e.Exception, path);
    }

    private static void ShowError(Exception ex, string path)
    {
        try
        {
            var inner = ex;
            while (inner.InnerException != null)
            {
                inner = inner.InnerException;
            }

            var msg = inner.Message;

            if (Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
                && desktop.MainWindow is { IsVisible: true })
            {
                _ = new ErrorWindow(msg, path).ShowDialog(desktop.MainWindow);
            }
        }
        catch
        {
            // Ignora per non causare una seconda eccezione.
        }
    }
}
