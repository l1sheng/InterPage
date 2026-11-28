using Microsoft.Data.Sqlite;

namespace InterPage.Library.Services;

public interface IDatabase
{
    void Initialize();

    SqliteConnection CreateConnection();
}
