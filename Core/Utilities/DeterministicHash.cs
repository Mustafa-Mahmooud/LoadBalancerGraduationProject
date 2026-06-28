using System.Security.Cryptography;
using System.Text;

namespace LoadBalancerGraduationProject.Core.Utilities;

public static class DeterministicHash
{
    public static int GetHash(string input)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
        
        // Use the first 4 bytes to create an int
        return BitConverter.ToInt32(bytes, 0);
    }

    public static int GetIndex(string input, int count)
    {
        if (count <= 0) return 0;
        var hash = GetHash(input);
        return Math.Abs(hash % count);
    }
}
