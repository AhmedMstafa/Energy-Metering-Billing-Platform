using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Reconciliation;

public sealed record ImportBankStatementCommand(
    string OrganizationId,
    string RequesterId,
    ImportBankStatementRequest Data) : ICommand<ApiResponse<ImportBankStatementResult>>;

public sealed class ImportBankStatementValidator : AbstractValidator<ImportBankStatementCommand>
{
    public ImportBankStatementValidator()
    {
        RuleFor(x => x.Data.StatementReference).NotEmpty();
        RuleFor(x => x.Data.BankName).NotEmpty();
        RuleFor(x => x.Data.Transactions).NotEmpty();
        RuleForEach(x => x.Data.Transactions).ChildRules(tx =>
        {
            tx.RuleFor(x => x.TransactionReference).NotEmpty();
            tx.RuleFor(x => x.Amount).GreaterThan(0);
        });
    }
}

public sealed class ImportBankStatementHandler(IApplicationDbContext db, IPaymentMatcher matcher)
    : IRequestHandler<ImportBankStatementCommand, ApiResponse<ImportBankStatementResult>>
{
    public async Task<ApiResponse<ImportBankStatementResult>> Handle(
        ImportBankStatementCommand request,
        CancellationToken cancellationToken)
    {
        var duplicate = db.BankStatements.Any(x =>
            x.OrganizationId == request.OrganizationId &&
            x.StatementReference == request.Data.StatementReference);
        if (duplicate)
        {
            throw new ConflictException($"Bank statement '{request.Data.StatementReference}' was already imported.");
        }

        var statement = new BankStatement(
            IdGenerator.New("stmt"),
            request.OrganizationId,
            request.Data.StatementReference,
            request.Data.BankName)
        {
            CreatedBy = request.RequesterId
        };

        foreach (var input in request.Data.Transactions)
        {
            statement.Transactions.Add(new BankTransaction(
                IdGenerator.New("tx"),
                statement.Id,
                request.OrganizationId,
                input.TransactionReference,
                input.BookingDate,
                input.Amount,
                input.Narrative,
                input.Currency)
            {
                CreatedBy = request.RequesterId
            });
        }

        db.Add(statement);
        await db.SaveChangesAsync(cancellationToken);

        var matchResult = await matcher.MatchStatementAsync(statement, "System", cancellationToken);

        return ApiResponse<ImportBankStatementResult>.Success(statement.Id, new ImportBankStatementResult(
            statement.Id,
            statement.Transactions.Count,
            matchResult.AutoMatchedCount,
            matchResult.UnmatchedCount));
    }
}
