using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Readings;

public sealed record CorrectReadingCommand(
    string OrganizationId,
    string RequesterId,
    CorrectReadingRequest Data) : ICommand<ApiResponse<CorrectReadingResult>>;

public sealed class CorrectReadingValidator : AbstractValidator<CorrectReadingCommand>
{
    public CorrectReadingValidator()
    {
        RuleFor(x => x.Data.ReadingId).NotEmpty();
        RuleFor(x => x.Data.CorrectedReadingValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Data.ReasonCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Data.AuditReason).NotEmpty().MinimumLength(5);
    }
}

public sealed class CorrectReadingHandler(IApplicationDbContext db)
    : IRequestHandler<CorrectReadingCommand, ApiResponse<CorrectReadingResult>>
{
    public async Task<ApiResponse<CorrectReadingResult>> Handle(
        CorrectReadingCommand request,
        CancellationToken cancellationToken)
    {
        var reading = db.MeterReadings
            .FirstOrDefault(x => x.Id == request.Data.ReadingId);
        if (reading is null)
        {
            throw new NotFoundException("MeterReading", request.Data.ReadingId);
        }

        var meter = db.Meters.FirstOrDefault(
            x => x.Id == reading.MeterId && x.OrganizationId == request.OrganizationId);
        if (meter is null)
        {
            throw new ForbiddenException("Meter reading belongs to another organization.");
        }

        var previousValue = reading.RawValue;
        var adjustedDelta = (request.Data.CorrectedReadingValue - previousValue).Round4();

        var correction = new ReadingCorrection(
            IdGenerator.New("corr"),
            reading.Id,
            previousValue,
            request.Data.CorrectedReadingValue,
            adjustedDelta,
            request.Data.ReasonCode,
            request.Data.AuditReason,
            request.RequesterId)
        {
            CreatedBy = request.RequesterId
        };
        db.Add(correction);

        reading.IsCorrected = true;
        reading.RawValue = request.Data.CorrectedReadingValue;
        reading.CalculatedDeltaKwh = adjustedDelta;
        meter.ApplyReading(request.Data.CorrectedReadingValue);

        var invoice = db.Invoices
            .Where(x => x.MeterId == meter.Id &&
                        x.PeriodStart <= reading.ReadingTimestamp &&
                        x.PeriodEnd >= reading.ReadingTimestamp)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefault();

        if (invoice is not null && adjustedDelta != 0)
        {
            var rates = db.InvoiceLineItems
                .Where(x => x.InvoiceId == invoice.Id && x.LineType == LineItemType.EnergyCharge)
                .Select(x => x.RatePerKwh)
                .ToList();
            var rate = rates.Count > 0 ? rates.Average().Round4() : 1m;

            invoice.LineItems.Add(new InvoiceLineItem(
                IdGenerator.New("li"),
                invoice.Id,
                LineItemType.AdjustmentCorrection,
                null,
                adjustedDelta,
                rate,
                (adjustedDelta * rate).Round4())
            {
                CreatedBy = request.RequesterId
            });
            invoice.RecalculateTotals();
        }

        db.Add(new AuditLog(
            IdGenerator.New("aud"),
            request.OrganizationId,
            "MeterReading",
            reading.Id,
            "CORRECT_READING",
            request.RequesterId,
            "{}",
            $"Adjusted reading {reading.Id} by {adjustedDelta} kWh: {request.Data.AuditReason}"));

        await db.SaveChangesAsync(cancellationToken);

        var status = adjustedDelta < 0 ? "CREDIT_NOTE_QUEUED" : "DEBIT_NOTE_QUEUED";
        return ApiResponse<CorrectReadingResult>.Success(correction.Id, new CorrectReadingResult(
            correction.Id,
            previousValue,
            correction.CorrectedRawValue,
            adjustedDelta,
            invoice?.Id,
            status));
    }
}
