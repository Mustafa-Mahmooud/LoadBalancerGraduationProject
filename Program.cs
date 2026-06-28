using LoadBalancerGraduationProject.Core.Interfaces;
using LoadBalancerGraduationProject.Infrastructure.HealthChecks;
using LoadBalancerGraduationProject.Infrastructure.Middleware;
using LoadBalancerGraduationProject.Infrastructure.Services;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using StackExchange.Redis;
using Yarp.ReverseProxy.Transforms;

var builder = WebApplication.CreateBuilder(args);

// 1. Setup Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddControllers();

// 2. Add Infrastructure Services
builder.Services.AddSingleton<ITenantResolver, TenantResolver>();

if (builder.Configuration.GetValue<bool>("Redis:Enabled"))
{
    var redisConn = builder.Configuration.GetValue<string>("Redis:ConnectionString") ?? "localhost";
    builder.Services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(redisConn));
    builder.Services.AddSingleton<ITenantAssignmentService, RedisTenantAssignmentService>();
}
else
{
    builder.Services.AddSingleton<ITenantAssignmentService, InMemoryTenantAssignmentService>();
}

// 3. Add YARP
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(builderContext =>
    {
        builderContext.AddRequestTransform(transformContext =>
        {
            var context = transformContext.HttpContext;
            if (context.Items.TryGetValue("TenantId", out var tenantIdObj) && tenantIdObj is string tenantId)
            {
                // Explicitly set ALL possible tenant headers to ensure the backend finds what it needs
                var headers = transformContext.ProxyRequest.Headers;
                
                string[] headerNames = { "X-Tenant-ID", "X-Tenant-Id", "tenantId", "_id", "id", "teacherId", "X-Teacher-ID" };
                
                foreach (var name in headerNames)
                {
                    headers.Remove(name);
                    headers.TryAddWithoutValidation(name, tenantId);
                }
            }
            return ValueTask.CompletedTask;
        });
    });

// 4. Add Health Checks
builder.Services.AddHealthChecks()
    .AddCheck("loadbalancer", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy("Load Balancer is running"))
    .AddTypeActivatedCheck<BackendHealthCheck>(
        "node-backend", 
        args: new object[] { "https://edu-center-back-end-ii1z.vercel.app/health" })
    .AddTypeActivatedCheck<BackendHealthCheck>(
        "dotnet-backend", 
        args: new object[] { "https://educenter.runasp.net/health" });

// 5. Add OpenTelemetry
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("TenantLoadBalancer"))
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddConsoleExporter());

// 6. Add HttpClient for Health Checks
builder.Services.AddHttpClient();

var app = builder.Build();

// 7. Middleware Pipeline
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseMiddleware<LoggingMiddleware>();

app.MapControllers();

// Configure YARP
app.MapReverseProxy(proxyPipeline =>
{
    proxyPipeline.UseMiddleware<BackendRoutingMiddleware>();
});

// 8. Health Check Endpoints
app.MapHealthChecks("/health/loadbalancer", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = (check) => check.Name == "loadbalancer"
});

app.MapHealthChecks("/health/node", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = (check) => check.Name == "node-backend"
});

app.MapHealthChecks("/health/dotnet", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = (check) => check.Name == "dotnet-backend"
});

app.MapHealthChecks("/health/all");

try
{
    Log.Information("Starting Load Balancer...");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Load Balancer terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
