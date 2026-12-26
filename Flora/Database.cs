using Microsoft.Data.Sqlite;

namespace Flora;

public class Database
{
    private readonly string connectionString;

    public Database()
    {
        string databasePath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "flora.db");

        connectionString = $"Data Source={databasePath}";

        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        string sql = @"
            CREATE TABLE IF NOT EXISTS Products (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Price REAL NOT NULL,
                Quantity INTEGER NOT NULL
            );";

        using var command = new SqliteCommand(sql, connection);
        command.ExecuteNonQuery();
    }

    public SqliteConnection GetConnection()
    {
        return new SqliteConnection(connectionString);
    }
}