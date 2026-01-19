// TransactionSystemTests/Models/TestAccounts.cs
using TransactionSystem.Models;

namespace TransactionSystemTests.Models
{
    public static class TestAccounts
    {
        public static Account Dimitar => new Account { Id = 1, Name = "Dimitar", Balance = 100m };
        public static Account Atanas   => new Account { Id = 2, Name = "Atanas", Balance = 50m };
        public static Account Nikola => new Account { Id = 3, Name = "Nikola", Balance = 0m };
    }
}
