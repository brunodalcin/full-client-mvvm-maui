using System.Reflection;
using ClientHub.App.Core;
using ClientHub.App.Core.Platform;
using ClientHub.App.Pages;
using ClientHub.App.Platform;
using Microsoft.Extensions.Logging;
using IFilePicker = ClientHub.App.Core.Platform.IFilePicker;

namespace ClientHub.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "Regular");
                fonts.AddFont("OpenSans-Semibold.ttf", "Semibold");
                fonts.AddFont("fa-solid-900.ttf", "Icons");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        builder.Services.AddAppCore(ApiAddress());
        builder.Services.AddSingleton<INavigator, ShellNavigator>();
        builder.Services.AddSingleton<IDialogs, PageDialogs>();
        builder.Services.AddSingleton<IFilePicker, CsvFilePicker>();
        builder.Services.AddSingleton<ITokenStore, SecureTokenStore>();

        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<ClientListPage>();
        builder.Services.AddTransient<ClientDetailPage>();
        builder.Services.AddTransient<ClientFormPage>();
        builder.Services.AddTransient<ImportPage>();

        return builder.Build();
    }

    private static Uri ApiAddress()
    {
        var configured = typeof(MauiProgram).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == "ApiAddress")?.Value;
        if (configured is not null)
            return new Uri(configured);

        // Inside the Android emulator, localhost is the emulator. 10.0.2.2 is the computer running it.
        return new Uri(OperatingSystem.IsAndroid() ? "http://10.0.2.2:8080/" : "http://localhost:8080/");
    }
}
