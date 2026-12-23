using ClientHub.App.Core.ViewModels;

namespace ClientHub.App.Pages;

public partial class LoginPage : ContentPage
{
    private readonly LoginViewModel _screen;

    public LoginPage(LoginViewModel screen)
    {
        InitializeComponent();
        BindingContext = _screen = screen;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _screen.ResumeCommand.Execute(null);
    }
}
