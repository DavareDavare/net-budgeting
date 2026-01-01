using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/salary")]
    public class SalaryController : ControllerBase
    {
        private readonly AppDbContext _db;

        public SalaryController(AppDbContext db)
        {
            _db = db;
        }

        // GET: api/salary/5/year/2025
        [HttpGet("{profileId}/year/{year}")]
        public async Task<IActionResult> GetYear(int profileId, int year)
        {
            var months = await _db.SalaryMonths
                .Where(m => m.SalaryProfileId == profileId && m.Year == year)
                .OrderBy(m => m.Month)
                .Select(m => new
                {
                    m.Id,
                    m.Month,
                    m.EstimatedAmount,
                    m.ActualAmount
                })
                .ToListAsync();

            return Ok(months);
        }

        // GET: api/salary/month/ID
        [HttpPut("month/{id}")]
        public async Task<IActionResult> UpdateActual(int id, [FromBody] double actualAmount)
        {
            var month = await _db.SalaryMonths.FindAsync(id);
            if (month == null)
            {
                return NotFound();
            }

            month.ActualAmount = actualAmount;
            await _db.SaveChangesAsync();

            return NoContent();
        }
    }
}
