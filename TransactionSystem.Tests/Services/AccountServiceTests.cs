using NUnit.Framework;
using System;
using System.Threading.Tasks;
using TransactionSystem.Interfaces;
using TransactionSystem.Models;
using TransactionSystem.Services;
using TransactionSystemTests.Mocks;
using TransactionSystemTests.Models;

namespace TransactionSystem.Tests.Services
{
    [TestFixture]
    public class AccountServiceTests
    {
        private IAccountRepository _repository = null!;
        private AccountService _service = null!;

        [SetUp]
        public void Setup()
        {
            _repository = new InMemoryAccountRepository();
            _service = new AccountService(_repository);
        }

        [TearDown]
        public void TearDown()
        {
            _service?.Dispose();
        }

        #region Account Tests
        [Test]
        public void CreateAccount_ShouldAddAccount()
        {
            var account = TestAccounts.Dimitar;
            _service.CreateAccount(account.Name, account.Id, account.Balance);

            var stored = _repository.Get(account.Id);
            Assert.That(stored, Is.Not.Null);
            Assert.That(stored!.Balance, Is.EqualTo(account.Balance));
            Assert.That(stored.Name, Is.EqualTo(account.Name));
        }

        [Test]
        public void CreateAccount_DuplicateId_ShouldReturnError()
        {
            var account = TestAccounts.Dimitar;
            _service.CreateAccount(account.Name, account.Id, account.Balance);

            var ex = Assert.Throws<InvalidOperationException>(() =>
                _service.CreateAccount("Another", account.Id, 100m));
            Assert.That(ex!.Message, Does.Contain("already exists"));
        }

        [Test]
        public void CreateAccount_NegativeBalance_ShouldReturnError()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                _service.CreateAccount("Invalid", 99, -50m));
            Assert.That(ex!.Message, Does.Contain("cannot be negative"));
        }

        [Test]
        public void CreateAccount_EmptyName_ShouldReturnError()
        {
            var ex = Assert.Throws<ArgumentException>(() =>
                _service.CreateAccount("", 100, 50m));
            Assert.That(ex!.Message, Does.Contain("Name cannot be empty"));
        }
        #endregion

        #region Deposit Tests
        [Test]
        public async Task Deposit_ShouldIncreaseBalance()
        {
            var account = TestAccounts.Atanas;
            _service.CreateAccount(account.Name, account.Id, account.Balance);

            await _service.DepositAsync(account.Id, 50m);
            var balance = (await _service.GetBalanceAsync(account.Id)).Balance;

            Assert.That(balance, Is.EqualTo(account.Balance + 50m));
        }

        [Test]
        public void Deposit_NegativeAmount_ShouldReturnError()
        {
            var account = TestAccounts.Atanas;
            _service.CreateAccount(account.Name, account.Id, account.Balance);

            var ex = Assert.ThrowsAsync<ArgumentException>(async () =>
                await _service.DepositAsync(account.Id, -10m));
            Assert.That(ex!.Message, Does.Contain("must be positive"));
        }

        [Test]
        public void Deposit_NonExistentAccount_ShouldReturnError()
        {
            var ex = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await _service.DepositAsync(999, 50m));
            Assert.That(ex!.Message, Does.Contain("does not exist"));
        }
        #endregion

        #region Withdraw Tests
        [Test]
        public async Task Withdraw_ShouldDecreaseBalance()
        {
            // Use the mock account from TestAccounts
            var accountNumber = TestAccounts.Dimitar.AccountNumber;

            // Make fresh account
            _repository.Add(new Account
            {
                AccountNumber = accountNumber,
                Name = TestAccounts.Dimitar.Name,
                Balance = TestAccounts.Dimitar.Balance
            });

            // Perform withdrawal
            await _service.WithdrawAsync(accountNumber, 50m);

            // Get updated balance
            var updatedBalance = (await _service.GetBalanceAsync(accountNumber)).Balance;

            // Assert
            Assert.That(updatedBalance, Is.EqualTo(50m)); // 100 - 50
        }

        [Test]
        public async Task Withdraw_InsufficientBalance_ShouldReturnError()
        {
            var account = TestAccounts.Atanas;
            _service.CreateAccount(account.Name, account.Id, account.Balance);

            var result = await _service.WithdrawAsync(account.Id, 200m);
            Assert.That(result, Does.Contain("Insufficient balance"));
        }

        [Test]
        public void Withdraw_NegativeAmount_ShouldReturnError()
        {
            var account = TestAccounts.Atanas;
            _service.CreateAccount(account.Name, account.Id, account.Balance);

            var caughtException = Assert.ThrowsAsync<ArgumentException>(async () =>
                await _service.WithdrawAsync(1, -50m));

            Assert.That(caughtException!.Message, Does.Contain("must be positive"));
        }

        [Test]
        public void Withdraw_NonExistentAccount_ShouldReturnError()
        {
            var ex = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await _service.WithdrawAsync(999, 50m));
            Assert.That(ex!.Message, Does.Contain("does not exist"));
        }
        #endregion

        #region Balance Tests
        [Test]
        public async Task GetBalance_ShouldReturnCorrectBalance()
        {
            var account = TestAccounts.Nikola;
            _service.CreateAccount(account.Name, account.Id, account.Balance);

            var balance = (await _service.GetBalanceAsync(account.Id)).Balance;
            Assert.That(balance, Is.EqualTo(account.Balance));
        }

        [Test]
        public void GetBalance_NonExistentAccount_ShouldReturnError()
        {
            var ex = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await _service.GetBalanceAsync(999));
            Assert.That(ex!.Message, Does.Contain("does not exist"));
        }
        #endregion

        #region Transfer Tests
        [Test]
        public async Task Transfer_ShouldMoveFundsBetweenAccounts()
        {
            var dimitar = TestAccounts.Dimitar;
            var atanas   = TestAccounts.Atanas;

            _service.CreateAccount(dimitar.Name, dimitar.Id, dimitar.Balance);
            _service.CreateAccount(atanas.Name, atanas.Id, atanas.Balance);

            await _service.TransferAsync(dimitar.Id, atanas.Id, 50m);

            var balanceA = (await _service.GetBalanceAsync(dimitar.Id)).Balance;
            var balanceB = (await _service.GetBalanceAsync(atanas.Id)).Balance;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(balanceA, Is.EqualTo(dimitar.Balance - 50m));
                Assert.That(balanceB, Is.EqualTo(atanas.Balance + 50m));
            }
        }
        #endregion
    }
}