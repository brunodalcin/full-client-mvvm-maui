using ClientHub.App.Core.ViewModels;

namespace ClientHub.App.Pages;

public partial class ClientListPage : ContentPage
{
    private readonly ClientListViewModel _screen;

    public ClientListPage(ClientListViewModel screen)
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
