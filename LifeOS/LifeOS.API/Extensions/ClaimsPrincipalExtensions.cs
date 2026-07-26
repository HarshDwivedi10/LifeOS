using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;

namespace LifeOS.API.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public static int GetUserId(this ClaimsPrincipal user)
        {
            var userIdClaim = user.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub) 
                              ?? user.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
                              
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
            {
                return userId;
            }
            
            return 0; // Or throw an exception depending on preference. Returning 0 is safe for failing ID checks.
        }
    }
}
