namespace EnergyMetering.Domain.Common;

/// <summary>
/// Financial rounding helpers. Banker's rounding avoids upward bias on large billing batches.
/// </summary>
public static class DecimalExtensions
{
    public static decimal Round4(this decimal value) =>
        Math.Round(value, 4, MidpointRounding.ToEven);

    public static decimal Round2(this decimal value) =>
        Math.Round(value, 2, MidpointRounding.ToEven);
}
