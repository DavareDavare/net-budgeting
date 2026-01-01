using System;

namespace backend.Models
{
    public class SalaryMonth
    {
        public int Id { get; set; }

        public int SalaryProfileId { get; set; }
        public SalaryProfile? SalaryProfile { get; set; }

        public int Year { get; set; }
        public int Month { get; set; }

        // System-calculated prediction
        public double? EstimatedAmount { get; set; }

        // User-confirmed salary
        public double? ActualAmount { get; set; }

        // Effective value (used everywhere)
        public double? EffectiveAmount =>
            ActualAmount ?? EstimatedAmount;

        public DateTime PlannedDate { get; set; }
    }
}
