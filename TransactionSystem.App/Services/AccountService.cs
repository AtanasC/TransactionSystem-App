using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using TransactionSystem.Interfaces;
using TransactionSystem.Models;

namespace TransactionSystem.Services;

public class AccountService : IAccountService, IDisposable
{
    private readonly IAccountRepository _repository;

    // Each account has a lock to prevent concurrent operations on the same account
    private readonly ConcurrentDictionary<int, SemaphoreSlim> _accountLocks = new();

    // Delay between operations
    private readonly int _operationDelay;

    public AccountService(IAccountRepository repository, int operationDelay = 0)
    {
        _repository = repository;
        _operationDelay = operationDelay;
    }

    
    /// <summary>
    /// Generate a short unique operation ID for logging
    /// </summary>
    /// <returns></returns>
    private string NewOpId()
    {
        Guid guid = Guid.NewGuid();
        string s = guid.ToString("N");
        return s.Substring(0, 8);
    }

    /// <summary>
    /// Get or create the lock for the specified account number
    /// </summary>
    /// <param name="accountNumber">The account number to get the lock for.</param>
    /// <returns>
    /// A SemaphoreSlim instance for the specified account number.
    /// </returns>
    private SemaphoreSlim GetLock(int accountNumber)
        => _accountLocks.GetOrAdd(accountNumber, _ => new SemaphoreSlim(1, 1));

    private async Task<bool> AcquireLockAsync(SemaphoreSlim accountLock, string operation, string opId)
    {
        if (!await accountLock.WaitAsync(10))
        {
            Console.WriteLine($"[Op {opId}] System busy for {operation}");
            return false;
        }

        Console.WriteLine($"[Op {opId}] Lock ACQUIRED for {operation}");
        return true;
    }

    /// <summary>
    /// Create a new account
    /// </summary>
    /// <param name="name">The name of the account holder.</param>
    /// <param name="accountNumber">The account number to create.</param>
    /// <param name="initialBalance">The initial balance for the account.</param>
    /// <returns>
    /// A string indicating the result of the operation.
    /// </returns>
    public string CreateAccount(string name, int accountNumber, decimal initialBalance)
    {
        if (string.IsNullOrWhiteSpace(name))
        throw new ArgumentException("Name cannot be empty");

        if (initialBalance < 0)
            throw new ArgumentException("Balance cannot be negative");

        if (_repository.Get(accountNumber) != null)
            throw new InvalidOperationException("Account already exists");

        var account = new Account
        {
            AccountNumber = accountNumber,
            Name = name,
            Balance = initialBalance
        };

        _repository.Add(account);
        _accountLocks.TryAdd(accountNumber, new SemaphoreSlim(1, 1));

        return "Account created successfully.";
    }

    /// <summary>
    /// Deposit money into an account asynchronously
    /// </summary>
    /// <param name="accountNumber">The account number to deposit into.</param>
    /// <param name="amount">The amount to deposit.</param>
    /// <returns>
    /// A string indicating the result of the operation.
    /// </returns>
    public async Task<string> DepositAsync(int accountNumber, decimal amount)
    {
        var opId = NewOpId();
        var accountLock = GetLock(accountNumber);

        Console.WriteLine($"[Op {opId}] Deposit START (Thread {Environment.CurrentManagedThreadId})");

        if (!await AcquireLockAsync(accountLock, "Deposit", opId))
            return $"[Op {opId}] System busy for Deposit";

        try
        {
            if (amount <= 0)
                throw new ArgumentException("Deposit amount must be positive");

            var account = _repository.Get(accountNumber);
            if (account == null)
                throw new InvalidOperationException("Account does not exist");

            if (_operationDelay > 0)
                await Task.Delay(_operationDelay); // only delays for testing

            account.Balance += amount;

            _repository.ExecuteInSQLTransaction(() =>
            {
                _repository.AddTransaction(accountNumber, amount, "Deposit");
                _repository.Update(account);
            });

            Console.WriteLine($"[Op {opId}] Deposit COMPLETED");
            return $"[Op {opId}] Deposit successful";
        }
        finally
        {
            accountLock.Release();
        }
    }

    /// <summary>
    /// Withdraw money from an account asynchronously
    /// </summary>
    /// <param name="accountNumber">The account number to withdraw from.</param>
    /// <param name="amount">The amount to withdraw.</param>
    /// <returns>
    /// A string indicating the result of the operation.
    /// </returns>
    public async Task<string> WithdrawAsync(int accountNumber, decimal amount)
    {
        var opId = NewOpId();
        var accountLock = GetLock(accountNumber);

        Console.WriteLine($"[Op {opId}] Withdraw START (Thread {Environment.CurrentManagedThreadId})");

        if (!await AcquireLockAsync(accountLock, "Withdraw", opId))
            return $"[Op {opId}] System busy for Withdraw";

        try
        {
            if (amount <= 0)
                throw new ArgumentException("Withdrawal amount must be positive");

            var account = _repository.Get(accountNumber);
            if (account == null)
                throw new InvalidOperationException("Account does not exist");

            if (_operationDelay > 0)
                await Task.Delay(_operationDelay); // only delays for testing

            if (account.Balance < amount)
                return $"[Op {opId}] Insufficient balance";

            account.Balance -= amount;

            _repository.ExecuteInSQLTransaction(() =>
            {
                _repository.AddTransaction(accountNumber, -amount, "Withdraw");
                _repository.Update(account);
            });

            Console.WriteLine($"[Op {opId}] Withdraw COMPLETED");
            return $"[Op {opId}] Withdrawal successful";
        }
        finally
        {
            accountLock.Release();
        }
    }

    /// <summary>
    /// Transfer money from one account to another asynchronously
    /// </summary>
    /// <param name="fromAccountNumber">The account number to transfer from.</param>
    /// <param name="toAccountNumber">The account number to transfer to.</param>
    /// <param name="amount">The amount to transfer.</param>
    /// <returns>
    /// A string indicating the result of the operation.
    /// </returns>
    public async Task<string> TransferAsync(int fromAccountNumber, int toAccountNumber, decimal amount)
    {
        var opId = NewOpId();

        // Acquire locks in account-number order to prevent deadlocks
        int first = Math.Min(fromAccountNumber, toAccountNumber);
        int second = Math.Max(fromAccountNumber, toAccountNumber);

        var firstLock = GetLock(first);
        var secondLock = GetLock(second);

        Console.WriteLine($"[Op {opId}] Transfer START {fromAccountNumber} → {toAccountNumber}");

        if (!await AcquireLockAsync(firstLock, "Transfer", opId))
            return $"[Op {opId}] System busy for Transfer";

        try
        {
            if (!await AcquireLockAsync(secondLock, "Transfer", opId))
                return $"[Op {opId}] System busy for Transfer";

            try
            {
                await Task.Delay(200); // simulate validation

                var from = _repository.Get(fromAccountNumber);
                var to = _repository.Get(toAccountNumber);

                if (from == null || to == null)
                    return $"[Op {opId}] Account not found";

                if (from.Balance < amount)
                    return $"[Op {opId}] Insufficient balance";

                if (_operationDelay > 0)
                    await Task.Delay(_operationDelay); // only delays for testing

                from.Balance -= amount;
                to.Balance += amount;

                _repository.ExecuteInSQLTransaction(() =>
                {
                    _repository.AddTransaction(fromAccountNumber, -amount, "TransferOut");
                    _repository.AddTransaction(toAccountNumber, amount, "TransferIn");
                    _repository.Update(from);
                    _repository.Update(to);
                }); 

                Console.WriteLine($"[Op {opId}] Transfer COMPLETED");
                return $"[Op {opId}] Transfer successful";
            }
            finally
            {
                secondLock.Release();
            }
        }
        finally
        {
            firstLock.Release();
        }
    }

    
    /// <summary>
    /// Get the balance of an account asynchronously
    /// </summary>
    /// <param name="accountNumber">The account number to get the balance for.</param>
    /// <returns>
    /// A tuple containing the result message and the account balance.
    /// </returns>
    public async Task<(string Result, decimal Balance)> GetBalanceAsync(int accountNumber)
    {
        var opId = NewOpId();
        var accountLock = GetLock(accountNumber);

        Console.WriteLine($"[Op {opId}] GetBalance START");

        if (!await AcquireLockAsync(accountLock, "GetBalance", opId))
            return ($"[Op {opId}] System busy for GetBalance", 0);

        try
        {
            var account = _repository.Get(accountNumber);
            if (account == null)
                throw new InvalidOperationException("Account does not exist");

            return ($"[Op {opId}] Balance retrieved", account.Balance);
        }
        finally
        {
            accountLock.Release();
        }
    }

    // Dispose the repository and account locks
    public void Dispose()
    {
        // Dispose repository if it implements IDisposable
        if (_repository is IDisposable disposableRepo)
            disposableRepo.Dispose();

        // Dispose all account locks
        foreach (var sem in _accountLocks.Values)
            sem.Dispose();
    }
}
