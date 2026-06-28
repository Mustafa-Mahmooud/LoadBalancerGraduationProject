namespace LoadBalancerGraduationProject.Core.Interfaces;

public interface ITenantResolver
{
    string? ResolveTenantId(HttpContext context);
}
