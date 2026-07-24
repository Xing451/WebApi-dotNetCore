using System.IdentityModel.Tokens.Jwt;
using WebApplication1.Models;

namespace WebApplication1.Services
{
    public interface IJwtService
    {
        JwtSecurityToken GenerateToken(User user);

        string GenerateRefreshToken();
    }
}
