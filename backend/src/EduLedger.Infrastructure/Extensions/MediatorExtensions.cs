using Cortex.Mediator.DependencyInjection;
using EduLedger.Application.Features.Branches.Command;
using EduLedger.Application.Features.Courses.Command;
using EduLedger.Application.Features.Payments.Command;
using EduLedger.Application.Features.Programs.Command;
using EduLedger.Application.Features.Students.Command;
using Microsoft.Extensions.DependencyInjection;

namespace EduLedger.Infrastructure.Extensions;

public static class MediatorExtensions
{
    public static IServiceCollection AddMediatorDependency(this IServiceCollection services, params Type[] handlerAssemblyMarkers)
    {
        var markers = new List<Type>
        {
            typeof(BranchAddCommand),
            typeof(CreateProgramCommand),
            typeof(UpdateCourseFeeCommand),
            typeof(CreateStudentAdmissionCommand),
            typeof(CreatePaymentCommand),
            typeof(ReversePaymentCommand)
        };

        if (handlerAssemblyMarkers is { Length: > 0 })
            markers.AddRange(handlerAssemblyMarkers);

        services.AddCortexMediator(markers.Distinct().ToArray(), options => options.AddDefaultBehaviors());
        return services;
    }
}
