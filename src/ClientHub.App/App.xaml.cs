using ClientHub.App.Pages;

namespace ClientHub.App;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(_services.GetRequiredService<LoginPage>()) { Title = "ClientHub", MinimumWidth = 420, MinimumHeight = 600 };
}
