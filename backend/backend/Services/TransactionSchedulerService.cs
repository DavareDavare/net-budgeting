using backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace backend.Services
{
    public class TransactionSchedulerService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public TransactionSchedulerService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        // --------------------------------------------------
        // Scheduler loop (runs daily at 00:00 UTC)
        // --------------------------------------------------
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.UtcNow;
                var nextMidnight = now.Date.AddDays(1);
                var delay = nextMidnight - now;

                await Task.Delay(delay, stoppingToken);

                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    await ExecutePlannedTransactionsAsync(db, stoppingToken);
                    await ExecuteRecurringTransactionsAsync(db, stoppingToken);
                    await PrepopulatePlannedTransactionsAsync(db, stoppingToken);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"TransactionSchedulerService error: {ex.Message}");
                }
            }
        }

        // --------------------------------------------------
        // 1️⃣ Execute planned transactions (today or earlier)
        // --------------------------------------------------
        internal async Task ExecutePlannedTransactionsAsync(
            AppDbContext db,
            CancellationToken cancellationToken)
        {
            var today = DateTime.UtcNow.Date;

            var duePlanned = await db.PlannedTransactions
                .Where(p => p.PlannedDate.Date <= today)
                .ToListAsync(cancellationToken);

            foreach (var planned in duePlanned)
            {
                Transaction transaction = planned.IsIncome
                    ? new Income
                    {
                        Description = planned.Description,
                        Amount = planned.Amount,
                        AccountId = planned.AccountId
                    }
                    : new Spending
                    {
                        Description = planned.Description,
                        Amount = planned.Amount,
                        AccountId = planned.AccountId
                    };

                db.Transactions.Add(transaction);
                db.PlannedTransactions.Remove(planned);
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        // --------------------------------------------------
        // 2️⃣ Execute recurring transactions (if due today or overdue)
        // --------------------------------------------------
        internal async Task ExecuteRecurringTransactionsAsync(
            AppDbContext db,
            CancellationToken cancellationToken)
        {
            var today = DateTime.UtcNow.Date;
            var recurrings = await db.RecurringTransactions.ToListAsync(cancellationToken);

            foreach (var recurring in recurrings)
            {
                var last = recurring.LastExecuted ?? recurring.StartDate.AddDays(-1);

                // Execute if LastExecuted < today and StartDate <= today <= EndDate
                if (last.Date >= today)
                    continue;

                if (recurring.StartDate.Date > today)
                    continue;

                if (recurring.EndDate != null && recurring.EndDate.Value.Date < today)
                    continue;

                Transaction transaction = recurring.Amount >= 0
                    ? new Income
                    {
                        Description = recurring.Description,
                        Amount = recurring.Amount,
                        AccountId = recurring.AccountId
                    }
                    : new Spending
                    {
                        Description = recurring.Description,
                        Amount = recurring.Amount,
                        AccountId = recurring.AccountId
                    };

                db.Transactions.Add(transaction);

                // Update LastExecuted
                recurring.LastExecuted = today;
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        // --------------------------------------------------
        // 3️⃣ Prepopulate future planned transactions
        // --------------------------------------------------
        internal async Task PrepopulatePlannedTransactionsAsync(
            AppDbContext db,
            CancellationToken cancellationToken)
        {
            var today = DateTime.UtcNow.Date;
            var recurrings = await db.RecurringTransactions.ToListAsync(cancellationToken);

            foreach (var recurring in recurrings)
            {
                if (recurring.EndDate != null && recurring.EndDate.Value.Date < today)
                    continue;

                DateTime nextDate = recurring.NextPlannedDate ?? recurring.StartDate.Date;

                while (nextDate <= today)
                {
                    nextDate = recurring.Recurrence switch
                    {
                        RecurrenceType.Daily => nextDate.AddDays(1),
                        RecurrenceType.Weekly => nextDate.AddDays(7),
                        RecurrenceType.Monthly => nextDate.AddMonths(1),
                        RecurrenceType.Yearly => nextDate.AddYears(1),
                        _ => nextDate
                    };
                }

                bool exists = await db.PlannedTransactions.AnyAsync(p =>
                    p.AccountId == recurring.AccountId &&
                    p.Description == recurring.Description &&
                    p.PlannedDate.Date == nextDate,
                    cancellationToken);

                if (!exists)
                {
                    db.PlannedTransactions.Add(new PlannedTransaction
                    {
                        AccountId = recurring.AccountId,
                        Description = recurring.Description,
                        Amount = recurring.Amount,
                        IsIncome = recurring.Amount >= 0,
                        PlannedDate = nextDate
                    });
                }

                recurring.NextPlannedDate = nextDate;
            }

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
