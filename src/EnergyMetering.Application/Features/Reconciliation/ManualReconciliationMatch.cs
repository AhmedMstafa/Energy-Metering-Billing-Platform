using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Reconciliation;

public sealed record ManualReconciliationMatchCommand(
    string OrganizationId,
    string RequesterId,
    ManualReconciliationMatchRequest Data) : ICommand<ApiResponse<ManualReconciliationMatchResult>>;

public sealed class ManualReconciliationMatchValidator : AbstractValidator<ManualReconciliationMatchCommand>
{
    public ManualReconciliationMatchValidator()
    {
        RuleFor(x => x.Data.BankTransactionId).NotEmpty();
        RuleFor(x => x.Data.InvoiceId).NotEmpty();
        RuleFor(x => x.Data.AllocatedAmount).GreaterThan(0);
    }
}

public sealed class ManualReconciliationMatchHandler(IApplicationDbContext db)
    : IRequestHandler<ManualReconciliationMatchCommand, ApiResponse<ManualReconciliationMatchResult>>
{
    public async Task<ApiResponse<ManualReconciliationMatchResult>> Handle(
        ManualReconciliationMatchCommand request,
        CancellationToken cancellationToken)
    {
        var transaction = db.BankTransactions.FirstOrDefault(x =>
            x.Id == request.Data.BankTransactionId && x.OrganizationId == request.OrganizationId);
        if (transaction is null)
        {
            throw new NotFoundException("BankTransaction", request.Data.BankTransactionId);
        }

        var meterIds = db.Meters
            .Where(x => x.OrganizationId == request.OrganizationId)
            .Select(x => x.Id)
            .ToList();
        var invoice = db.Invoices.FirstOrDefault(x =>
            x.Id == request.Data.InvoiceId && meterIds.Contains(x.MeterId));
        if (invoice is null)
        {
            throw new NotFoundException("Invoice", request.Data.InvoiceId);
        }

        var remainingOnInvoice = (invoice.TotalAmount - invoice.PaidAmount).Round4();
        var amount = Math.Min(request.Data.AllocatedAmount, remainingOnInvoice).Round4();

        var reconciliation = new PaymentReconciliation(
            IdGenerator.New("rec"),
            transaction.Id,
            invoice.Id,
            amount,
            PaymentMatchType.Manual,
            request.RequesterId)
        {
            CreatedBy = request.RequesterId
        };
        db.Add(reconciliation);

        invoice.PaidAmount = (invoice.PaidAmount + amount).Round4();
        invoice.Status = invoice.PaidAmount >= invoice.TotalAmount
            ? InvoiceStatus.Paid
            : InvoiceStatus.PartiallyPaid;

        transaction.AllocatedAmount = (transaction.AllocatedAmount + amount).Round4();
        transaction.Status = ReconciliationStatus.ManualMatched;

        db.Add(new AuditLog(
            IdGenerator.New("aud"),
            request.OrganizationId,
            "Invoice",
            invoice.Id,
            "MANUAL_RECONCILIATION",
            request.RequesterId,
            "{}",
            request.Data.Notes ?? $"Manually allocated {amount} from {transaction.TransactionReference}"));

        await db.SaveChangesAsync(cancellationToken);

        var result = new ManualReconciliationMatchResult(
            reconciliation.Id,
            invoice.Status.ToString().ToUpperInvariant(),
            (transaction.Amount - transaction.AllocatedAmount).Round4());
        return ApiResponse<ManualReconciliationMatchResult>.Success(reconciliation.Id, result);
    }
}
