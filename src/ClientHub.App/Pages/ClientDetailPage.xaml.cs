using ClientHub.App.Core.ViewModels;

namespace ClientHub.App.Pages;

public partial class ClientDetailPage : ContentPage, IQueryAttributable
{
    private readonly ClientDetailViewModel _screen;

    public ClientDetailPage(ClientDetailViewModel screen)
    {
        InitializeComponent();
        BindingContext = _screen = screen;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var id))
            _screen.LoadCommand.Execute((Guid)id);
    }

    /// <summary>Coming back from the form, which may have changed the client.</summary>
    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (_screen.Client is { } client)
            _screen.LoadCommand.Execute(client.Id);
    }
}
