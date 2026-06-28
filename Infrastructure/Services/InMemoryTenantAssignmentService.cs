using System.Collections.Concurrent;
using LoadBalancerGraduationProject.Core.Enums;
using LoadBalancerGraduationProject.Core.Interfaces;

namespace LoadBalancerGraduationProject.Infrastructure.Services;

public class InMemoryTenantAssignmentService : ITenantAssignmentService
{
    private readonly ConcurrentDictionary<string, BackendType> _assignments = new();

    public InMemoryTenantAssignmentService()
    {
        // Explicitly assign this specific tenant to Node for testing
        _assignments["69f9d962526c4e583b071b35"] = BackendType.Node;
    }

    public Task<BackendType?> GetAssignedBackendAsync(string tenantId)
    {
        if (_assignments.TryGetValue(tenantId, out var backend))
        {
            return Task.FromResult<BackendType?>(backend);
        }
        return Task.FromResult<BackendType?>(null);
    }

    public Task SetAssignedBackendAsync(string tenantId, BackendType backend)
    {
        _assignments[tenantId] = backend;
        return Task.CompletedTask;
    }
}
