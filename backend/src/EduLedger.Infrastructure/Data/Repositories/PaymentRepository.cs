using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class PaymentRepository : Repository<Payment, Guid>, IPaymentRepository
{
    public PaymentRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<Payment?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await GetAsync(
            filter: x => x.Id == id,
            include: q => q
                .Include(x => x.Enrollment)
                .Include(x => x.Reversal!),
            cancellationToken: cancellationToken);

        return result.FirstOrDefault();
    }

    public async Task<Guid?> GetStudentIdByPaymentIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await SingleOrDefaultAsync(
            selector: payment => (Guid?)payment.Enrollment.StudentId,
            predicate: payment => payment.Id == id,
            disableTracking: true,
            cancellationToken: cancellationToken);
    }
}
