using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.SignalR;
using LifeOS.API.Data;
using LifeOS.API.Hubs;
using LifeOS.API.Models;

namespace LifeOS.API.Services
{
    public class DeadlineReminderService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<DeadlineReminderService> _logger;

        public DeadlineReminderService(IServiceProvider serviceProvider, ILogger<DeadlineReminderService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Deadline Reminder Background Service is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAndSendRemindersAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred executing reminder checks.");
                }

                // Check every 30 seconds
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }

            _logger.LogInformation("Deadline Reminder Background Service is stopping.");
        }

        private async Task CheckAndSendRemindersAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<NotificationHub>>();

            // Find incomplete tasks that are due within the next 30 minutes and haven't had a reminder sent yet
            var now = DateTime.Now;
            var thirtyMinsFromNow = now.AddMinutes(30);

            var pendingTasks = dbContext.Tasks
                .Where(t => !t.IsCompleted && !t.ReminderSent && t.Deadline > now && t.Deadline <= thirtyMinsFromNow)
                .ToList();

            if (pendingTasks.Any())
            {
                foreach (var task in pendingTasks)
                {
                    // Fetch user details for the email/SMS target
                    var user = dbContext.Users.Find(task.UserId);
                    var userEmail = user?.Email ?? "user@lifeos.com";
                    var username = user?.Username ?? "User";

                    var timeRemaining = task.Deadline - now;

                    _logger.LogInformation("=========================================");
                    _logger.LogInformation($"[REMINDER DISPATCH] Sending Email & SMS to {username} ({userEmail})");
                    _logger.LogInformation($"Task: \"{task.Title}\" is due in {timeRemaining.Hours}h {timeRemaining.Minutes}m (Deadline: {task.Deadline})");
                    _logger.LogInformation("SMS: 'LifeOS: Alert! Your task is due in less than 30 minutes. Get started!'");
                    _logger.LogInformation("=========================================");

                    // Mark as sent
                    task.ReminderSent = true;

                    // Create in-app notification
                    var notification = new Notification
                    {
                        UserId = task.UserId,
                        Title = "Task Deadline Approaching!",
                        Message = $"Your task \"{task.Title}\" is due in less than 30 minutes. Get started!",
                        Type = "DeadlineReminder",
                        Category = "Tasks",
                        CreatedAt = DateTime.UtcNow
                    };
                    dbContext.Notifications.Add(notification);

                    // We save immediately so we get the notification.Id
                    await dbContext.SaveChangesAsync();

                    // Push real-time via SignalR
                    await hubContext.Clients.Group($"user_{task.UserId}").SendAsync("ReceiveNotification", new
                    {
                        notification.Id,
                        notification.Title,
                        notification.Message,
                        notification.Type,
                        notification.Category,
                        notification.IsRead,
                        notification.CreatedAt
                    });
                }
            }
        }
    }
}
