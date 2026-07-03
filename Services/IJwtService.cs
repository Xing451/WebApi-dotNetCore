using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace WebApplication1.Services
{
    public interface IJwtService
    {
        JwtSecurityToken CreatJwt(IConfigurationSection jwtSettings, List<Claim> claims);
    }
}
