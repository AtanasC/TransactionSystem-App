using System.Threading.Tasks;
using TransactionSystem.Models;

namespace TransactionSystem.Interfaces
{
    public interface IAccountService
    {
        /// <summary>
        /// Creates a new account with the specified details.
        /// </summary>
        /// <param name="name">Account holder's name.</param>
        /// <param name="accountNumber">Unique account number.</param>
        /// <param name="initialBalance">Initial balance of the account.</param>
        /// <returns>Result message.</returns>
        string CreateAccount(string name, int accountNumber, decimal initialBalance);

        /// <summary>
        /// Deposits a specified amount into the account asynchronously.
        /// </summary>
        /// <param name="accountNumber">Account number to deposit into.</param>
        /// <param name="amount">Amount to deposit.</param>
        /// <returns>Result message.</returns>
        Task<string> DepositAsync(int accountNumber, decimal amount);

        /// <summary>
        /// Withdraws a specified amount from the account asynchronously.
        /// </summary>
        /// <param name="accountNumber">Account number to withdraw from.</param>
        /// <param name="amount">Amount to withdraw.</param>
        /// <returns>Result message.</returns>
        Task<string> WithdrawAsync(int accountNumber, decimal amount);

        /// <summary>
        /// Retrieves the current balance of the account asynchronously.
        /// </summary>
        /// <param name="accountNumber">Account number to check.</param>
        /// <returns>A tuple containing the result message and the current balance.</returns>
        Task<(string Result, decimal Balance)> GetBalanceAsync(int accountNumber);

        /// <summary>
        /// Transfers a specified amount from one account to another asynchronously.
        /// </summary>
        /// <param name="fromAccountNumber">Source account number.</param>
        /// <param name="toAccountNumber">Destination account number.</param>
        /// <param name="amount">Amount to transfer.</param>
        /// <returns>Result message.</returns>
        Task<string> TransferAsync(int fromAccountNumber, int toAccountNumber, decimal amount);
    }
}
