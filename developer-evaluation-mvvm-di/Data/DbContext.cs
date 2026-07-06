using SQLite;

namespace developer_evaluation_mvvm_di.Data
{
    public class DbContext
    {
        public SQLiteAsyncConnection Connection { get; }

        public DbContext()
        {
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "clients.db3");
            Connection = new SQLiteAsyncConnection(dbPath);
        }
    }
}
