using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using TransactionSystem.Interfaces;
using TransactionSystem.Models;

namespace TransactionSystemTests.Mocks
{
    public class InMemoryAccountRepository : IAccountRepository
    {
        private readonly ConcurrentDictionary<int, Account> _accounts = new();

        // Adds a new account to the repository
        public void Add(Account account)
        {
            _accounts[account.AccountNumber] = account;
        }

        // Retrieves an account by account number
        public Account? Get(int accountNumber)
        {
            _accounts.TryGetValue(accountNumber, out var account);
            return account;
        }

        // Updates an existing account in the repository
        public void Update(Account account)
        {
            _accounts[account.AccountNumber] = account;
        }

        // Retrieves all accounts
        public IEnumerable<Account> GetAll()
        {
            return _accounts.Values.ToList();
        }

        public void AddTransaction(int accountNumber, decimal amount, string type)
        {
            // In-memory mock does not store transactions; method included for interface compliance.
        }

        public void ExecuteInSQLTransaction(System.Action action)
        {
            // In-memory mock does not support transactions; simply execute the action.
            action();
        }
    }
}
