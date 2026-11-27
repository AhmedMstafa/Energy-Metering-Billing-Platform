using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Services;

namespace EnergyMetering.Infrastructure.Services;

public sealed class RolloverDetector : IRolloverDetector
{
    public ConsumptionResult Calculate(
        decimal previousValue,
        decimal currentValue,
        decimal maxMeterValue,
        bool isBidirectional = false) =>
        ConsumptionCalculator.Calculate(previousValue, currentValue, maxMeterValue, isBidirectional);
}
