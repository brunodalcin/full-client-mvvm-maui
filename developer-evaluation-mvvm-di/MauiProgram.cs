using developer_evaluation_mvvm_di.Data;
using developer_evaluation_mvvm_di.Services;
using developer_evaluation_mvvm_di.Services.ClientImport;
using developer_evaluation_mvvm_di.View;
using developer_evaluation_mvvm_di.ViewModel;
using Microsoft.Extensions.Logging;

namespace developer_evaluation_mvvm_di
{
    public static class MauiProgram
    {
        private const string DefaultPostgreSqlConnectionString = "Host=localhost;Port=5433;Database=clients;Username=postgres;Password=postgres";
        private const string PostgreSqlConnectionStringEnvironmentVariable = "CLIENTS_DB_CONNECTION";

        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("fa-solid-900.ttf", "FAS");
                });

#if DEBUG
            builder.Logging.AddDebug(); 
#endif
            builder.Services.AddSingleton(new DatabaseOptions
            {
                PostgreSqlConnectionString = GetPostgreSqlConnectionString()
            });
            builder.Services.AddSingleton<DbContext>();
            builder.Services.AddSingleton<IPostgreSqlInitializer, PostgreSqlInitializer>();
            builder.Services.AddSingleton<IClientService, ClientService>();
            builder.Services.AddSingleton<IClientImportService, ClientImportService>();
            builder.Services.AddSingleton<IDialogService, DialogService>();
            builder.Services.AddSingleton<INavigationService, NavigationService>();
            builder.Services.AddSingleton<IFilePickerService, FilePickerService>();
            builder.Services.AddSingleton<IImportOptionsDialogService, ImportOptionsDialogService>();

            //main page          
            builder.Services.AddTransient<ClientListViewModel>();
            builder.Services.AddTransient<ClientListPage>();

            builder.Services.AddTransient<ClientDetailViewModel>();
            builder.Services.AddTransient<ClientDetailPage>();

            return builder.Build();
        }

        private static string GetPostgreSqlConnectionString()
        {
            return Environment.GetEnvironmentVariable(PostgreSqlConnectionStringEnvironmentVariable)
                ?? DefaultPostgreSqlConnectionString;
        }
    }
}
