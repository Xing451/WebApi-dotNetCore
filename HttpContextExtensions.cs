// 在 Program.cs 中添加
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

public static class HttpContextExtensions
{
    public static int GetUserId(this HttpContext context)
    {
        var userIdClaim = context.User.FindFirst(JwtRegisteredClaimNames.Sub);
        return userIdClaim != null ? int.Parse(userIdClaim.Value) : 0;
    }

    public static Guid GetUserGuid(this HttpContext context)
    {
        var guidClaim = context.User.FindFirst(JwtRegisteredClaimNames.UniqueName);
        return guidClaim != null ? Guid.Parse(guidClaim.Value) : Guid.Empty;
    }

    public static string GetUserName(this HttpContext context)
    {
        return context.User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;
    }
}