using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Entities;

namespace EduLedger.Infrastructure.Data.Repositories;

public class PaymentReversalRepository : Repository<PaymentReversal, Guid>, IPaymentReversalRepository
{
    public PaymentReversalRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }
}
