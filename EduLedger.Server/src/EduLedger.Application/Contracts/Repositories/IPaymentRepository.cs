using EduLedger.Domain.Contracts;
using EduLedger.Domain.Entities;

namespace EduLedger.Application.Contracts.Repositories;

public interface IPaymentRepository : IRepository<Payment, Guid>
{
    Task<Payment?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<Guid?> GetStudentIdByPaymentIdAsync(Guid id, CancellationToken cancellationToken);
}

