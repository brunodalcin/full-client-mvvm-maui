using developer_evaluation_mvvm_di.Model;

namespace developer_evaluation_mvvm_di.Services
{
    public interface INavigationService
    {
        Task OpenClientDetailAsync(Client? client = null);
        Task CloseModalAsync();
    }
}
