using MediatR;

namespace EnergyMetering.Application.Common.Abstractions;

public interface ICommand<out TResponse> : IRequest<TResponse>;

public interface IQuery<out TResponse> : IRequest<TResponse>;
