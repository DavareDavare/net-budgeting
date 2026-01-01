using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace backend.Models
{
    public abstract class Transaction
    {
        public int Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public double Amount { get; set; }

        public int AccountId { get; set; }
        public Account? Account { get; set; }

        public bool Monthly { get; set; }
        public List<string> Tags { get; set; } = new();
    }

    public class PlannedTransaction
    {
        public int Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public double Amount { get; set; }
        public bool IsIncome { get; set; }   // true = income, false = spending
        public DateTime PlannedDate { get; set; }

        // Link to Account
        public int AccountId { get; set; }
        public Account Account { get; set; } = null!;
    }

    public class RecurringTransaction
    {
        public int Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public double Amount { get; set; }
        public int AccountId { get; set; }
        public Account Account { get; set; } = null!;

        public RecurrenceType Recurrence { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public DateTime? LastExecuted { get; set; }
        public DateTime? NextPlannedDate { get; set; }
    }

    public enum RecurrenceType
    {
        Daily,
        Weekly,
        Monthly,
        Yearly
    }


    public class Income : Transaction
    {
        public Income()
        {
            Tags.Add("Income");
        }
    }

    public class Spending : Transaction
    {
        public Spending()
        {
            Tags.Add("Spending");
        }
    }
}
