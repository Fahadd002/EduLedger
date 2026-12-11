using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Contracts.Repositories;

public interface IReportRepository
{
    Task<DailyCollectionReportDTO?> GetDailyCollectionAsync(Guid branchId, DateOnly date, CancellationToken cancellationToken);
}
