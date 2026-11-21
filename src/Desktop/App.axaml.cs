using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CampusBorrowing.Application.Services;
using CampusBorrowing.Desktop.ViewModels;
using CampusBorrowing.Desktop.Views;
using CampusBorrowing.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CampusBorrowing.Desktop;

public partial class App : Avalonia.Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<App>()
            .Build();

        var connectionString = configuration.GetConnectionString("CampusBorrowing")
            ?? throw new InvalidOperationException("Connection string 'CampusBorrowing' was not found in user-secrets.");

        var services = new ServiceCollection();
        ConfigureServices(services, connectionString);
        Services = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true
        });

        Services.ApplyMigrations();

        var scope = Services.CreateScope();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = scope.ServiceProvider.GetRequiredService<MainViewModel>(),
            };
            desktop.Exit += (_, _) => scope.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ConfigureServices(ServiceCollection services, string connectionString)
    {
        services.AddPersistence(connectionString);

        // Application services
        services.AddTransient<BorrowEquipmentService>();
        services.AddTransient<ReturnEquipmentService>();
        services.AddTransient<CheckOutMultipleService>();
        services.AddTransient<CatalogQueryService>();
        services.AddTransient<StudentManagementService>();
        services.AddTransient<EquipmentManagementService>();

        // ViewModels
        services.AddTransient<StudentsViewModel>();
        services.AddTransient<EquipmentAdminViewModel>();
        services.AddTransient<MainViewModel>();
    }
}