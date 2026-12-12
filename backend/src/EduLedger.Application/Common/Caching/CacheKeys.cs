using System.Security.Cryptography;
using System.Text;

namespace EduLedger.Application.Common.Caching;

public static class CacheKeys
{
    public const string BranchesAll = "eduledger:branches:all";
    public const string ProgramsAll = "eduledger:programs:all";

    public static string IdempotencyResponse(string operation, string key) =>
        $"eduledger:idempotency:response:{operation}:{Hash(key)}";

    public static string IdempotencyLock(string key) =>
        $"lock:idempotency:{Hash(key)}";

    public static string StudentLock(Guid studentId) =>
        $"lock:student:{studentId:N}";

    public static string BranchReceiptLock(Guid branchId) =>
        $"lock:branch-receipt:{branchId:N}";

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
