namespace EnergyMetering.Domain.Exceptions;

public class NegativeConsumptionException(string message) : Exception(message);
