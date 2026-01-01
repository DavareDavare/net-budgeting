using backend.Models;
using backend.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using Xunit;

namespace backend.Tests
{
    public class SalaryTests
    {
        private AppDbContext GetInMemoryDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        [Fact]
        public void SalaryEstimate_NoMonths_ReturnsDefault()
        {
            var db = GetInMemoryDb();

            var profile = new SalaryProfile
            {
                Id = 1,
                Name = "Test Profile",
                DefaultAmount = 2000,
                CalculationMethod = SalaryCalculationMethod.Average
            };

            db.SalaryProfiles.Add(profile);
            db.SaveChanges();

            var service = new SalaryCalculationService(db);
            var estimate = service.CalculateEstimate(profile.Id);

            Assert.Equal(2000, estimate);
        }

        [Fact]
        public void SalaryEstimate_UsesActualAmounts()
        {
            var db = GetInMemoryDb();

            var profile = new SalaryProfile
            {
                Id = 1,
                Name = "Test Profile",
                DefaultAmount = 2000,
                CalculationMethod = SalaryCalculationMethod.Average
            };

            profile.SalaryMonths.Add(new SalaryMonth
            {
                Year = 2025,
                Month = 1,
                ActualAmount = 2100,
                EstimatedAmount = 2000
            });
            profile.SalaryMonths.Add(new SalaryMonth
            {
                Year = 2025,
                Month = 2,
                ActualAmount = 2200,
                EstimatedAmount = 2100
            });

            db.SalaryProfiles.Add(profile);
            db.SaveChanges();

            var service = new SalaryCalculationService(db);
            var estimate = service.CalculateEstimate(profile.Id);

            // Average of 2100 and 2200
            Assert.Equal(2150, estimate);
        }

        [Fact]
        public void SalaryEstimate_FallbackToEstimatedIfActualNull()
        {
            var db = GetInMemoryDb();

            var profile = new SalaryProfile
            {
                Id = 1,
                Name = "Test Profile",
                DefaultAmount = 2000,
                CalculationMethod = SalaryCalculationMethod.Average
            };

            profile.SalaryMonths.Add(new SalaryMonth
            {
                Year = 2025,
                Month = 1,
                ActualAmount = null,
                EstimatedAmount = 2100
            });
            profile.SalaryMonths.Add(new SalaryMonth
            {
                Year = 2025,
                Month = 2,
                ActualAmount = null,
                EstimatedAmount = 2200
            });

            db.SalaryProfiles.Add(profile);
            db.SaveChanges();

            var service = new SalaryCalculationService(db);
            var estimate = service.CalculateEstimate(profile.Id);

            // Average of 2100 and 2200
            Assert.Equal(2150, estimate);
        }

        [Fact]
        public void SalaryEstimate_AverageLast3_TakesLast3Months()
        {
            var db = GetInMemoryDb();

            var profile = new SalaryProfile
            {
                Id = 1,
                Name = "Test Profile",
                DefaultAmount = 2000,
                CalculationMethod = SalaryCalculationMethod.AverageLast3
            };

            for (int i = 1; i <= 5; i++)
            {
                profile.SalaryMonths.Add(new SalaryMonth
                {
                    Year = 2025,
                    Month = i,
                    ActualAmount = 1000 + i * 100,
                    EstimatedAmount = 1000 + i * 100
                });
            }

            db.SalaryProfiles.Add(profile);
            db.SaveChanges();

            var service = new SalaryCalculationService(db);
            var estimate = service.CalculateEstimate(profile.Id);

            // Last 3 months: months 5,4,3 => 1500,1400,1300 => avg = 1400
            Assert.Equal(1400, estimate);
        }

        [Fact]
        public void SalaryEstimate_AverageLast6_TakesLast6Months()
        {
            var db = GetInMemoryDb();

            var profile = new SalaryProfile
            {
                Id = 1,
                Name = "Test Profile",
                DefaultAmount = 2000,
                CalculationMethod = SalaryCalculationMethod.AverageLast6
            };

            for (int i = 1; i <= 8; i++)
            {
                profile.SalaryMonths.Add(new SalaryMonth
                {
                    Year = 2025,
                    Month = i,
                    ActualAmount = 1000 + i * 100,
                    EstimatedAmount = 1000 + i * 100
                });
            }

            db.SalaryProfiles.Add(profile);
            db.SaveChanges();

            var service = new SalaryCalculationService(db);
            var estimate = service.CalculateEstimate(profile.Id);

            // Last 6 months: months 8-3 => 1800,1700,1600,1500,1400,1300 => avg = 1550
            Assert.Equal(1550, estimate);
        }
    }
}
