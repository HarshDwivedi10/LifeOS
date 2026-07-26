using Microsoft.AspNetCore.Mvc;
using LifeOS.API.Models;
using LifeOS.API.Services;
using LifeOS.API.Data;
using LifeOS.API.Extensions;
using System.Threading.Tasks;

namespace LifeOS.API.Controllers
{
    public class DecisionController : BaseApiController
    {
        private readonly DecisionService _decisionService;

        public DecisionController(DecisionService decisionService, ApplicationDbContext context) : base(context)
        {
            _decisionService = decisionService;
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserDecisions(int userId)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var decisions = await _decisionService.GetUserDecisionsAsync(userId);
            return Ok(decisions);
        }

        [HttpPost]
        public async Task<IActionResult> CreateDecision([FromBody] Decision decision)
        {
            if (User.IsInRole("Coach") && decision.UserId != User.GetUserId())
            {
                if (!await HasAccessToUserAsync(decision.UserId)) return Forbid();
            }
            else
            {
                decision.UserId = User.GetUserId();
            }
            var created = await _decisionService.CreateDecisionAsync(decision);
            return Ok(created);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDecision(int id, [FromBody] Decision updated)
        {
            var existingDecision = await _context.Decisions.FindAsync(id);
            if (existingDecision == null) return NotFound();
            if (!await HasAccessToUserAsync(existingDecision.UserId)) return Forbid();

            var decision = await _decisionService.UpdateDecisionAsync(id, updated);
            if (decision == null) return NotFound();
            return Ok(decision);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDecision(int id)
        {
            var existingDecision = await _context.Decisions.FindAsync(id);
            if (existingDecision == null) return NotFound();
            if (!await HasAccessToUserAsync(existingDecision.UserId)) return Forbid();

            var success = await _decisionService.DeleteDecisionAsync(id);
            if (!success) return NotFound();
            return Ok(new { message = "Decision deleted successfully" });
        }
    }
}
