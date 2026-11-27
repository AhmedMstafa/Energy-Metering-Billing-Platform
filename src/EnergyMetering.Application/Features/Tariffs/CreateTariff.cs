using EnergyMetering.Application.Common.Abstractions;
using EnergyMetering.Application.Common.Exceptions;
using EnergyMetering.Application.Common.Interfaces;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Entities;
using FluentValidation;
using MediatR;

namespace EnergyMetering.Application.Features.Tariffs;

public sealed record CreateTariffCommand(
    string OrganizationId,
    string RequesterId,
    CreateTariffRequest Data) : ICommand<ApiResponse<CreateTariffResult>>;

public sealed class CreateTariffValidator : AbstractValidator<CreateTariffCommand>
{
    public CreateTariffValidator()
    {
        RuleFor(x => x.Data.TariffCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Data.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Data.Currency).NotEmpty().MaximumLength(10);
        RuleFor(x => x.Data.TimeBands).NotEmpty();
        RuleForEach(x => x.Data.TimeBands).ChildRules(band =>
        {
            band.RuleFor(x => x.RatePerKwh).GreaterThanOrEqualTo(0);
        });
        RuleForEach(x => x.Data.Tiers).ChildRules(tier =>
        {
            tier.RuleFor(x => x.Multiplier).GreaterThan(0);
        });
    }
}

public sealed class CreateTariffHandler(IApplicationDbContext db) : IRequestHandler<CreateTariffCommand, ApiResponse<CreateTariffResult>>
{
    public async Task<ApiResponse<CreateTariffResult>> Handle(
        CreateTariffCommand request,
        CancellationToken cancellationToken)
    {
        var duplicate = db.Tariffs.Any(x => x.TariffCode == request.Data.TariffCode);
        if (duplicate)
        {
            throw new ConflictException($"Tariff code '{request.Data.TariffCode}' already exists.");
        }

        var tariff = new Tariff(
            IdGenerator.New("tar"),
            request.OrganizationId,
            request.Data.TariffCode,
            request.Data.Name,
            request.Data.Currency,
            request.Data.EffectiveFrom,
            request.Data.EffectiveTo)
        {
            CreatedBy = request.RequesterId
        };

        foreach (var band in request.Data.TimeBands)
        {
            tariff.TimeBands.Add(new TariffTimeBand(
                IdGenerator.New("band"),
                tariff.Id,
                band.BandName,
                band.StartTime,
                band.EndTime,
                band.RatePerKwh.Round4())
            {
                CreatedBy = request.RequesterId
            });
        }

        foreach (var tier in request.Data.Tiers.OrderBy(x => x.TierNumber))
        {
            tariff.Tiers.Add(new TariffTier(
                IdGenerator.New("tier"),
                tariff.Id,
                tier.TierNumber,
                tier.MaxKwh,
                tier.Multiplier)
            {
                CreatedBy = request.RequesterId
            });
        }

        db.Add(tariff);
        await db.SaveChangesAsync(cancellationToken);

        return ApiResponse<CreateTariffResult>.Success(tariff.Id,
            new CreateTariffResult(tariff.Id, tariff.IsActive ? "Active" : "Inactive", tariff.CreatedAt));
    }
}
