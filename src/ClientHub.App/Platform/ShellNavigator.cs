using ClientHub.App.Core.Platform;
using ClientHub.App.Pages;

namespace ClientHub.App.Platform;

public sealed class ShellNavigator : INavigator
{
    private const string ClientRoute = "client";
    private const string FormRoute = "form";
    private const string ImportRoute = "import";

    private readonly IServiceProvider _services;

    public ShellNavigator(IServiceProvider services)
    {
        _services = services;
        Routing.RegisterRoute(ClientRoute, typeof(ClientDetailPage));
        Routing.RegisterRoute(FormRoute, typeof(ClientFormPage));
        Routing.RegisterRoute(ImportRoute, typeof(ImportPage));
    }

    // Both replace the whole page tree, so nothing of one user's session is left on screen for the next.
    public Task GoToLoginAsync() => ReplaceRoot(() => _services.GetRequiredService<LoginPage>());

    public Task GoToHomeAsync() => ReplaceRoot(() => new AppShell());

    public Task OpenClientAsync(Guid clientId) => GoTo(ClientRoute, clientId);

    public Task OpenClientFormAsync(Guid? clientId) => GoTo(FormRoute, clientId);

    public Task OpenImportAsync() => GoTo(ImportRoute, null);

    public Task GoBackAsync() => MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(".."));

    private static Task GoTo(string route, Guid? id) => MainThread.InvokeOnMainThreadAsync(() =>
    {
        // Single use: Shell would otherwise apply these again when the user comes back to the page.
        var parameters = new ShellNavigationQueryParameters();
        if (id is not null)
            parameters.Add("id", id.Value);
        return Shell.Current.GoToAsync(route, parameters);
    });

    private static Task ReplaceRoot(Func<Page> createPage) =>
        MainThread.InvokeOnMainThreadAsync(() => { Application.Current!.Windows[0].Page = createPage(); });
}
