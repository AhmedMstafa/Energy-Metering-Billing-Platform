namespace EnergyMetering.Application.Common.Interfaces;

/// <summary>
/// Provider-neutral transaction abstraction for the Application transaction behavior.
/// </summary>
public interface ITransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
    Task RollbackAsync(CancellationToken cancellationToken = default);
}
