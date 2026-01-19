using System;
using System.Collections.Generic;
using TransactionSystem.Models;
    
namespace TransactionSystem.Interfaces;

// Interface for account repository
public interface IAccountRepository
{
    void Add(Account account);
    Account? Get(int accountNumber);
    void Update(Account account);
    IEnumerable<Account> GetAll();
    void AddTransaction(int accountNumber, decimal amount, string type);
    void ExecuteInSQLTransaction(Action action);
}