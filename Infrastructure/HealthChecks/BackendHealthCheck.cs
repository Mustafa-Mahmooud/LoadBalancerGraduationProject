using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Net.Http;

namespace LoadBalancerGraduationProject.Infrastructure.HealthChecks;

public class BackendHealthCheck : IHealthCheck
{
    private readonly HttpClient _httpClient;
    private readonly string _url;

    public BackendHealthCheck(HttpClient httpClient, string url)
    {
        _httpClient = httpClient;
        _url = url;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync(_url, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return HealthCheckResult.Healthy($"Backend at {_url} is healthy.");
            }
            return HealthCheckResult.Unhealthy($"Backend at {_url} returned {response.StatusCode}.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"Backend at {_url} is unreachable.", ex);
        }
    }
}
