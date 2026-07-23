using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using WebApplication1.Models;

namespace WebApplication1.Services
{
    public class JwtService : IJwtService
    {
        private readonly JwtOptions _options;
        public JwtService(IOptions<JwtOptions> options)
        {
            _options = options.Value;
        }
        public JwtSecurityToken GenerateToken(User user)
        {
            var key = new SymmetricSecurityKey(
                Convert.FromBase64String(_options.SecretKey!));
            var claims = new List<Claim>
            {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Guid.ToString()),
            new Claim(ClaimTypes.Name, user.UserName!)
        };
            return new JwtSecurityToken(
                issuer: _options.Issuer,
                audience: _options.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_options.ExpireMinutes),
                signingCredentials: new SigningCredentials(
                    key,
                    SecurityAlgorithms.HmacSha256)
            );
        }
    }
    public class JwtOptions
    {
        [Required(AllowEmptyStrings = false, ErrorMessage = "JWT SecretKey 不能为空")]
        public string SecretKey { get; set; } = "";

        [Required(AllowEmptyStrings = false, ErrorMessage = "JWT Issuer 不能为空")]
        public string Issuer { get; set; } = "";

        [Required(AllowEmptyStrings = false, ErrorMessage = "JWT Audience 不能为空")]
        public string Audience { get; set; } = "";

        [Range(1, 525600, ErrorMessage = "JWT ExpireMinutes 必须在 1-525600 之间")]
        public int ExpireMinutes { get; set; } = 60;
    }
}
