using System;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using TransactionSystem.Data;
using TransactionSystem.Services;

Console.OutputEncoding = Encoding.UTF8;

// SQLite database file
string connectionString = "Data Source=Data/transactions.db";

// Wrap repository & service in using to ensure Dispose is called
using var repository = new AccountRepository(connectionString);
using var service = new AccountService(repository);

Console.WriteLine("Application ready to perform operations.");

while (true)
{
    Console.WriteLine("1. Create Account");
    Console.WriteLine("2. Deposit");
    Console.WriteLine("3. Withdraw");
    Console.WriteLine("4. Check Balance");
    Console.WriteLine("5. Transfer Money");
    Console.WriteLine("6. Exit");
    Console.Write("Select option: ");
    var choice = Console.ReadLine();

    try
    {
        switch (choice)
        {
            case "1": await CreateAccountAsync(); break;
            case "2": await DepositAsync(); break;
            case "3": await WithdrawAsync(); break;
            case "4": await CheckBalanceAsync(); break;
            case "5": await TransferAsync(); break;
            case "6":
                Console.WriteLine("Exiting application.");
                return; // Dispose automatically called
            default:
                Console.WriteLine("Invalid option. Please select 1-6.");
                break;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Unexpected error: {ex.Message}");
    }

    Console.WriteLine();
}

// Async operation helpers
async Task CreateAccountAsync()
{
    string name = Prompt("Name: ");
    int accountNumber = PromptInt("Account Number: ");
    decimal initialBalance = PromptDecimal("Initial Balance: ");

    string result = service.CreateAccount(name, accountNumber, initialBalance);
    LogResult(result);
}

async Task DepositAsync()
{
    int accountNumber = PromptInt("Account Number: ");
    decimal amount = PromptDecimal("Amount: ");

    string result = await service.DepositAsync(accountNumber, amount);
    LogResult(result);
}

async Task WithdrawAsync()
{
    int accountNumber = PromptInt("Account Number: ");
    decimal amount = PromptDecimal("Amount: ");

    string result = await service.WithdrawAsync(accountNumber, amount);
    LogResult(result);
}

async Task CheckBalanceAsync()
{
    int accountNumber = PromptInt("Account Number: ");
    var (msg, balance) = await service.GetBalanceAsync(accountNumber);

    if (!string.IsNullOrEmpty(msg))
        Console.WriteLine($"Output: {msg}");

    if (balance >= 0)
    {
        var bgCulture = new CultureInfo("bg-BG") { NumberFormat = { CurrencySymbol = "EUR" } };
        Console.WriteLine(balance.ToString("C", bgCulture));
    }
}

async Task TransferAsync()
{
    int from = PromptInt("From Account Number: ");
    int to = PromptInt("To Account Number: ");
    decimal amount = PromptDecimal("Amount: ");

    string result = await service.TransferAsync(from, to, amount);
    LogResult(result);
}

// Input helpers
string Prompt(string message)
{
    Console.Write(message);
    return Console.ReadLine()!;
}

int PromptInt(string message)
{
    while (true)
    {
        if (int.TryParse(Prompt(message), out int val))
            return val;
        Console.WriteLine("Invalid number. Try again.");
    }
}

decimal PromptDecimal(string message)
{
    while (true)
    {
        if (decimal.TryParse(Prompt(message), out decimal val))
            return val;
        Console.WriteLine("Invalid decimal. Try again.");
    }
}

void LogResult(string? msg)
{
    if (!string.IsNullOrEmpty(msg))
        Console.WriteLine($"Output: {msg}");
}
