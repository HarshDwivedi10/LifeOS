using Microsoft.AspNetCore.Mvc;
using LifeOS.API.Models;
using LifeOS.API.Services;
using LifeOS.API.Data;
using LifeOS.API.Extensions;
using System;
using System.Threading.Tasks;

namespace LifeOS.API.Controllers
{
    public class ExpenseController : BaseApiController
    {
        private readonly ExpenseService _expenseService;

        public ExpenseController(ExpenseService expenseService, ApplicationDbContext context) : base(context)
        {
            _expenseService = expenseService;
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserExpenses(int userId)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var expenses = await _expenseService.GetUserExpensesAsync(userId);
            return Ok(expenses);
        }

        [HttpGet("user/{userId}/{year}/{month}")]
        public async Task<IActionResult> GetUserExpensesByMonth(int userId, int year, int month)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var expenses = await _expenseService.GetUserExpensesByMonthAsync(userId, year, month);
            return Ok(expenses);
        }

        [HttpGet("user/{userId}/range")]
        public async Task<IActionResult> GetUserExpensesByRange(int userId, [FromQuery] DateTime from, [FromQuery] DateTime to)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var expenses = await _expenseService.GetUserExpensesByRangeAsync(userId, from, to);
            return Ok(expenses);
        }

        [HttpPost]
        public async Task<IActionResult> CreateExpense([FromBody] Expense expense)
        {
            if (User.IsInRole("Coach") && expense.UserId != User.GetUserId())
            {
                if (!await HasAccessToUserAsync(expense.UserId)) return Forbid();
            }
            else
            {
                expense.UserId = User.GetUserId();
            }
            var created = await _expenseService.CreateExpenseAsync(expense);
            return Ok(created);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateExpense(int id, [FromBody] Expense updates)
        {
            var existingExpense = await _context.Expenses.FindAsync(id);
            if (existingExpense == null) return NotFound();
            if (!await HasAccessToUserAsync(existingExpense.UserId)) return Forbid();

            var updated = await _expenseService.UpdateExpenseAsync(id, updates);
            if (updated == null) return NotFound();
            return Ok(updated);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteExpense(int id)
        {
            var existingExpense = await _context.Expenses.FindAsync(id);
            if (existingExpense == null) return NotFound();
            if (!await HasAccessToUserAsync(existingExpense.UserId)) return Forbid();

            var success = await _expenseService.DeleteExpenseAsync(id);
            if (!success) return NotFound();
            return Ok(new { message = "Transaction deleted successfully" });
        }

        [HttpGet("budget/{userId}/{year}/{month}")]
        public async Task<IActionResult> GetBudget(int userId, int year, int month)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var budget = await _expenseService.GetBudgetAsync(userId, year, month);
            return Ok(budget);
        }

        [HttpPost("budget")]
        public async Task<IActionResult> SetBudget([FromBody] Budget budget)
        {
            if (User.IsInRole("Coach") && budget.UserId != User.GetUserId())
            {
                if (!await HasAccessToUserAsync(budget.UserId)) return Forbid();
            }
            else
            {
                budget.UserId = User.GetUserId();
            }
            var saved = await _expenseService.SetBudgetAsync(budget);
            return Ok(saved);
        }

        [HttpGet("summary/{userId}")]
        public async Task<IActionResult> GetSummary(int userId)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var summary = await _expenseService.GetSummaryAsync(userId);
            return Ok(summary);
        }

        [HttpGet("summary/{userId}/{year}/{month}")]
        public async Task<IActionResult> GetMonthlySummary(int userId, int year, int month)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var summary = await _expenseService.GetMonthlySummaryAsync(userId, year, month);
            return Ok(summary);
        }
    }
}
