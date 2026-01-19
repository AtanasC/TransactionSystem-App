# TransactionSystem

**TransactionSystem** is a .NET 10 console application that simulates a simple banking system, supporting account management, deposits, withdrawals, transfers, and concurrency-safe operations.

It includes a **service layer**, a **repository layer** for data access, and **unit tests** for all critical operations.

---

## Project Structure

* **TransactionSystem.App/** - Main console application

  * **Data/** - SQLite database and SQL scripts

    * AccountRepository
    * `transactions.db` - Local database (ignored in Git)
  * **Models/** - Account, Transaction models
  * **Services/** - AccountService, transaction logic
  * `Program.cs` - Main program sequence
* **TransactionSystem.Tests/** - Unit tests using NUnit

  * **Mocks/** - Mock repositories for testing
  * **Models/** - Test account data
  * **Services/** - Mock services for testing
  * **AccountLockStressTests and ConcurrencyTests** - Tests to verify concurency and locking works correctly

---

## Features

* Create new accounts with name, account number, and initial balance.
* Deposit and withdraw money with concurrency-safe locking.
* Transfer funds between accounts.
* Check account balances.
* Unit tests with NUnit to ensure correct behavior and concurrency handling.

---

## Getting Started

### Prerequisites

* [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
* SQLite (for local database access)
* A code editor like Visual Studio, VS Code, or JetBrains Rider.

### Running the Application

1. Clone the repository:

```bash
git clone https://github.com/yourusername/TransactionSystem.git
cd TransactionSystem
```

2. Navigate to the app folder:

```bash
cd TransactionSystem.App
```

3. Build and run the application:

```bash
dotnet build
dotnet run
```

Follow the console prompts to create accounts, deposit, withdraw, and transfer funds.

---

### Running Unit Tests

1. Navigate to the test project:

```bash
cd TransactionSystem.Tests
```

2. Run all NUnit tests:

```bash
dotnet test
```

All tests use **mock repositories** and **predefined test accounts** to validate functionality without modifying the real database.
