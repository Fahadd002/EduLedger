using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace EduLedger.Infrastructure.Data.Repositories;

public class BranchReceiptCounterRepository : IBranchReceiptCounterRepository
{
    private readonly ApplicationDbContext _db;
    public BranchReceiptCounterRepository(ApplicationDbContext db) { _db = db; }

    public async Task<long> GetNextReceiptNumberAsync(Guid branchId, CancellationToken cancellationToken)
    {
        var conn = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        var currentTx = _db.Database.CurrentTransaction;
        if (currentTx is not null)
            cmd.Transaction = currentTx.GetDbTransaction() as NpgsqlTransaction;

        cmd.CommandText = @"
INSERT INTO ""BranchReceiptCounters"" (""BranchId"", ""LastIssuedNumber"", ""UpdatedAt"")
VALUES (@branchId, 1, @now)
ON CONFLICT (""BranchId"") DO UPDATE
SET ""LastIssuedNumber"" = ""BranchReceiptCounters"".""LastIssuedNumber"" + 1,
    ""UpdatedAt"" = @now
RETURNING ""LastIssuedNumber"";";
        cmd.Parameters.AddWithValue("branchId", branchId);
        cmd.Parameters.AddWithValue("now", DateTimeOffset.UtcNow);

        var result = await cmd.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(result);
    }
}
