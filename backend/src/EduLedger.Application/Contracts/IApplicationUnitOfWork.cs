using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Contracts;

namespace EduLedger.Application.Contracts;

public interface IApplicationUnitOfWork : IUnitOfWork
{
    ISqlUtility SqlUtility { get; }
    IBranchRepository BranchRepository { get; }
    ITrainingProgramRepository TrainingProgramRepository { get; }
    ICourseRepository CourseRepository { get; }
    IStudentRepository StudentRepository { get; }
    IEnrollmentRepository EnrollmentRepository { get; }
    IPaymentRepository PaymentRepository { get; }
    IPaymentReversalRepository PaymentReversalRepository { get; }
    IBranchReceiptCounterRepository BranchReceiptCounterRepository { get; }
    IReportRepository ReportRepository { get; }
    IIdempotencyRepository IdempotencyRepository { get; }
}
