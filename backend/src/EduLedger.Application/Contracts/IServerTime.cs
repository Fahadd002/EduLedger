namespace EduLedger.Application.Contracts;

public interface IServerTime
{
    DateTime Now { get; }
    DateTime UtcNow { get; }
}