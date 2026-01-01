using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
    public class Account
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public double StartingBalance { get; set; }

        // Navigation
        public List<Transaction> Transactions { get; set; } = new();

        // Computed property for current balance
        public double CurrentBalance => StartingBalance + Transactions.Sum(t => t.Amount);
    }


}
