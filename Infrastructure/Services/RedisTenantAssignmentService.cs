using LoadBalancerGraduationProject.Core.Enums;
using LoadBalancerGraduationProject.Core.Interfaces;
using StackExchange.Redis;

namespace LoadBalancerGraduationProject.Infrastructure.Services;

public class RedisTenantAssignmentService : ITenantAssignmentService
{
    private readonly IDatabase _db;
    private const string RedisKeyPrefix = "tenant_assignment:";

    public RedisTenantAssignmentService(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    public async Task<BackendType?> GetAssignedBackendAsync(string tenantId)
    {
        var value = await _db.StringGetAsync($"{RedisKeyPrefix}{tenantId}");
        if (value.HasValue && Enum.TryParse<BackendType>(value, out var backend))
        {
            return backend;
        }
        return null;
    }

    public async Task SetAssignedBackendAsync(string tenantId, BackendType backend)
    {
        await _db.StringSetAsync($"{RedisKeyPrefix}{tenantId}", backend.ToString());
    }
}
