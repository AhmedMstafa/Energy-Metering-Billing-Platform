namespace EnergyMetering.Domain.Exceptions;

public class MeterRolloverException(string message) : Exception(message);
