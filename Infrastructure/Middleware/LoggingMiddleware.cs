using System.Diagnostics;

namespace LoadBalancerGraduationProject.Infrastructure.Middleware;

public class LoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<LoggingMiddleware> _logger;

    public LoggingMiddleware(RequestDelegate next, ILogger<LoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        var tenantId = context.Items["TenantId"]?.ToString() ?? "Unknown";
        var correlationId = context.Items["CorrelationId"]?.ToString() ?? "Unknown";
        
        try
        {
            await _next(context);
        }
        finally
        {
            sw.Stop();
            var selectedBackend = context.Items["SelectedBackend"]?.ToString() ?? "None";
            
            _logger.LogInformation(
                "Request Finished: Tenant={TenantId}, Backend={SelectedBackend}, Path={Path}, CorrelationId={CorrelationId}, Status={StatusCode}, Duration={Duration}ms",
                tenantId,
                selectedBackend,
                context.Request.Path,
                correlationId,
                context.Response.StatusCode,
                sw.ElapsedMilliseconds);
        }
    }
}
