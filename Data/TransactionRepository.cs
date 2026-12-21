using Microsoft.Data.Sqlite;
using TabunganCeritanya.Models;

namespace TabunganCeritanya.Data;

public sealed class TransactionRepository
{
    private readonly Database _database;

    public TransactionRepository(Database database) => _database = database;

    public IReadOnlyList<Transaction> GetAll()
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, money, type, reason, date, category, subscription_id
            FROM FinanceLogs
            ORDER BY date DESC, id DESC
            """;

        return ReadAll(command);
    }

    public IReadOnlyList<Transaction> GetRecent(int count)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, money, type, reason, date, category, subscription_id
            FROM FinanceLogs
            ORDER BY date DESC, id DESC
            LIMIT @count
            """;
        command.Parameters.AddWithValue("@count", count);

        return ReadAll(command);
    }

    public FinanceSummary GetSummary()
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                IFNULL(SUM(CASE WHEN money > 0 THEN money ELSE 0 END), 0),
                IFNULL(SUM(CASE WHEN money < 0 THEN -money ELSE 0 END), 0)
            FROM FinanceLogs
            """;

        using var reader = command.ExecuteReader();
        return reader.Read()
            ? new FinanceSummary(reader.GetInt64(0), reader.GetInt64(1))
            : new FinanceSummary(0, 0);
    }

    public long GetMonthExpense(int year, int month)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT IFNULL(SUM(CASE WHEN money < 0 THEN -money ELSE 0 END), 0)
            FROM FinanceLogs
            WHERE strftime('%Y', date) = @year AND strftime('%m', date) = @month
            """;
        command.Parameters.AddWithValue("@year", year.ToString("0000"));
        command.Parameters.AddWithValue("@month", month.ToString("00"));

        return Convert.ToInt64(command.ExecuteScalar());
    }

    public MonthlyTotals GetMonthlyTotals(int year)
    {
        var income = new long[12];
        var expense = new long[12];

        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                CAST(strftime('%m', date) AS INTEGER) AS month_number,
                IFNULL(SUM(CASE WHEN money > 0 THEN money ELSE 0 END), 0),
                IFNULL(SUM(CASE WHEN money < 0 THEN -money ELSE 0 END), 0)
            FROM FinanceLogs
            WHERE strftime('%Y', date) = @year
            GROUP BY month_number
            """;
        command.Parameters.AddWithValue("@year", year.ToString("0000"));

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            int index = reader.GetInt32(0) - 1;
            if (index is < 0 or > 11) continue;

            income[index] = reader.GetInt64(1);
            expense[index] = reader.GetInt64(2);
        }

        return new MonthlyTotals(income, expense);
    }

    public IReadOnlyList<CategoryTotal> GetExpenseByCategory(int year)
    {
        var list = new List<CategoryTotal>();

        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                CASE WHEN category IS NULL OR TRIM(category) = '' THEN @fallback ELSE category END AS cat,
                IFNULL(SUM(-money), 0) AS total
            FROM FinanceLogs
            WHERE money < 0 AND strftime('%Y', date) = @year
            GROUP BY cat
            ORDER BY total DESC
            """;
        command.Parameters.AddWithValue("@fallback", TransactionCategories.Uncategorized);
        command.Parameters.AddWithValue("@year", year.ToString("0000"));

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            long amount = reader.GetInt64(1);
            if (amount > 0)
                list.Add(new CategoryTotal(reader.GetString(0), amount));
        }

        return list;
    }

    public Dictionary<long, (long Total, int Count)> GetTotalsBySubscription()
    {
        var result = new Dictionary<long, (long Total, int Count)>();

        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT subscription_id, IFNULL(SUM(ABS(money)), 0), COUNT(*)
            FROM FinanceLogs
            WHERE subscription_id IS NOT NULL
            GROUP BY subscription_id
            """;

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            long subId = reader.GetInt64(0);
            result[subId] = (reader.GetInt64(1), reader.GetInt32(2));
        }

        return result;
    }

    public long Insert(Transaction transaction)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO FinanceLogs (money, type, reason, category, subscription_id, date)
            VALUES (@money, @type, @reason, @category, @subscription_id, @date);
            SELECT last_insert_rowid();
            """;
        AddParameters(command, transaction);

        return Convert.ToInt64(command.ExecuteScalar());
    }

    public void Restore(Transaction transaction)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO FinanceLogs (id, money, type, reason, category, subscription_id, date)
            VALUES (@id, @money, @type, @reason, @category, @subscription_id, @date)
            """;
        AddParameters(command, transaction);
        command.Parameters.AddWithValue("@id", transaction.Id);

        command.ExecuteNonQuery();
    }

    public void Update(Transaction transaction)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE FinanceLogs
            SET money = @money, type = @type, reason = @reason, category = @category, date = @date
            WHERE id = @id
            """;
        AddParameters(command, transaction);
        command.Parameters.AddWithValue("@id", transaction.Id);

        command.ExecuteNonQuery();
    }

    public void Delete(long id)
    {
        using var connection = _database.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM FinanceLogs WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);

        command.ExecuteNonQuery();
    }

    private static void AddParameters(SqliteCommand command, Transaction transaction)
    {
        command.Parameters.AddWithValue("@money", transaction.SignedAmount);
        command.Parameters.AddWithValue("@type", transaction.Type == TransactionType.Expense ? "EXPENSE" : "INCOME");
        command.Parameters.AddWithValue("@reason", (object?)transaction.Reason ?? DBNull.Value);
        command.Parameters.AddWithValue("@category", string.IsNullOrWhiteSpace(transaction.Category) ? DBNull.Value : transaction.Category.Trim());
        command.Parameters.AddWithValue("@subscription_id", (object?)transaction.SubscriptionId ?? DBNull.Value);
        command.Parameters.AddWithValue("@date", transaction.Date);
    }

    private static List<Transaction> ReadAll(SqliteCommand command)
    {
        var list = new List<Transaction>();

        using var reader = command.ExecuteReader();
        while (reader.Read())
            list.Add(Map(reader));

        return list;
    }

    private static Transaction Map(SqliteDataReader reader)
    {
        long money = reader.GetInt64(1);
        string typeText = reader.GetString(2);

        var type = money switch
        {
            < 0 => TransactionType.Expense,
            > 0 => TransactionType.Income,
            _ => typeText == "EXPENSE" ? TransactionType.Expense : TransactionType.Income
        };

        return new Transaction
        {
            Id = reader.GetInt64(0),
            Type = type,
            Amount = Math.Abs(money),
            Reason = reader.IsDBNull(3) ? null : reader.GetString(3),
            Date = reader.GetDateTime(4),
            Category = reader.IsDBNull(5) ? null : reader.GetString(5),
            SubscriptionId = reader.IsDBNull(6) ? null : reader.GetInt64(6)
        };
    }
}
