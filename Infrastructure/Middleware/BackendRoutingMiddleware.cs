using System.Threading;
using LoadBalancerGraduationProject.Core.Enums;
using LoadBalancerGraduationProject.Core.Interfaces;
using LoadBalancerGraduationProject.Core.Utilities;
using Yarp.ReverseProxy;
using Yarp.ReverseProxy.Model;

namespace LoadBalancerGraduationProject.Infrastructure.Middleware;

public class BackendRoutingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IProxyStateLookup _proxyStateLookup;

    public BackendRoutingMiddleware(RequestDelegate next, IProxyStateLookup proxyStateLookup)
    {
        _next = next;
        _proxyStateLookup = proxyStateLookup;
    }

    private static long _publicRequestCounter = 0;

    public async Task InvokeAsync(HttpContext context, ITenantAssignmentService assignmentService)
    {
        var isPublic = context.Items.ContainsKey("IsPublicRequest") && (bool)context.Items["IsPublicRequest"]!;
        var tenantId = context.Items["TenantId"] as string;

        BackendType targetBackend;

        if (isPublic && string.IsNullOrEmpty(tenantId))
        {
            // Round-robin for public requests
            var count = Interlocked.Increment(ref _publicRequestCounter);
            targetBackend = (count % 2 == 0) ? BackendType.Node : BackendType.DotNet;
            context.Items["SelectedBackend"] = $"{targetBackend} (Public Round-Robin)";
        }
        else if (string.IsNullOrEmpty(tenantId))
        {
            await _next(context);
            return;
        }
        else
        {
            // 1. Check explicit assignment
            var assignedBackend = await assignmentService.GetAssignedBackendAsync(tenantId);
            
            if (assignedBackend.HasValue)
            {
                targetBackend = assignedBackend.Value;
            }
            else
            {
                // 2. Deterministic hashing
                var index = DeterministicHash.GetIndex(tenantId, 2);
                targetBackend = index == 0 ? BackendType.Node : BackendType.DotNet;
            }
            context.Items["SelectedBackend"] = targetBackend.ToString();
        }

        var clusterId = targetBackend == BackendType.Node ? "node-cluster" : "dotnet-cluster";

        // Get the reverse proxy feature
        var proxyFeature = context.GetReverseProxyFeature();
        if (proxyFeature != null && _proxyStateLookup.TryGetCluster(clusterId, out var cluster))
        {
            // 1. Override the cluster destinations
            proxyFeature.AvailableDestinations = cluster.Destinations.Values.ToList();
        }

        await _next(context);
    }
}
