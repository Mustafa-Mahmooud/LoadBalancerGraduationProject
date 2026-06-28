using LoadBalancerGraduationProject.Core.Interfaces;
using System.IdentityModel.Tokens.Jwt;

namespace LoadBalancerGraduationProject.Infrastructure.Services;

public class TenantResolver : ITenantResolver
{
    private const string TenantHeader = "X-Tenant-ID";
    private const string AspNetTenantClaim = "TenantId";
    private const string NodeTeacherClaim = "id";

    public string? ResolveTenantId(HttpContext context)
    {
        // 1. Try resolving from JWT claims first (High Priority)
        var jwtTenantId = ResolveFromJwt(context);
        if (!string.IsNullOrEmpty(jwtTenantId))
        {
            return jwtTenantId;
        }

        // 2. Fallback to Header (Low Priority)
        if (context.Request.Headers.TryGetValue(TenantHeader, out var headerTenantId) && !string.IsNullOrWhiteSpace(headerTenantId))
        {
            return headerTenantId;
        }

        return null;
    }

    private string? ResolveFromJwt(HttpContext context)
    {
        var authHeader = context.Request.Headers["Authorization"].ToString();
        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authHeader.Substring("Bearer ".Length).Trim();
        try
        {
            var handler = new JwtSecurityTokenHandler();
            if (!handler.CanReadToken(token))
            {
                context.Items["IsInvalidToken"] = true;
                return null;
            }

            var jwtToken = handler.ReadJwtToken(token);

            // DEBUG LOGGING: Let's see what's in this token
            var allClaims = string.Join(", ", jwtToken.Claims.Select(c => c.Type));
            Serilog.Log.Information("JWT Claims found: {Claims}", allClaims);

            // Priority: tenantId (ASP.NET) > teacherId (Node.js)
            var tenantIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == AspNetTenantClaim)?.Value;
            if (!string.IsNullOrEmpty(tenantIdClaim))
            {
                return tenantIdClaim;
            }

            var teacherIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == NodeTeacherClaim)?.Value;
            if (!string.IsNullOrEmpty(teacherIdClaim))
            {
                return teacherIdClaim;
            }
            
            Serilog.Log.Warning("Could not find claims '{AspNet}' or '{Node}' in token.", AspNetTenantClaim, NodeTeacherClaim);
        }
        catch
        {
            context.Items["IsInvalidToken"] = true;
        }

        return null;
    }
}
