using System;

namespace TransactionSystem.Models
{
    // Model for a transaction
    public class Transaction
    {
        public long Id { get; set; }
        public int AccountId { get; set; }
        public decimal Amount { get; set; }
        public string Type { get; set; } = string.Empty; // Deposit / Withdraw / Transfer
        public DateTime CreatedAt { get; set; }
    }
}