using backend.Controllers;
using backend.Models;
using backend.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace backend.Tests
{
    public class TransactionTests
    {
        private AppDbContext GetInMemoryDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        private TransactionSchedulerServiceTestWrapper GetScheduler(AppDbContext db)
        {
            return new TransactionSchedulerServiceTestWrapper(db);
        }

        // -----------------------------
        // Transaction model tests
        // -----------------------------

        [Fact]
        public void CreateIncomeTransaction()
        {
            var income = new Income();
            Assert.Contains("Income", income.Tags);
            Assert.DoesNotContain("Spending", income.Tags);
        }

        [Fact]
        public void CreateSpendingTransaction()
        {
            var spending = new Spending();
            Assert.Contains("Spending", spending.Tags);
            Assert.DoesNotContain("Income", spending.Tags);
        }

        [Fact]
        public void ExecuteCommonChecks() // Remove Duplicates and invalid Tags (Spending tag on Income, vice versa)
        {
            var income = new Income();
            income.Tags.Add("Spending");
            income.Tags.Add("Income"); // duplicate

            var result = TransactionController.CommonChecks(income);

            Assert.Single(result.Tags);
            Assert.Contains("Income", result.Tags);
            Assert.DoesNotContain("Spending", result.Tags);
        }

        // -----------------------------
        // Persistence tests
        // -----------------------------

        [Fact]
        public async Task SaveTransaction()
        {
            var db = GetInMemoryDb();

            var income = new Income { Description = "Salary", Amount = 2000 };
            db.Transactions.Add(income);
            await db.SaveChangesAsync();

            var saved = await db.Transactions.FirstAsync();
            Assert.IsType<Income>(saved);
            Assert.Equal("Salary", saved.Description);
        }

        [Fact]
        public async Task GetTransactionByTags()
        {
            var db = GetInMemoryDb();

            db.Transactions.AddRange(
                new Income { Description = "Salary", Tags = { "Work" } },
                new Spending { Description = "Rent", Tags = { "Home" } }
            );

            await db.SaveChangesAsync();

            var queryTags = new[] { "Income", "Work" };

            var results = db.Transactions
                .AsEnumerable() // client-side
                .Where(t => queryTags.All(tag => t.Tags.Contains(tag)))
                .ToList();

            Assert.Single(results);
            Assert.Equal("Salary", results.First().Description);
        }

        // -----------------------------
        // Scheduler tests
        // -----------------------------

        [Fact]
        public async Task PlannedTransactionToTransaction()
        {
            var db = GetInMemoryDb();
            var scheduler = GetScheduler(db);

            db.PlannedTransactions.Add(new PlannedTransaction
            {
                Description = "Buy groceries",
                Amount = -50,
                IsIncome = false,
                PlannedDate = DateTime.UtcNow.Date,
                AccountId = 1
            });

            await db.SaveChangesAsync();

            await scheduler.ExecutePlannedTransactionsAsync(CancellationToken.None);

            Assert.Single(db.Transactions);
            Assert.Empty(db.PlannedTransactions);

            var tx = db.Transactions.First();
            Assert.IsType<Spending>(tx);
            Assert.Equal("Buy groceries", tx.Description);
        }

        [Fact]
        public async Task RecurringTransactionToPlannedTransaction()
        {
            var db = GetInMemoryDb();
            var scheduler = GetScheduler(db);

            var recurring = new RecurringTransaction
            {
                Description = "Monthly Subscription",
                Amount = -10,
                Recurrence = RecurrenceType.Monthly,
                StartDate = DateTime.UtcNow.Date.AddDays(-1),
                AccountId = 1
            };

            db.RecurringTransactions.Add(recurring);
            await db.SaveChangesAsync();

            await scheduler.PrepopulatePlannedTransactionsAsync(CancellationToken.None);

            var planned = db.PlannedTransactions.First();
            Assert.Equal("Monthly Subscription", planned.Description);
            Assert.Equal(planned.PlannedDate, recurring.NextPlannedDate);
        }

        [Fact]
        public async Task RecurringTransactionToTransaction()
        {
            var db = GetInMemoryDb();
            var scheduler = GetScheduler(db);

            var recurring = new RecurringTransaction
            {
                Description = "Salary",
                Amount = 2000,
                Recurrence = RecurrenceType.Daily,
                StartDate = DateTime.UtcNow.Date.AddDays(-1),
                AccountId = 1,
                LastExecuted = DateTime.UtcNow.Date.AddDays(-1)
            };

            db.RecurringTransactions.Add(recurring);
            await db.SaveChangesAsync();

            await scheduler.ExecuteRecurringTransactionsAsync(CancellationToken.None);

            var tx = db.Transactions.First();
            Assert.IsType<Income>(tx);
            Assert.Equal("Salary", tx.Description);
            Assert.Equal(DateTime.UtcNow.Date, recurring.LastExecuted?.Date);
        }
    }

    // ------------------------------------------------
    // Test wrapper exposing scheduler methods
    // ------------------------------------------------
    internal class TransactionSchedulerServiceTestWrapper : TransactionSchedulerService
    {
        private readonly AppDbContext _db;

        public TransactionSchedulerServiceTestWrapper(AppDbContext db)
            : base(null!)
        {
            _db = db;
        }

        public Task ExecutePlannedTransactionsAsync(CancellationToken token)
            => base.ExecutePlannedTransactionsAsync(_db, token);

        public Task ExecuteRecurringTransactionsAsync(CancellationToken token)
            => base.ExecuteRecurringTransactionsAsync(_db, token);

        public Task PrepopulatePlannedTransactionsAsync(CancellationToken token)
            => base.PrepopulatePlannedTransactionsAsync(_db, token);
    }
}
