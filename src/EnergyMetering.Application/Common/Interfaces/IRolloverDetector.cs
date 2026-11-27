using EnergyMetering.Domain.Services;

namespace EnergyMetering.Application.Common.Interfaces;

public interface IRolloverDetector
{
    ConsumptionResult Calculate(
        decimal previousValue,
        decimal currentValue,
        decimal maxMeterValue,
        bool isBidirectional = false);
}
