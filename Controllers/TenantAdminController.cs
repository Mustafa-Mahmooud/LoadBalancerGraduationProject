using LoadBalancerGraduationProject.Core.Enums;
using LoadBalancerGraduationProject.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LoadBalancerGraduationProject.Controllers;

[ApiController]
[Route("api/admin/tenants")]
public class TenantAdminController : ControllerBase
{
    private readonly ITenantAssignmentService _assignmentService;

    public TenantAdminController(ITenantAssignmentService assignmentService)
    {
        _assignmentService = assignmentService;
    }

    [HttpGet("{tenantId}")]
    public async Task<IActionResult> GetAssignment(string tenantId)
    {
        var backend = await _assignmentService.GetAssignedBackendAsync(tenantId);
        return Ok(new { tenantId, assignedBackend = backend?.ToString() ?? "None (Hashing Fallback)" });
    }

    [HttpPost("{tenantId}/assign")]
    public async Task<IActionResult> AssignBackend(string tenantId, [FromBody] BackendAssignmentRequest request)
    {
        await _assignmentService.SetAssignedBackendAsync(tenantId, request.Backend);
        return Ok(new { message = $"Tenant {tenantId} assigned to {request.Backend}" });
    }
}

public record BackendAssignmentRequest(BackendType Backend);
