using System.Text.RegularExpressions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EnergyMetering.Infrastructure.Services;

/// <summary>
/// Matches bank transactions to outstanding invoices by reference code, customer code and amount.
/// </summary>
public sealed class PaymentMatcher(IApplicationDbContext db) : IPaymentMatcher
{
    private static readonly Regex InvoiceReferencePattern = new(
        @"\bINV-[A-Za-z0-9_-]+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public async Task<PaymentMatchResultDto> MatchStatementAsync(
        BankStatement statement,
        string matchedBy,
        CancellationToken cancellationToken = default)
    {
        var openInvoices = await db.Invoices
            .Where(x => x.Status != InvoiceStatus.Cancelled && x.PaidAmount < x.TotalAmount)
            .ToListAsync(cancellationToken);

        var meters = await db.Meters
            .Select(x => new { x.Id, x.CustomerId })
            .ToListAsync(cancellationToken);
        var customerByMeter = meters.ToDictionary(x => x.Id, x => x.CustomerId, StringComparer.Ordinal);

        var autoMatched = 0;
        var unmatched = 0;

        foreach (var transaction in statement.Transactions)
        {
            var reference = InvoiceReferencePattern.Match(transaction.Narrative).Value;
            var customerToken = ExtractCustomerToken(transaction.Narrative);

            var candidates = openInvoices
                .Where(x => Math.Abs(x.TotalAmount - transaction.Amount) <= 0.0001m ||
                            Math.Abs(x.TotalAmount - x.PaidAmount - transaction.Amount) <= 0.0001m)
                .Where(x => customerByMeter.TryGetValue(x.MeterId, out var customerId) &&
                            (string.IsNullOrEmpty(customerToken) ||
                             customerId.EndsWith(customerToken, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(x => string.Equals(x.InvoiceNumber, reference, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ToList();

            var invoice = !string.IsNullOrEmpty(reference)
                ? candidates.FirstOrDefault(x => string.Equals(x.InvoiceNumber, reference, StringComparison.OrdinalIgnoreCase))
                  ?? candidates.FirstOrDefault()
                : candidates.FirstOrDefault();

            if (invoice is null)
            {
                transaction.Status = ReconciliationStatus.Unmatched;
                unmatched++;
                continue;
            }

            var available = (invoice.TotalAmount - invoice.PaidAmount).Round4();
            var matchedAmount = Math.Min(available, transaction.Amount - transaction.AllocatedAmount).Round4();
            if (matchedAmount <= 0)
            {
                transaction.Status = ReconciliationStatus.Unmatched;
                unmatched++;
                continue;
            }

            var reconciliation = new PaymentReconciliation(
                IdGenerator.New("rec"),
                transaction.Id,
                invoice.Id,
                matchedAmount,
                PaymentMatchType.Automatic,
                matchedBy);
            db.Add(reconciliation);

            invoice.PaidAmount = (invoice.PaidAmount + matchedAmount).Round4();
            invoice.Status = invoice.PaidAmount >= invoice.TotalAmount
                ? InvoiceStatus.Paid
                : InvoiceStatus.PartiallyPaid;

            transaction.AllocatedAmount = (transaction.AllocatedAmount + matchedAmount).Round4();
            transaction.Status = ReconciliationStatus.AutoMatched;
            autoMatched++;
        }

        await db.SaveChangesAsync(cancellationToken);
        return new PaymentMatchResultDto(autoMatched, unmatched);
    }

    private static string? ExtractCustomerToken(string narrative)
    {
        var match = Regex.Match(narrative, @"\b(?:Cust|CUST|customer)\s*[:#-]?\s*([A-Za-z0-9_-]+)", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : null;
    }
}
