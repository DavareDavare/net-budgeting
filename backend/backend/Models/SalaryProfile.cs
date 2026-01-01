using System.Collections.Generic;

namespace backend.Models
{
    public class SalaryProfile
    {
        public int Id { get; set; }

        public string Name { get; set; } = "Salary";

        public int AccountId { get; set; }
        public Account? Account { get; set; }

        // Used when no history exists
        public double DefaultAmount { get; set; }

        public int PayDay { get; set; } = 25;

        public SalaryCalculationMethod CalculationMethod { get; set; }
            = SalaryCalculationMethod.LastMonth;

        public List<SalaryMonth> SalaryMonths { get; set; } = new();
    }
}
