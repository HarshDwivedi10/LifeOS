using Microsoft.AspNetCore.Mvc;
using LifeOS.API.Models;
using LifeOS.API.Services;
using LifeOS.API.Data;
using LifeOS.API.Extensions;
using System.Threading.Tasks;

namespace LifeOS.API.Controllers
{
    public class TaskController : BaseApiController
    {
        private readonly TaskService _taskService;

        public TaskController(TaskService taskService, ApplicationDbContext context) : base(context)
        {
            _taskService = taskService;
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserTasks(int userId)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var tasks = await _taskService.GetUserTasksAsync(userId);
            return Ok(tasks);
        }

        [HttpPost]
        public async Task<IActionResult> CreateTask([FromBody] TaskItem task)
        {
            // Override userId to ensure it's created for the authenticated user, 
            // unless they are a Coach creating for a client
            if (User.IsInRole("Coach") && task.UserId != User.GetUserId())
            {
                if (!await HasAccessToUserAsync(task.UserId)) return Forbid();
            }
            else
            {
                task.UserId = User.GetUserId();
            }

            var created = await _taskService.CreateTaskAsync(task);
            return Ok(created);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTask(int id, [FromBody] TaskItem updatedTask)
        {
            var existingTask = await _context.Tasks.FindAsync(id);
            if (existingTask == null) return NotFound();
            if (!await HasAccessToUserAsync(existingTask.UserId)) return Forbid();

            var task = await _taskService.UpdateTaskAsync(id, updatedTask);
            if (task == null) return NotFound();
            return Ok(task);
        }

        [HttpPatch("{id}/toggle-complete")]
        public async Task<IActionResult> ToggleComplete(int id)
        {
            var existingTask = await _context.Tasks.FindAsync(id);
            if (existingTask == null) return NotFound();
            if (!await HasAccessToUserAsync(existingTask.UserId)) return Forbid();

            var task = await _taskService.ToggleCompleteAsync(id);
            if (task == null) return NotFound();
            return Ok(task);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            var existingTask = await _context.Tasks.FindAsync(id);
            if (existingTask == null) return NotFound();
            if (!await HasAccessToUserAsync(existingTask.UserId)) return Forbid();

            var success = await _taskService.DeleteTaskAsync(id);
            if (!success) return NotFound();
            return Ok(new { message = "Task deleted successfully" });
        }
    }
}
