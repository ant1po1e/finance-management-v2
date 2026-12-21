using System.IO;
using Microsoft.Data.Sqlite;
using TabunganCeritanya.Data;

namespace TabunganCeritanya.Services;

public sealed class BackupService
{
    private readonly Database _database;

    public BackupService(Database database) => _database = database;

    public void Backup(string destinationPath)
    {
        using var source = _database.CreateConnection();
        using var destination = OpenFile(destinationPath, SqliteOpenMode.ReadWriteCreate);

        source.BackupDatabase(destination);
    }

    public bool IsValidBackup(string path)
    {
        try
        {
            using var connection = OpenFile(path, SqliteOpenMode.ReadOnly);
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT id, money, type, reason, date FROM FinanceLogs LIMIT 1";
            using var reader = command.ExecuteReader();

            return true;
        }
        catch (SqliteException)
        {
            return false;
        }
    }

    public string Restore(string sourcePath)
    {
        string directory = Path.GetDirectoryName(_database.FilePath) ?? AppContext.BaseDirectory;
        string safetyCopy = Path.Combine(directory, $"FinanceManagement.before-restore-{DateTime.Now:yyyyMMdd_HHmmss}.db");

        Backup(safetyCopy);

        using var source = OpenFile(sourcePath, SqliteOpenMode.ReadOnly);
        using var destination = _database.CreateConnection();

        source.BackupDatabase(destination);

        _database.Initialize();

        return safetyCopy;
    }

    private static SqliteConnection OpenFile(string path, SqliteOpenMode mode)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = mode,
            Pooling = false
        }.ToString());

        connection.Open();
        return connection;
    }
}
