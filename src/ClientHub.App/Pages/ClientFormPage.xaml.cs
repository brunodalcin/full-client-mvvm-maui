using ClientHub.App.Core.ViewModels;

namespace ClientHub.App.Pages;

public partial class ClientFormPage : ContentPage, IQueryAttributable
{
    private readonly ClientFormViewModel _screen;

    public ClientFormPage(ClientFormViewModel screen)
    {
        InitializeComponent();
        BindingContext = _screen = screen;
    }

    /// <summary>Without an id the form stays empty, ready for a new client.</summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var id))
            _screen.LoadCommand.Execute((Guid)id);
    }
}
