namespace EnergyMetering.Domain.Common;

/// <summary>
/// Generates human-readable identifiers such as mtr_1a2b3c4d5e6f.
/// </summary>
public static class IdGenerator
{
    public static string New(string prefix) =>
        $"{prefix}_{Guid.NewGuid():N}"[..(prefix.Length + 13)];
}
