using Microsoft.Data.Sqlite;
using TabunganCeritanya.Models;

namespace TabunganCeritanya.Data;

public sealed class SubscriptionRepository
{
    private readonly Database _database;

    public SubscriptionRepository(Database database) => _database = database;

    public IReadOnlyList<Subscription> GetAll()
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, amount, type, cycle, interval_count, billing_day, next_billing_date, is_active, auto_record, notes, created_at
            FROM Subscriptions
            ORDER BY is_active DESC, next_billing_date ASC, id DESC
            """;

        return ReadAll(command);
    }

    public IReadOnlyList<Subscription> GetActive()
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, amount, type, cycle, interval_count, billing_day, next_billing_date, is_active, auto_record, notes, created_at
            FROM Subscriptions
            WHERE is_active = 1
            ORDER BY next_billing_date ASC, id ASC
            """;

        return ReadAll(command);
    }

    public IReadOnlyList<Subscription> GetUpcoming(DateTime upToDate, int limit)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, amount, type, cycle, interval_count, billing_day, next_billing_date, is_active, auto_record, notes, created_at
            FROM Subscriptions
            WHERE is_active = 1 AND date(next_billing_date) <= date(@upToDate)
            ORDER BY next_billing_date ASC, id ASC
            LIMIT @limit
            """;
        command.Parameters.AddWithValue("@upToDate", upToDate.Date);
        command.Parameters.AddWithValue("@limit", limit);

        return ReadAll(command);
    }

    public int GetDueManualCount(DateTime upToDate)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM Subscriptions
            WHERE is_active = 1 AND auto_record = 0 AND date(next_billing_date) <= date(@upToDate)
            """;
        command.Parameters.AddWithValue("@upToDate", upToDate.Date);

        return Convert.ToInt32(command.ExecuteScalar());
    }

    public IReadOnlyList<Subscription> GetDueAutoRecord(DateTime upToDate)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, amount, type, cycle, interval_count, billing_day, next_billing_date, is_active, auto_record, notes, created_at
            FROM Subscriptions
            WHERE is_active = 1 AND auto_record = 1 AND date(next_billing_date) <= date(@upToDate)
            ORDER BY next_billing_date ASC, id ASC
            """;
        command.Parameters.AddWithValue("@upToDate", upToDate.Date);

        return ReadAll(command);
    }

    public long Insert(Subscription subscription)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Subscriptions (name, amount, type, cycle, interval_count, billing_day, next_billing_date, is_active, auto_record, notes, created_at)
            VALUES (@name, @amount, @type, @cycle, @interval_count, @billing_day, @next_billing_date, @is_active, @auto_record, @notes, @created_at);
            SELECT last_insert_rowid();
            """;
        AddParameters(command, subscription);
        command.Parameters.AddWithValue("@created_at", subscription.CreatedAt);

        return Convert.ToInt64(command.ExecuteScalar());
    }

    public void Restore(Subscription subscription)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Subscriptions (id, name, amount, type, cycle, interval_count, billing_day, next_billing_date, is_active, auto_record, notes, created_at)
            VALUES (@id, @name, @amount, @type, @cycle, @interval_count, @billing_day, @next_billing_date, @is_active, @auto_record, @notes, @created_at)
            """;
        AddParameters(command, subscription);
        command.Parameters.AddWithValue("@id", subscription.Id);
        command.Parameters.AddWithValue("@created_at", subscription.CreatedAt);

        command.ExecuteNonQuery();
    }

    public void Update(Subscription subscription)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Subscriptions
            SET name = @name,
                amount = @amount,
                type = @type,
                cycle = @cycle,
                interval_count = @interval_count,
                billing_day = @billing_day,
                next_billing_date = @next_billing_date,
                is_active = @is_active,
                auto_record = @auto_record,
                notes = @notes
            WHERE id = @id
            """;
        AddParameters(command, subscription);
        command.Parameters.AddWithValue("@id", subscription.Id);

        command.ExecuteNonQuery();
    }

    public void UpdateNextBillingDate(long id, DateTime nextBillingDate)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Subscriptions SET next_billing_date = @next_billing_date WHERE id = @id";
        command.Parameters.AddWithValue("@next_billing_date", nextBillingDate.Date);
        command.Parameters.AddWithValue("@id", id);

        command.ExecuteNonQuery();
    }

    public void SetActive(long id, bool isActive)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Subscriptions SET is_active = @is_active WHERE id = @id";
        command.Parameters.AddWithValue("@is_active", isActive ? 1 : 0);
        command.Parameters.AddWithValue("@id", id);

        command.ExecuteNonQuery();
    }

    public void Delete(long id)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Subscriptions WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);

        command.ExecuteNonQuery();
    }

    private static void AddParameters(SqliteCommand command, Subscription s)
    {
        command.Parameters.AddWithValue("@name", s.Name);
        command.Parameters.AddWithValue("@amount", s.Amount);
        command.Parameters.AddWithValue("@type", s.Type == TransactionType.Expense ? "EXPENSE" : "INCOME");
        command.Parameters.AddWithValue("@cycle", CycleToDb(s.Cycle));
        command.Parameters.AddWithValue("@interval_count", s.SafeInterval);
        command.Parameters.AddWithValue("@billing_day", Math.Clamp(s.BillingDay, 1, 31));
        command.Parameters.AddWithValue("@next_billing_date", s.NextBillingDate.Date);
        command.Parameters.AddWithValue("@is_active", s.IsActive ? 1 : 0);
        command.Parameters.AddWithValue("@auto_record", s.AutoRecord ? 1 : 0);
        command.Parameters.AddWithValue("@notes", (object?)s.Notes ?? DBNull.Value);
    }

    private static List<Subscription> ReadAll(SqliteCommand command)
    {
        var list = new List<Subscription>();

        using var reader = command.ExecuteReader();
        while (reader.Read())
            list.Add(Map(reader));

        return list;
    }

    private static Subscription Map(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt64(0),
        Name = reader.GetString(1),
        Amount = reader.GetInt64(2),
        Type = reader.GetString(3) == "INCOME" ? TransactionType.Income : TransactionType.Expense,
        Cycle = DbToCycle(reader.GetString(4)),
        Interval = Math.Max(1, reader.GetInt32(5)),
        BillingDay = Math.Clamp(reader.GetInt32(6), 1, 31),
        NextBillingDate = reader.GetDateTime(7).Date,
        IsActive = reader.GetInt64(8) != 0,
        AutoRecord = reader.GetInt64(9) != 0,
        Notes = reader.IsDBNull(10) ? null : reader.GetString(10),
        CreatedAt = reader.GetDateTime(11)
    };

    private static string CycleToDb(BillingCycle cycle) => cycle switch
    {
        BillingCycle.Daily => "DAILY",
        BillingCycle.Weekly => "WEEKLY",
        BillingCycle.Monthly => "MONTHLY",
        BillingCycle.Quarterly => "QUARTERLY",
        BillingCycle.Yearly => "YEARLY",
        _ => "MONTHLY"
    };

    private static BillingCycle DbToCycle(string text) => text switch
    {
        "DAILY" => BillingCycle.Daily,
        "WEEKLY" => BillingCycle.Weekly,
        "MONTHLY" => BillingCycle.Monthly,
        "QUARTERLY" => BillingCycle.Quarterly,
        "YEARLY" => BillingCycle.Yearly,
        _ => BillingCycle.Monthly
    };
}
