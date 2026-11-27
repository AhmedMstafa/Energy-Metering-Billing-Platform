namespace EnergyMetering.Application.Common.Exceptions;

public sealed class NotFoundException(string resource, string id)
    : Exception($"{resource} '{id}' was not found.");
