using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace WebApplication1.Services
{
    public class JwtService : IJwtService
    {
        public JwtSecurityToken CreatJwt(IConfigurationSection jwtSettings, List<Claim> claims)
        {
            var key = new SymmetricSecurityKey(
                Convert.FromBase64String(jwtSettings["SecretKey"]!));
            return new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["ExpireMinutes"]!)),
                signingCredentials: new SigningCredentials(
                    key,
                    SecurityAlgorithms.HmacSha256)
            );
        }
    }
}
