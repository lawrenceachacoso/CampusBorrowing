using System;
using System.Net.Http;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CampusBorrowing.Application.Services;
using CampusBorrowing.Desktop.ViewModels;
using CampusBorrowing.Desktop.Views;
using CampusBorrowing.Application.Interfaces;
using CampusBorrowing.Desktop.Services;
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
        var configuration = new ConfigurationBuilder().AddJsonFile("appsettings.json", optional: false).Build();
        var apiBaseUrl = Environment.GetEnvironmentVariable("Api__BaseUrl")
            ?? configuration["Api:BaseUrl"]
            ?? "http://localhost:5080/";

        var services = new ServiceCollection();
        ConfigureServices(services, apiBaseUrl);
        Services = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true
        });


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

    private static void ConfigureServices(ServiceCollection services, string apiBaseUrl)
    {
        services.AddSingleton(new HttpClient { BaseAddress = new Uri(apiBaseUrl.EndsWith('/') ? apiBaseUrl : apiBaseUrl + "/") });
        services.AddSingleton<ApiRepositories>();
        services.AddSingleton<IStudentRepository>(sp => sp.GetRequiredService<ApiRepositories>());
        services.AddSingleton<IEquipmentRepository>(sp => sp.GetRequiredService<ApiRepositories>());
        services.AddSingleton<IBorrowingRepository>(sp => sp.GetRequiredService<ApiRepositories>());

        // Application services
        services.AddSingleton<IBusinessClock, LocalBusinessClock>();
        services.AddTransient<BorrowEquipmentService>();
        services.AddTransient<ReturnEquipmentService>();
        services.AddTransient<CheckOutMultipleService>();
        services.AddTransient<CatalogQueryService>();
        services.AddTransient<StudentManagementService>();
        services.AddTransient<EquipmentManagementService>();

        // ViewModels
        services.AddTransient<StudentsViewModel>();
        services.AddTransient<EquipmentAdminViewModel>();
        services.AddTransient<BorrowingHistoryViewModel>();
        services.AddTransient<MainViewModel>();
    }
}
