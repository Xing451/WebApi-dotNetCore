using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace WebApplication1.Services
{
    public static class JwtServiceExtensions
    {
        public static void AddJwtService(this WebApplicationBuilder builder, IConfigurationSection jwtSettings)
        {
            builder.Services.AddTransient<IJwtService, JwtService>();

            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.RequireHttpsMetadata = false;
                    options.SaveToken = true;

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        // 是否验证签名
                        ValidateIssuerSigningKey = true,

                        // 签名密钥
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Convert.FromBase64String(jwtSettings["SecretKey"]!)
                        ),

                        // 是否验证 Issuer
                        ValidateIssuer = true,
                        ValidIssuer = jwtSettings["Issuer"],

                        // 是否验证 Audience
                        ValidateAudience = true,
                        ValidAudience = jwtSettings["Audience"],
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero
                    };

                });
            builder.Services.AddAuthorization();
        }
    }
}
