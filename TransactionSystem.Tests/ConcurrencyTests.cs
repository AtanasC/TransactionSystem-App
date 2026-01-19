using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TransactionSystem.Interfaces;
using TransactionSystem.Services;
using TransactionSystemTests.Mocks;

namespace TransactionSystemTests
{
    [TestFixture]
    public class ConcurrencyTests
    {
        private IAccountRepository _repository = null!;
        private AccountService _service = null!;

        [SetUp]
        public void Setup()
        {
            _repository = new InMemoryAccountRepository();
            _service = new AccountService(_repository, 200); // Set lock timeout to 200ms for testing
            _service.CreateAccount("Test", 1, 1000m);
        }

        [TearDown]
        public void TearDown()
        {
            _service?.Dispose();
        }

        [Test]
        public async Task ConcurrentWithdrawAndDeposit_ShouldRevealConcurrencyLimits()
        {
            var tasks = new List<Task<string>>();

            // Start multiple concurrent withdrawals and deposits
            for (int i = 0; i < 5; i++)
            {
                tasks.Add(Task.Run(() => _service.WithdrawAsync(1, 100)));
                tasks.Add(Task.Run(() => _service.DepositAsync(1, 50)));
            }

            // Wait for all tasks to finish
            var results = await Task.WhenAll(tasks);

            // Count successes and failures
            int successfulWithdraws = results.Count(r => r.Contains("Withdrawal successful"));
            int successfulDeposits = results.Count(r => r.Contains("Deposit successful"));
            int failedWithdraws = results.Count(r => r.Contains("System busy for Withdraw"));
            int failedDeposits = results.Count(r => r.Contains("System busy for Deposit"));

            // Log summary
            TestContext.Out.WriteLine($"Successful Withdrawals: {successfulWithdraws}");
            TestContext.Out.WriteLine($"Failed Withdrawals: {failedWithdraws}");
            TestContext.Out.WriteLine($"Successful Deposits: {successfulDeposits}");
            TestContext.Out.WriteLine($"Failed Deposits: {failedDeposits}");

            // Calculate expected final balance based on actual applied operations
            decimal expectedFinal = 1000m - successfulWithdraws * 100 + successfulDeposits * 50;
            decimal actualFinal = (await _service.GetBalanceAsync(1)).Balance;

            // Assert final balance matches applied operations
            Assert.That(actualFinal, Is.EqualTo(expectedFinal), $"Final balance does not match expected after concurrent operations. Expected: {expectedFinal}, Actual: {actualFinal}");

            // Assert that at least one operation hit concurrency limit
            Assert.That(failedWithdraws + failedDeposits, Is.GreaterThan(0), $"No concurrency failures detected, test may not be stressing locks. {failedWithdraws} withdraw failures, {failedDeposits} deposit failures.");
        }
    }
}
