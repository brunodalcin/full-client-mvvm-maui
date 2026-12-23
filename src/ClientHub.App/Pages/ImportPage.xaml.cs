using ClientHub.App.Core.ViewModels;

namespace ClientHub.App.Pages;

public partial class ImportPage : ContentPage
{
    public ImportPage(ImportViewModel screen)
    {
        InitializeComponent();
        BindingContext = screen;
    }
}
