using System.IO;
using Microsoft.Data.Sqlite;

namespace TabunganCeritanya.Data;

public sealed class Database
{
    private readonly string _connectionString;

    public string FilePath { get; }

    public Database(string? filePath = null)
    {
        FilePath = filePath ?? Path.Combine(AppContext.BaseDirectory, "FinanceManagement.db");

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = FilePath,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString();
    }

    public SqliteConnection CreateConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    public void Initialize()
    {
        using var connection = CreateConnection();
        using var command = connection.CreateCommand();

        command.CommandText = """
            CREATE TABLE IF NOT EXISTS FinanceLogs (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                money INTEGER NOT NULL,
                type TEXT NOT NULL CHECK (type = 'EXPENSE' OR type = 'INCOME'),
                reason TEXT,
                date DATETIME DEFAULT (CURRENT_TIMESTAMP) NOT NULL
            );
            """;
        command.ExecuteNonQuery();
    }
}
