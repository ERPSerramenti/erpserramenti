using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using ErpSerramenti.Application;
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
            builder.Services.AddTransient<SalesDocumentsViewModel>();
            builder.Services.AddTransient<TechnicalCatalogViewModel>();
            builder.Services.AddTransient<OpeningTypesViewModel>();
            builder.Services.AddTransient<OptionGroupsViewModel>();
            builder.Services.AddTransient<KitsViewModel>();
            builder.Services.AddTransient<AccessoriesViewModel>();
            builder.Services.AddTransient<HardwareRuleSetsViewModel>();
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
                catch
                {
                    // Se il database non risponde, InitializeAsync della shell mostrerà l'errore.
                }

                await shell.InitializeAsync();
            });
        }

        base.OnFrameworkInitializationCompleted();
    }
}
