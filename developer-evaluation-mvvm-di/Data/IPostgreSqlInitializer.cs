namespace developer_evaluation_mvvm_di.Data
{
    public interface IPostgreSqlInitializer
    {
        Task InitializeAsync(CancellationToken cancellationToken = default);
    }
}
