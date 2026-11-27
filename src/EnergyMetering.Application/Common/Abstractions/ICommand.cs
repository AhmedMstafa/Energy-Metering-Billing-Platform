using MediatR;

namespace EnergyMetering.Application.Common.Abstractions;

/// <summary>Marker for requests that must run inside a database transaction.</summary>
public interface ITransactionalRequest;

public interface ICommand<out TResponse> : IRequest<TResponse>, ITransactionalRequest;

public interface IQuery<out TResponse> : IRequest<TResponse>;
