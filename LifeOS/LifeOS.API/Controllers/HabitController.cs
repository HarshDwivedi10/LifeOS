using Microsoft.AspNetCore.Mvc;
using LifeOS.API.Models;
using LifeOS.API.Services;
using LifeOS.API.Data;
using LifeOS.API.Extensions;
using System.Threading.Tasks;

namespace LifeOS.API.Controllers
{
    public class HabitController : BaseApiController
    {
        private readonly HabitService _habitService;

        public HabitController(HabitService habitService, ApplicationDbContext context) : base(context)
        {
            _habitService = habitService;
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserHabits(int userId)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var result = await _habitService.GetUserHabitsAsync(userId);
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreateHabit([FromBody] Habit habit)
        {
            if (User.IsInRole("Coach") && habit.UserId != User.GetUserId())
            {
                if (!await HasAccessToUserAsync(habit.UserId)) return Forbid();
            }
            else
            {
                habit.UserId = User.GetUserId();
            }
            var created = await _habitService.CreateHabitAsync(habit);
            return Ok(created);
        }

        [HttpPost("{id}/toggle-log")]
        public async Task<IActionResult> ToggleLog(int id)
        {
            var existingHabit = await _context.Habits.FindAsync(id);
            if (existingHabit == null) return NotFound();
            if (!await HasAccessToUserAsync(existingHabit.UserId)) return Forbid();

            var result = await _habitService.ToggleLogAsync(id);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpGet("leaderboard")]
        public async Task<IActionResult> GetLeaderboard()
        {
            var leaderboard = await _habitService.GetLeaderboardAsync();
            return Ok(leaderboard);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteHabit(int id)
        {
            var existingHabit = await _context.Habits.FindAsync(id);
            if (existingHabit == null) return NotFound();
            if (!await HasAccessToUserAsync(existingHabit.UserId)) return Forbid();

            var success = await _habitService.DeleteHabitAsync(id);
            if (!success) return NotFound();
            return Ok(new { message = "Habit deleted" });
        }
    }
}
