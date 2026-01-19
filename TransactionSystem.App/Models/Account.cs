namespace TransactionSystem.Models;

// Model for an account
public class Account
{
    public int Id { get; set; }
    public int AccountNumber { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Balance { get; set; }
}