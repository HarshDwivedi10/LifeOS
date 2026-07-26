using Microsoft.AspNetCore.Mvc;
using LifeOS.API.Services;
using LifeOS.API.Data;
using LifeOS.API.Extensions;
using System.Threading.Tasks;

namespace LifeOS.API.Controllers
{
    public class DashboardController : BaseApiController
    {
        private readonly DashboardService _dashboardService;

        public DashboardController(DashboardService dashboardService, ApplicationDbContext context) : base(context)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetDashboardSummary(int userId)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var summary = await _dashboardService.GetDashboardSummaryAsync(userId);
            if (summary == null)
            {
                return NotFound(new { message = "User not found" });
            }

            return Ok(summary);
        }
    }
}
