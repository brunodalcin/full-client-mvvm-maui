using developer_evaluation_mvvm_di.Model;
using developer_evaluation_mvvm_di.View;
using developer_evaluation_mvvm_di.ViewModel;
using Microsoft.Extensions.DependencyInjection;

namespace developer_evaluation_mvvm_di.Services
{
    public class NavigationService : INavigationService
    {
        private readonly IServiceProvider serviceProvider;

        public NavigationService(IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider;
        }

        public async Task OpenClientDetailAsync(Client? client = null)
        {
            var page = serviceProvider.GetRequiredService<ClientDetailPage>();

            if (page.BindingContext is ClientDetailViewModel viewModel)
                viewModel.Initialize(client);

            await Shell.Current.Navigation.PushModalAsync(page);
        }

        public Task CloseModalAsync()
        {
            return Shell.Current.Navigation.PopModalAsync();
        }
    }
}
