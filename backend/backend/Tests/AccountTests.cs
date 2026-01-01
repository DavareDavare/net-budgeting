using backend.Models;
using backend.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace backend.Tests
{
    public class AccountTests
    {
        private AppDbContext GetInMemoryDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        private TransactionSchedulerService GetScheduler(AppDbContext db)
        {
            // Fake scope factory to return our in-memory db
            var services = new ServiceCollection();
            services.AddSingleton(db);
            var provider = services.BuildServiceProvider();

            var scopeFactory = new FakeScopeFactory(provider);
            return new TransactionSchedulerService(scopeFactory);
        }

        [Fact]
        public async Task AccountBalance_WithIncomeAndSpendingTransactions()
        {
            var db = GetInMemoryDb();

            // Arrange account
            var account = new Account
            {
                Id = 1,
                Name = "Checking",
                StartingBalance = 1000
            };
            db.Accounts.Add(account);
            await db.SaveChangesAsync();

            // Add planned transaction (spending)
            db.PlannedTransactions.Add(new PlannedTransaction
            {
                AccountId = account.Id,
                Description = "Rent",
                Amount = 300,
                IsIncome = false,
                PlannedDate = DateTime.UtcNow.Date
            });

            // Add recurring transaction (income) due today
            db.RecurringTransactions.Add(new RecurringTransaction
            {
                AccountId = account.Id,
                Description = "Salary",
                Amount = 1000,
                Recurrence = RecurrenceType.Monthly,
                StartDate = DateTime.UtcNow.Date.AddDays(-1), // start before today
                LastExecuted = DateTime.UtcNow.Date.AddDays(-1) // ensure it's due
            });

            await db.SaveChangesAsync();

            // Act: run scheduler to apply transactions
            var scheduler = GetScheduler(db);
            await scheduler.ExecutePlannedTransactionsAsync(db, CancellationToken.None);
            await scheduler.ExecuteRecurringTransactionsAsync(db, CancellationToken.None);

            // Reload account with transactions
            var savedAccount = await db.Accounts
                .Include(a => a.Transactions)
                .FirstAsync(a => a.Id == account.Id);

            // Balance calculation using transactions applied by scheduler
            double balance = savedAccount.StartingBalance;
            foreach (var t in savedAccount.Transactions)
            {
                balance += t is Income ? t.Amount : -t.Amount;
            }

            // Assert: 1000 + 1000 - 300 = 1700
            Assert.Equal(1700, balance);
        }

        // Helper fake scope factory for scheduler
        private class FakeScopeFactory : IServiceScopeFactory
        {
            private readonly IServiceProvider _provider;
            public FakeScopeFactory(IServiceProvider provider) => _provider = provider;
            public IServiceScope CreateScope() => new FakeScope(_provider);
            private class FakeScope : IServiceScope
            {
                private readonly IServiceProvider _provider;
                public FakeScope(IServiceProvider provider) => _provider = provider;
                public IServiceProvider ServiceProvider => _provider;
                public void Dispose() { }
            }
        }
    }
}
