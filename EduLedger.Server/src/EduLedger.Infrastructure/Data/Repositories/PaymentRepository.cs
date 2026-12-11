using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class PaymentRepository : Repository<Payment, Guid>, IPaymentRepository
{
    private readonly ApplicationDbContext _db;
    public PaymentRepository(ApplicationDbContext db) : base(db) { _db = db; }

    public async Task<Payment?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _db.Payments
            .Include(x => x.Enrollment).ThenInclude(e => e.Student)
            .Include(x => x.Enrollment).ThenInclude(e => e.Payments).ThenInclude(p => p.Reversal)
            .Include(x => x.ReceivingBranch)
            .Include(x => x.Reversal)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<Guid?> GetStudentIdByPaymentIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _db.Payments
            .AsNoTracking()
            .Where(payment => payment.Id == id)
            .Select(payment => (Guid?)payment.Enrollment.StudentId)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
