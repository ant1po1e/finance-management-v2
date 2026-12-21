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
                category TEXT,
                subscription_id INTEGER,
                date DATETIME DEFAULT (CURRENT_TIMESTAMP) NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Subscriptions (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                amount INTEGER NOT NULL,
                type TEXT NOT NULL DEFAULT 'EXPENSE' CHECK (type = 'EXPENSE' OR type = 'INCOME'),
                cycle TEXT NOT NULL CHECK (cycle IN ('DAILY', 'WEEKLY', 'MONTHLY', 'QUARTERLY', 'YEARLY')),
                interval_count INTEGER NOT NULL DEFAULT 1,
                billing_day INTEGER NOT NULL DEFAULT 1,
                next_billing_date DATETIME NOT NULL,
                is_active INTEGER NOT NULL DEFAULT 1,
                auto_record INTEGER NOT NULL DEFAULT 1,
                notes TEXT,
                created_at DATETIME DEFAULT (CURRENT_TIMESTAMP) NOT NULL
            );
            """;
        command.ExecuteNonQuery();

        EnsureColumn(connection, "FinanceLogs", "category", "TEXT");
        EnsureColumn(connection, "FinanceLogs", "subscription_id", "INTEGER");

        EnsureColumn(connection, "Subscriptions", "interval_count", "INTEGER NOT NULL DEFAULT 1");
        if (EnsureColumn(connection, "Subscriptions", "billing_day", "INTEGER NOT NULL DEFAULT 1"))
        {
            using var backfill = connection.CreateCommand();
            backfill.CommandText = "UPDATE Subscriptions SET billing_day = CAST(strftime('%d', next_billing_date) AS INTEGER) WHERE next_billing_date IS NOT NULL";
            backfill.ExecuteNonQuery();
        }
    }

    private static bool EnsureColumn(SqliteConnection connection, string table, string column, string definition)
    {
        using var check = connection.CreateCommand();
        check.CommandText = $"PRAGMA table_info({table})";

        using var reader = check.ExecuteReader();
        while (reader.Read())
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        using var alter = connection.CreateCommand();
        alter.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition}";
        alter.ExecuteNonQuery();
        return true;
    }
}
