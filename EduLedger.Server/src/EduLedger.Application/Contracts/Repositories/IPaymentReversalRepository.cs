using EduLedger.Domain.Contracts;
using EduLedger.Domain.Entities;

namespace EduLedger.Application.Contracts.Repositories;

public interface IPaymentReversalRepository : IRepository<PaymentReversal, Guid> { }

