using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Infrastructure.Caching;
using EduLedger.Infrastructure.Data;
using EduLedger.Infrastructure.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace EduLedger.Infrastructure.Extensions;

public static class DependencyInjections
{
    public static IServiceCollection AddRedisCache(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var options = ConfigurationOptions.Parse(connectionString);
            options.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(options);
        });
        services.AddSingleton<RedisCacheService>();
        services.AddSingleton<ICacheService>(provider => provider.GetRequiredService<RedisCacheService>());

        return services;
    }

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
