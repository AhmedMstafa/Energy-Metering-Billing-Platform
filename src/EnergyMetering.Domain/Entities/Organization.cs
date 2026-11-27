using EnergyMetering.Domain.Common;

namespace EnergyMetering.Domain.Entities;

public sealed class Organization : BaseEntity, IAggregateRoot
{
    public Organization()
    {
    }

    public Organization(string id, string name, string currency = "EGP")
        : base(id)
    {
        Name = name;
        Currency = currency;
    }

    public string Name { get; set; } = default!;
    public string Currency { get; set; } = "EGP";
    public bool IsActive { get; set; } = true;
}
