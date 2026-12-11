using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Infrastructure.Data;
using EduLedger.Infrastructure.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace EduLedger.Infrastructure.Extensions;

public static class DependencyInjections
{
    public static IServiceCollection AddInfrastructureDependency(this IServiceCollection services, string rootPath)
    {
        services.AddScoped<IApplicationUnitOfWork, ApplicationUnitOfWork>();
        services.AddSingleton<IServerTime, ServerTime>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<ITrainingProgramRepository, TrainingProgramRepository>();
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IPaymentReversalRepository, PaymentReversalRepository>();
        services.AddScoped<IBranchReceiptCounterRepository, BranchReceiptCounterRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IIdempotencyRepository, IdempotencyRepository>();
        return services;
    }
}
