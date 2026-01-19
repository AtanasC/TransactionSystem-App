using NUnit.Framework;
using TransactionSystem.Interfaces;
using TransactionSystem.Models;
using TransactionSystem.Services;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TransactionSystemTests.Mocks;

namespace TransactionSystem.Tests.Services
{
    [TestFixture]
    public class AccountLockStressTests
    {
        private IAccountRepository _repository = null!;
        private AccountService _service = null!;

        [SetUp]
        public void Setup()
        {
            _repository = new InMemoryAccountRepository();
            _service = new AccountService(_repository, 200); // Set lock timeout to 200ms for testing
            _service.CreateAccount("StressTest", 1, 1000m);
        }

        [TearDown]
        public void TearDown()
        {
            _service?.Dispose();
        }

        [Test]
        public async Task StressTestConcurrentWithdrawAndDeposit_ShouldRespectLocks()
        {
            int iterations = 50; //number of deposits/withdrawals each
            var tasks = new List<Task>();

            for (int i = 0; i < iterations; i++)
            {
                // Wrap each operation in a retry loop until it succeeds
                tasks.Add(Task.Run(async () =>
                {
                    bool done = false;
                    while (!done)
                    {
                        var result = await _service.WithdrawAsync(1, 10);
                        if (result.Contains("Withdrawal successful")) done = true;
                        else await Task.Delay(1); // wait 1ms and retry
                    }
                }));

                tasks.Add(Task.Run(async () =>
                {
                    bool done = false;
                    while (!done)
                    {
                        var result = await _service.DepositAsync(1, 5);
                        if (result.Contains("Deposit successful")) done = true;
                        else await Task.Delay(1); // wait 1ms before retry
                    }
                }));
            }

            // Wait for all tasks to finish
            await Task.WhenAll(tasks);

            // Calculate expected final balance
            decimal expectedBalance = 1000m - (iterations * 10) + (iterations * 5);
            decimal actualBalance = (await _service.GetBalanceAsync(1)).Balance;

            TestContext.Out.WriteLine($"Expected Final Balance: {expectedBalance}");
            TestContext.Out.WriteLine($"Actual Final Balance: {actualBalance}");

            // Assert the balance matches expected value
            Assert.That(actualBalance, Is.EqualTo(expectedBalance), "Final balance does not match expected after stress test.");

            TestContext.Out.WriteLine("Stress test completed successfully and locks correctly prevented race conditions.");
        }
    }
}
