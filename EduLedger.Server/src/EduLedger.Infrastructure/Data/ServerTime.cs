using EduLedger.Application.Contracts;

namespace EduLedger.Infrastructure.Data;

public class ServerTime : IServerTime
{
    public DateTime Now => DateTime.Now;
    public DateTime UtcNow => DateTime.UtcNow;
}