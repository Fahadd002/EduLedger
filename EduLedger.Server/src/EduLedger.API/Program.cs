using EduLedger.API.Extensions;
using EduLedger.Infrastructure.Data;
using EduLedger.Infrastructure.Extensions;
using Mapster;
using NpgsqlTypes;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.PostgreSQL.ColumnWriters;

var envDirectory = new DirectoryInfo(AppContext.BaseDirectory);

while (envDirectory is not null && !File.Exists(Path.Combine(envDirectory.FullName, ".env")))
{
    envDirectory = envDirectory.Parent;
}

if (envDirectory is not null)
{
    DotNetEnv.Env.NoClobber().Load(Path.Combine(envDirectory.FullName, ".env"));
}

Log.Logger = new LoggerConfiguration()
    .WriteTo.File("Logs/web-log-.log", rollingInterval: RollingInterval.Day)
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    var redisConnectionString = builder.Configuration["Redis:ConnectionString"]
        ?? throw new InvalidOperationException("Redis connection string 'Redis:ConnectionString' not found.");
    var timeZoneId = builder.Configuration["App:TimeZone"] ?? "Asia/Dhaka";
    var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
    var migrationAssembly = typeof(ApplicationDbContext).Assembly;

    #region Dependency Injection
    string rootPath = new DirectoryInfo(Directory.GetCurrentDirectory()).FullName;
    builder.Services.AddInfrastructureDependency(rootPath);
    builder.Services.AddSingleton(timeZone);
    #endregion

    #region Cortex Mediator Configuration
    builder.Services.AddMediatorDependency(typeof(Program));
    #endregion

    #region Serilog Configuration
    IDictionary<string, ColumnWriterBase> columnWriters = new Dictionary<string, ColumnWriterBase>
    {
        { "Message", new RenderedMessageColumnWriter(NpgsqlDbType.Text) },
        { "MessageTemplate", new MessageTemplateColumnWriter(NpgsqlDbType.Text) },
        { "Level", new LevelColumnWriter(true, NpgsqlDbType.Varchar) },
        { "TimeStamp", new TimestampColumnWriter(NpgsqlDbType.TimestampTz) },
        { "Exception", new ExceptionColumnWriter(NpgsqlDbType.Text) },
        { "Properties", new PropertiesColumnWriter(NpgsqlDbType.Jsonb) }
    };

    builder.Host.UseSerilog((context, lc) => lc
        .MinimumLevel.Error()
        .MinimumLevel.Override("Microsoft", LogEventLevel.Error)
        .Enrich.FromLogContext()
        .ReadFrom.Configuration(context.Configuration)
        .WriteTo.PostgreSQL(
            connectionString: connectionString,
            tableName: "SeriLogs",
            columnOptions: columnWriters,
            needAutoCreateTable: false,
            restrictedToMinimumLevel: LogEventLevel.Error));
    #endregion

    #region Mapster Configuration
    builder.Services.AddMapster();
    #endregion

    #region CORS Configuration
    builder.Services.AddCors(options =>
    {
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:3000"];
        options.AddPolicy("AllowedSites", policy =>
        {
            policy.WithOrigins(allowedOrigins)
                  .WithMethods("GET", "POST", "PUT", "DELETE", "PATCH", "OPTIONS")
                  .WithHeaders("Content-Type", "Idempotency-Key");
        });
    });
    #endregion

    #region DbContext Configuration
    builder.Services.AddDbContext(connectionString, migrationAssembly);
    builder.Services.AddRedisCache(redisConnectionString);
    #endregion

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddProblemDetails();
    builder.Services.AddHealthChecks();
    builder.Services.AddSwaggerGen();

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseApiExceptionHandling();
    app.UseJsonStatusCodePages();
    app.UseHttpsRedirection();
    app.UseCors("AllowedSites");
    app.UseRateLimitConfiguration();
    app.MapControllers();
    app.MapHealthChecks("/health");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application start-up failed");
}
finally
{
    Log.CloseAndFlush();
}
