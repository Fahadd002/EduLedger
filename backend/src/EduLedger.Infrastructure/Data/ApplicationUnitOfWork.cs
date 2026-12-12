using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data;

public class ApplicationUnitOfWork : UnitOfWork, IApplicationUnitOfWork
{
    public ISqlUtility SqlUtility { get; }
    public IBranchRepository BranchRepository { get; }
    public ITrainingProgramRepository TrainingProgramRepository { get; }
    public ICourseRepository CourseRepository { get; }
    public IStudentRepository StudentRepository { get; }
    public IEnrollmentRepository EnrollmentRepository { get; }
    public IPaymentRepository PaymentRepository { get; }
    public IPaymentReversalRepository PaymentReversalRepository { get; }
    public IBranchReceiptCounterRepository BranchReceiptCounterRepository { get; }
    public IReportRepository ReportRepository { get; }
    public IIdempotencyRepository IdempotencyRepository { get; }

    public ApplicationUnitOfWork(
        ApplicationDbContext dbContext,
        IBranchRepository branchRepository,
        ITrainingProgramRepository trainingProgramRepository,
        ICourseRepository courseRepository,
        IStudentRepository studentRepository,
        IEnrollmentRepository enrollmentRepository,
        IPaymentRepository paymentRepository,
        IPaymentReversalRepository paymentReversalRepository,
        IBranchReceiptCounterRepository branchReceiptCounterRepository,
        IReportRepository reportRepository,
        IIdempotencyRepository idempotencyRepository)
        : base(dbContext)
    {
        SqlUtility = new SqlUtility(dbContext.Database.GetDbConnection());
        BranchRepository = branchRepository;
        TrainingProgramRepository = trainingProgramRepository;
        CourseRepository = courseRepository;
        StudentRepository = studentRepository;
        EnrollmentRepository = enrollmentRepository;
        PaymentRepository = paymentRepository;
        PaymentReversalRepository = paymentReversalRepository;
        BranchReceiptCounterRepository = branchReceiptCounterRepository;
        ReportRepository = reportRepository;
        IdempotencyRepository = idempotencyRepository;
    }
}
