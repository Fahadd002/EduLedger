namespace EduLedger.Domain.Contracts;

public interface IAggregateRoot<TKey>
{
    TKey Id { get; set; }
}