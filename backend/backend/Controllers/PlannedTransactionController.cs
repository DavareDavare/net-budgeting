using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PlannedTransactionController : ControllerBase
    {
        private readonly AppDbContext _db;

        public PlannedTransactionController(AppDbContext db)
        {
            _db = db;
        }

        // GET: api/plannedtransaction
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PlannedTransaction>>> GetPlannedTransactions()
        {
            return await _db.PlannedTransactions
                .Include(p => p.Account)
                .ToListAsync();
        }

        // POST: api/plannedtransaction
        [HttpPost]
        public async Task<ActionResult<PlannedTransaction>> CreatePlannedTransaction([FromBody] PlannedTransaction planned)
        {
            _db.PlannedTransactions.Add(planned);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetPlannedTransactions), new { id = planned.Id }, planned);
        }
    }
}
