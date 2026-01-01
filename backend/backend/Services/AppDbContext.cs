using backend.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Collections.Generic;

namespace backend.Services
{
    public class AppDbContext : DbContext
    {
        public DbSet<Transaction> Transactions { get; set; } = null!;
        public DbSet<Income> Incomes { get; set; } = null!;
        public DbSet<Spending> Spendings { get; set; } = null!;
        public DbSet<Account> Accounts { get; set; } = null!;
        public DbSet<PlannedTransaction> PlannedTransactions { get; set; } = null!;
        public DbSet<RecurringTransaction> RecurringTransactions { get; set; } = null!;
        public DbSet<SalaryProfile> SalaryProfiles { get; set; } = null!;
        public DbSet<SalaryMonth> SalaryMonths { get; set; } = null!;

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Transaction>()
                        .HasDiscriminator<string>("TransactionType")
                        .HasValue<Income>("Income")
                        .HasValue<Spending>("Spending");

            modelBuilder.Entity<Transaction>()
                        .Property(t => t.Tags)
                        .HasConversion(
                            v => JsonSerializer.Serialize(v, new JsonSerializerOptions()),
                            v => JsonSerializer.Deserialize<List<string>>(v, new JsonSerializerOptions())!
                        );

            modelBuilder.Entity<Account>()
                        .HasMany(a => a.Transactions)
                        .WithOne(t => t.Account!)
                        .HasForeignKey(t => t.AccountId)
                        .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Transaction>()
                        .HasOne(t => t.Account)
                        .WithMany(a => a.Transactions)
                        .HasForeignKey(t => t.AccountId);

            modelBuilder.Entity<RecurringTransaction>()
                        .Property(r => r.Recurrence)
                        .HasConversion<string>();

            modelBuilder.Entity<PlannedTransaction>()
                        .HasOne(p => p.Account)
                        .WithMany()
                        .HasForeignKey(p => p.AccountId);

            modelBuilder.Entity<Transaction>()
                        .Property(t => t.Tags)
                        .IsRequired();

            modelBuilder.Entity<Transaction>()
                        .HasIndex(t => t.AccountId);

            modelBuilder.Entity<PlannedTransaction>()
                        .HasIndex(p => p.PlannedDate);

            // ----- Salary models -----
            modelBuilder.Entity<SalaryProfile>()
                        .HasMany(p => p.SalaryMonths)
                        .WithOne(m => m.SalaryProfile!)
                        .HasForeignKey(m => m.SalaryProfileId)
                        .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SalaryMonth>()
                        .Property(m => m.EstimatedAmount)
                        .IsRequired();
        }
    }
}
