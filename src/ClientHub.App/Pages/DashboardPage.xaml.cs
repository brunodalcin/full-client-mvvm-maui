using ClientHub.App.Core.ViewModels;

namespace ClientHub.App.Pages;

public partial class DashboardPage : ContentPage
{
    private readonly DashboardViewModel _screen;

    public DashboardPage(DashboardViewModel screen)
    {
        InitializeComponent();
        BindingContext = _screen = screen;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _screen.LoadCommand.Execute(null);
    }
}
