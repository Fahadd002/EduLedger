using EduLedger.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace EduLedger.Infrastructure.Extensions;

public static class DbContextExtension
{
    public static void AddDbContext(this IServiceCollection services, string connectionString, Assembly migrationAssembly)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString, x => x.MigrationsAssembly(migrationAssembly.FullName)));
    }
}