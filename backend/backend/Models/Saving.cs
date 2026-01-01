using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
    public enum SavingType
    {
        Liquid,
        Illiquid
    }

    public class Saving
    {
        [Key] // Primary key
        public string ID { get; set; } = Guid.NewGuid().ToString();

        public string Description { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty; // Website, Bank, etc.
        public SavingType Type { get; set; }
        public double Amount { get; set; }

        public Saving() { }

        public Saving(string desc, 
            string location, 
            SavingType type, 
            double amount)
        {
            Description = desc;
            Location = location;
            Type = type;
            Amount = amount;
        }
    }
}
