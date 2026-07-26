using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LifeOS.API.Data;
using LifeOS.API.Extensions;
using System.Threading.Tasks;

namespace LifeOS.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public abstract class BaseApiController : ControllerBase
    {
        protected readonly ApplicationDbContext _context;

        protected BaseApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        protected async Task<bool> HasAccessToUserAsync(int targetUserId)
        {
            int currentUserId = User.GetUserId();
            
            // Allow if user is accessing their own data
            if (currentUserId == targetUserId) return true;

            // Allow if user is an Admin
            if (User.IsInRole("Admin")) return true;

            // If coach, verify they are assigned to this user
            if (User.IsInRole("Coach"))
            {
                var targetUser = await _context.Users.FindAsync(targetUserId);
                if (targetUser != null && targetUser.AssignedCoachId == currentUserId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
