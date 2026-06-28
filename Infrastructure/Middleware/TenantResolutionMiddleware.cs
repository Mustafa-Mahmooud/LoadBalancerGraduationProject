using LoadBalancerGraduationProject.Core.Interfaces;

namespace LoadBalancerGraduationProject.Infrastructure.Middleware;

public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly string[] PublicPaths =
    {
        "/api/v1/teacher/auth/register",
        "/api/v1/teacher/auth/login",
        "/api/v1/teacher/auth/verify-email",
        "/api/v1/teacher/auth/resend-otp",
        "/api/v1/teacher/auth/forgot-password",
        "/api/v1/teacher/auth/reset-password",
        "/api/v1/teacher/auth/verify-forgot-password",
        "/api/Bundles",
        "/api/v1/lesson/free",
        "/payment/plans",
        "/subscription/plans"
    };

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantResolver tenantResolver)
    {
        var path = context.Request.Path.Value ?? "";
        var isPublic = PublicPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));

        var tenantId = tenantResolver.ResolveTenantId(context);

        // 1. Check if token was invalid
        if (context.Items.ContainsKey("IsInvalidToken") && (bool)context.Items["IsInvalidToken"]!)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized: Invalid or expired token." });
            return;
        }

        // 2. Check if tenantId is missing (only block if NOT a public path)
        if (string.IsNullOrEmpty(tenantId) && !isPublic)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = "Bad Request: Tenant identifier (tenantId/teacherId) is missing." });
            return;
        }

        context.Items["TenantId"] = tenantId;
        context.Items["IsPublicRequest"] = isPublic;

        using (Serilog.Context.LogContext.PushProperty("TenantId", tenantId ?? "Public"))
        {
            await _next(context);
        }
    }
}
