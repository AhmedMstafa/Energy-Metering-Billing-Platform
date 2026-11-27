using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Entities;

namespace EnergyMetering.Application.Common.Interfaces;

public interface IPaymentMatcher
{
    Task<PaymentMatchResultDto> MatchStatementAsync(
        BankStatement statement,
        string matchedBy,
        CancellationToken cancellationToken = default);
}
