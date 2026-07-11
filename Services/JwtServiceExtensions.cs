using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace WebApplication1.Services
{
    public static class JwtServiceExtensions
    {
        public static void AddJwtService(this WebApplicationBuilder builder)
        {
            var jwtSection = builder.Configuration.GetSection("JwtSettings");
            var jwtOptions = jwtSection.Get<JwtOptions>()
                ?? throw new InvalidOperationException("JwtSettings configuration section is missing or invalid.");

            builder.Services.Configure<JwtOptions>(jwtSection);
            builder.Services.AddTransient<IJwtService, JwtService>();

           builder.Services
               .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
               .AddJwtBearer(options =>
               {
                    options.MapInboundClaims = false;
                    options.RequireHttpsMetadata = false;
                    options.SaveToken = true;

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Convert.FromBase64String(jwtOptions.SecretKey)
                        ),
                        ValidateIssuer = true,
                        ValidIssuer = jwtOptions.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwtOptions.Audience,
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero
                    };
                });

            builder.Services.AddAuthorization();
        }
    }
}
