using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RecurringTransactionController : ControllerBase
    {
        private readonly AppDbContext _db;

        public RecurringTransactionController(AppDbContext db)
        {
            _db = db;
        }

        // GET: api/recurringtransaction
        [HttpGet]
        public async Task<ActionResult<IEnumerable<RecurringTransaction>>> GetRecurringTransactions()
        {
            return await _db.RecurringTransactions.Include(r => r.Account).ToListAsync();
        }

        // POST: api/recurringtransaction
        [HttpPost]
        public async Task<ActionResult<RecurringTransaction>> CreateRecurringTransaction([FromBody] RecurringTransaction recurring)
        {
            _db.RecurringTransactions.Add(recurring);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetRecurringTransactions), new { id = recurring.Id }, recurring);
        }
    }
}
