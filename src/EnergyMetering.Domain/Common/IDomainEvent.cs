namespace EnergyMetering.Domain.Common;

public interface IDomainEvent
{
    string Id { get; }
    DateTimeOffset OccurredAt { get; }
}
