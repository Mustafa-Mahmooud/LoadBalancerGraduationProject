using LoadBalancerGraduationProject.Core.Utilities;
using Xunit;

namespace LoadBalancerGraduationProject.Tests;

public class DeterministicHashTests
{
    [Theory]
    [InlineData("tenant-a", 2)]
    [InlineData("tenant-b", 2)]
    [InlineData("tenant-c", 2)]
    public void GetIndex_ShouldBeStable(string tenantId, int count)
    {
        // Act
        var index1 = DeterministicHash.GetIndex(tenantId, count);
        var index2 = DeterministicHash.GetIndex(tenantId, count);

        // Assert
        Assert.Equal(index1, index2);
    }

    [Fact]
    public void GetIndex_ShouldDistribute()
    {
        // This is a weak test but demonstrates distribution
        var results = new List<int>();
        for (int i = 0; i < 100; i++)
        {
            results.Add(DeterministicHash.GetIndex($"tenant-{i}", 2));
        }

        Assert.Contains(0, results);
        Assert.Contains(1, results);
    }
}
