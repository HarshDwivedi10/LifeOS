using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using LifeOS.API.Data;
using LifeOS.API.Extensions;
using LifeOS.API.Models;
using LifeOS.API.Hubs;
using System;
using System.Threading.Tasks;
using System.Linq;

namespace LifeOS.API.Controllers
{
    public class NotificationController : BaseApiController
    {
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationController(ApplicationDbContext context, IHubContext<NotificationHub> hubContext) : base(context)
        {
            _hubContext = hubContext;
        }

        /// <summary>
        /// Get all notifications for a user (most recent first)
        /// </summary>
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserNotifications(int userId)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var notifications = await _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(50)
                .ToListAsync();
            return Ok(notifications);
        }

        /// <summary>
        /// Get unread count for a user
        /// </summary>
        [HttpGet("unread-count/{userId}")]
        public async Task<IActionResult> GetUnreadCount(int userId)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var count = await _context.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);
            return Ok(new { count });
        }

        /// <summary>
        /// Mark a single notification as read
        /// </summary>
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var notification = await _context.Notifications.FindAsync(id);
            if (notification == null) return NotFound();
            if (!await HasAccessToUserAsync(notification.UserId)) return Forbid();

            notification.IsRead = true;
            await _context.SaveChangesAsync();
            return Ok(notification);
        }

        /// <summary>
        /// Mark all notifications for a user as read
        /// </summary>
        [HttpPut("read-all/{userId}")]
        public async Task<IActionResult> MarkAllAsRead(int userId)
        {
            if (!await HasAccessToUserAsync(userId)) return Forbid();
            var unread = await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            foreach (var n in unread)
            {
                n.IsRead = true;
            }
            await _context.SaveChangesAsync();
            return Ok(new { marked = unread.Count });
        }

        /// <summary>
        /// Create a notification and push it in real-time via SignalR
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateNotification([FromBody] Notification notification)
        {
            if (User.IsInRole("Coach") && notification.UserId != User.GetUserId())
            {
                if (!await HasAccessToUserAsync(notification.UserId)) return Forbid();
            }
            else if (!User.IsInRole("Admin") && !User.IsInRole("Coach"))
            {
                // System creates these normally, but if an API call does, secure it
                // A User can send notifications to themselves OR to their assigned coach
                var currentUserId = User.GetUserId();
                if (notification.UserId != currentUserId)
                {
                    var currentUser = await _context.Users.FindAsync(currentUserId);
                    if (currentUser == null || currentUser.AssignedCoachId != notification.UserId)
                    {
                        return Forbid();
                    }
                }
            }

            notification.CreatedAt = DateTime.UtcNow;
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            // Push real-time via SignalR to the target user's group
            await _hubContext.Clients.Group($"user_{notification.UserId}").SendAsync("ReceiveNotification", new
            {
                notification.Id,
                notification.Title,
                notification.Message,
                notification.Type,
                notification.Category,
                notification.IsRead,
                notification.CreatedAt
            });

            return Ok(notification);
        }
    }
}
