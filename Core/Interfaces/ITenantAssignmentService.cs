using LoadBalancerGraduationProject.Core.Enums;

namespace LoadBalancerGraduationProject.Core.Interfaces;

public interface ITenantAssignmentService
{
    Task<BackendType?> GetAssignedBackendAsync(string tenantId);
    Task SetAssignedBackendAsync(string tenantId, BackendType backend);
}
