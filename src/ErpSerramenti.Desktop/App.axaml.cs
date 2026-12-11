using Avalonia;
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

            var builder = Host.CreateApplicationBuilder();
            builder.Configuration
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true);

            var dbOptions = builder.Configuration
                .GetSection(DatabaseOptions.SectionName)
                .Get<DatabaseOptions>() ?? new DatabaseOptions();

            builder.Services.AddApplication();
            builder.Services.AddInfrastructure(dbOptions);
            builder.Services.AddTransient<ShellViewModel>();
            builder.Services.AddTransient<FinishesViewModel>();
            builder.Services.AddTransient<ArticlesViewModel>();
            builder.Services.AddTransient<GlassesViewModel>();
            builder.Services.AddTransient<MaterialsViewModel>();
            builder.Services.AddTransient<PriceListsViewModel>();
            builder.Services.AddTransient<PositionEditorViewModel>();
            builder.Services.AddTransient<Func<PositionEditorViewModel>>(sp => () => sp.GetRequiredService<PositionEditorViewModel>());
            builder.Services.AddTransient<SalesDocumentsViewModel>();
            builder.Services.AddTransient<ProductionViewModel>();
            builder.Services.AddTransient<UsersViewModel>();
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
                    ErrorLog.Write(ex, "Avvio");
                }

                await shell.InitializeAsync();
            });
        }

        base.OnFrameworkInitializationCompleted();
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
