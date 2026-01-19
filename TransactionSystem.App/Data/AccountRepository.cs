using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;
using TransactionSystem.Interfaces;
using TransactionSystem.Models;

namespace TransactionSystem.Data;

public class AccountRepository : IAccountRepository, IDisposable
{
    private readonly SqliteConnection _connection;

    // SQL for table creation
    private const string CreateAccountsTableSql = """
        CREATE TABLE IF NOT EXISTS Accounts (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            AccountNumber INTEGER NOT NULL UNIQUE,
            OwnerName TEXT NOT NULL,
            Balance REAL NOT NULL,
            CreatedAt TEXT NOT NULL
        );
    """;

    private const string CreateTransactionsTableSql = """
        CREATE TABLE IF NOT EXISTS Transactions (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            AccountId INTEGER NOT NULL,
            Amount REAL NOT NULL,
            Type TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,
            FOREIGN KEY (AccountId) REFERENCES Accounts(Id)
        );
    """;

    /// <summary>
    /// Initialize the repository, create database file and tables if they don't exist
    /// </summary>
    /// <param name="connectionString">SQLite connection string (e.g., Data Source=Data/transactions.db)</param>
    public AccountRepository(string connectionString)
    {
        EnsureDatabaseFileExists(connectionString);

        _connection = new SqliteConnection(connectionString);
        _connection.Open();

        Console.WriteLine("Connected to SQLite database!");
        Console.WriteLine($"SQLite Version: {GetSQLiteVersion()}");

        CreateTablesIfNotExist();
    }

    /// <summary>
    /// Ensure the database file exists and Data folder is created
    /// </summary>
    private void EnsureDatabaseFileExists(string connectionString)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        if (!string.IsNullOrEmpty(builder.DataSource))
        {
            string dbPath = builder.DataSource;
            string folder = Path.GetDirectoryName(dbPath)!;

            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
                Console.WriteLine($"Created folder: {folder}");
            }

            if (!File.Exists(dbPath))
            {
                using (File.Create(dbPath)) { }
                Console.WriteLine($"Created database file: {dbPath}");
            }
        }
    }

    // Get SQLite version for logging
    private string GetSQLiteVersion()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT sqlite_version();";
        return cmd.ExecuteScalar()?.ToString() ?? "Unknown";
    }

    // Create Accounts and Transactions tables if they do not exist
    private void CreateTablesIfNotExist()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = CreateAccountsTableSql;
        cmd.ExecuteNonQuery();

        cmd.CommandText = CreateTransactionsTableSql;
        cmd.ExecuteNonQuery();

        Console.WriteLine("Ensured Accounts and Transactions tables exist.");
    }

    // Transaction helper to execute multiple operations atomically or rollback on failure
    public void ExecuteInSQLTransaction(Action action)
    {
        using var transaction = _connection.BeginTransaction();
        try
        {
            action();
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Adds a new account to the repository
    /// </summary>
    /// <param name="account">The account to add</param>
    public void Add(Account account)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Accounts (AccountNumber, OwnerName, Balance, CreatedAt)
            VALUES (@num, @name, @bal, @created);
        """;
        cmd.Parameters.AddWithValue("@num", account.AccountNumber);
        cmd.Parameters.AddWithValue("@name", account.Name);
        cmd.Parameters.AddWithValue("@bal", account.Balance);
        cmd.Parameters.AddWithValue("@created", DateTime.UtcNow);

        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Retrieves an account by account number
    /// </summary>
    /// <param name="accountNumber">The account number to retrieve</param>
    /// <returns>The account if found, otherwise null</returns>
    public Account? Get(int accountNumber)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            SELECT Id, AccountNumber, OwnerName, Balance
            FROM Accounts
            WHERE AccountNumber = @num;
        """;
        cmd.Parameters.AddWithValue("@num", accountNumber);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        return new Account
        {
            Id = reader.GetInt32(0),
            AccountNumber = reader.GetInt32(1),
            Name = reader.GetString(2),
            Balance = reader.GetDecimal(3)
        };
    }

    /// <summary>
    /// Updates an account in the database
    /// </summary>
    /// <param name="account">The account to update</param>
    public void Update(Account account)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            UPDATE Accounts
            SET Balance = @bal,
                OwnerName = @name
            WHERE AccountNumber = @num;
        """;
        cmd.Parameters.AddWithValue("@bal", account.Balance);
        cmd.Parameters.AddWithValue("@name", account.Name);
        cmd.Parameters.AddWithValue("@num", account.AccountNumber);

        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Adds a transaction record for the specified account
    /// </summary>
    /// <param name="accountNumber">The account number to add the transaction for</param>
    /// <param name="amount">The amount of the transaction</param>
    /// <param name="type">The type of the transaction - deposit/withdrawal</param>
    /// <exception cref="InvalidOperationException"></exception>
    public void AddTransaction(int accountNumber, decimal amount, string type)
    {
        // Get internal Account Id first
        using var getIdCmd = _connection.CreateCommand();
        getIdCmd.CommandText = "SELECT Id FROM Accounts WHERE AccountNumber = @num;";
        getIdCmd.Parameters.AddWithValue("@num", accountNumber);

        var accountIdObj = getIdCmd.ExecuteScalar();
        if (accountIdObj == null)
            throw new InvalidOperationException($"Account {accountNumber} not found.");

        int accountId = Convert.ToInt32(accountIdObj);

        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Transactions (AccountId, Amount, Type, CreatedAt)
            VALUES (@accId, @amt, @type, @time);
        """;

        cmd.Parameters.AddWithValue("@accId", accountId);
        cmd.Parameters.AddWithValue("@amt", amount);
        cmd.Parameters.AddWithValue("@type", type);
        cmd.Parameters.AddWithValue("@time", DateTime.UtcNow);

        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Retrieves all accounts
    /// </summary>
    /// <returns>A collection of accounts</returns>
    public IEnumerable<Account> GetAll()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT AccountNumber, OwnerName, Balance FROM Accounts;";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            yield return new Account
            {
                AccountNumber = reader.GetInt32(0),
                Name = reader.GetString(1),
                Balance = reader.GetDecimal(2)
            };
        }
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}
