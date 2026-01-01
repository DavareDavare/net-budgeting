using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TransactionController : ControllerBase
    {
        private readonly AppDbContext _db;

        public TransactionController(AppDbContext db)
        {
            _db = db;
        }

        public static Transaction CommonChecks(Transaction transaction)
        {
            if (transaction is Income && transaction.Tags.Contains("Spending"))
            {
                transaction.Tags.Remove("Spending");
            }
            else if (transaction is Spending && transaction.Tags.Contains("Income"))
            {
                transaction.Tags.Remove("Income");
            }

            transaction.Tags = transaction.Tags.Distinct().ToList();

            return transaction;
        }

        [HttpGet(Name = "GetAllTransactions")]
        public async Task<IEnumerable<Transaction>> GetAllTransactions()
        {
            return await _db.Transactions.ToListAsync();
        }

        [HttpPost("income")]
        public async Task<ActionResult<Income>> CreateIncome([FromBody] Income income)
        {
            CommonChecks(income);

            _db.Transactions.Add(income);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetAllTransactions), new { id = income.Id }, income);
        }

        [HttpPost("spending")]
        public async Task<ActionResult<Spending>> CreateSpending([FromBody] Spending spending)
        {
            CommonChecks(spending);

            _db.Transactions.Add(spending);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetAllTransactions), new { id = spending.Id }, spending);
        }


        [HttpGet("bytags", Name = "GetTransactionsByTags")]
        public ActionResult<IEnumerable<Transaction>> GetTransactionsByTags([FromQuery] string[] tags)
        {
            if (tags == null || tags.Length == 0)
            {
                return BadRequest("At least one tag must be provided.");
            }

            // Client-side filtering
            var transactions = _db.Transactions
                .AsEnumerable()
                .Where(t => tags.All(tag => t.Tags.Contains(tag)))
                .ToList();

            return Ok(transactions);
        }



        [HttpGet("byid", Name = "GetTransactionsByID")]
        public async Task<ActionResult<IEnumerable<Transaction>>> GetTransactionsByID([FromQuery] int id)
        {
            var transaction = await _db.Transactions
                .Where(t => t.Id == id)
                .FirstOrDefaultAsync();

            if (transaction == null)
            {
                return NotFound();
            }

            return Ok(transaction);
        }

    }
}
