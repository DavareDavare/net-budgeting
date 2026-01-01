using backend.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace backend.Services
{
    public class SalaryCalculationService
    {
        private readonly AppDbContext _db;

        public SalaryCalculationService(AppDbContext db)
        {
            _db = db;
        }

        public double CalculateEstimate(int profileId)
        {
            var profile = _db.SalaryProfiles
                .Include(p => p.SalaryMonths)
                .First(p => p.Id == profileId);

            var months = profile.SalaryMonths
                .OrderByDescending(m => m.Year)
                .ThenByDescending(m => m.Month)
                .ToList();

            if (!months.Any())
                return profile.DefaultAmount;

            var effectiveAmounts = months
                .Select(m => m.EffectiveAmount ?? profile.DefaultAmount)
                .ToList();

            return profile.CalculationMethod switch
            {
                SalaryCalculationMethod.LastMonth => effectiveAmounts.First(),
                SalaryCalculationMethod.Average => effectiveAmounts.Average(),
                SalaryCalculationMethod.AverageLast3 => effectiveAmounts.Take(3).Average(),
                SalaryCalculationMethod.AverageLast6 => effectiveAmounts.Take(6).Average(),
                _ => effectiveAmounts.First()
            };
        }
    }
}
