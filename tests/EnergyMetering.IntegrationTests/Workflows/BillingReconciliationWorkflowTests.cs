using EnergyMetering.Application.Common.Models;
using EnergyMetering.Application.Features.Billing;
using EnergyMetering.Application.Features.Readings;
using EnergyMetering.Application.Features.Reconciliation;
using EnergyMetering.Domain.Entities;
using EnergyMetering.Domain.Enums;
using EnergyMetering.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace EnergyMetering.IntegrationTests.Workflows;

public sealed class BillingReconciliationWorkflowTests : IClassFixture<TestWebApplicationFactory>
{
    private const string BasePath = "/api/v1/energy_conversion";
    private static readonly DateTimeOffset PeriodStart = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset PeriodEnd = PeriodStart.AddDays(1);
    private static readonly DateTimeOffset DueDate = PeriodEnd.AddDays(14);

    private readonly TestWebApplicationFactory _factory;

    public BillingReconciliationWorkflowTests(TestWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task IngestThenBillThenReconcile_ProducesPaidInvoice()
    {
        const string meterId = "mtr_workflow_it";
        const string tariffId = "tar_workflow_it";

        _factory.Seed(db =>
        {
            var tariff = new Tariff(tariffId, "org_1", "WORKFLOW_TOU", "Workflow TOU", "EGP", PeriodStart, null);
            tariff.TimeBands.Add(new TariffTimeBand(
                "band_workflow", tariffId, TimeBandType.Peak, TimeSpan.Zero, TimeSpan.FromHours(24), 1m));
            tariff.Tiers.Add(new TariffTier("tier_workflow", tariffId, 1, null, 1m));
            db.Add(tariff);
            db.Add(new Meter(
                meterId, "org_1", "EM-WORKFLOW-001", MeterType.SmartSinglePhase,
                6, 999_999m, "cust_it", PeriodStart.AddDays(-30), tariffId));
        });

        using var client = ApiTestClient.Create(_factory);
        var runId = Guid.NewGuid().ToString("N");

        var ingestResult = await ApiTestClient.ReadSuccessAsync<IngestReadingsBatchResult>(
            await ApiTestClient.PostAsync(
                client,
                $"{BasePath}/ingest-readings-batch",
                new IngestReadingsBatchRequest("batch_it_" + runId, new[]
                {
                    new ReadingInputDto(meterId, PeriodStart.AddHours(1), 100m, ReadingType.CumulativeKwh, TimeBandType.Peak),
                    new ReadingInputDto(meterId, PeriodStart.AddHours(2), 150m, ReadingType.CumulativeKwh, TimeBandType.Peak)
                }),
                "ingest-it-" + runId));

        ingestResult.AcceptedCount.Should().Be(2);
        ingestResult.IngestedReadings.Last().CalculatedDeltaKwh.Should().Be(50m);

        var billingResult = await ApiTestClient.ReadSuccessAsync<BillingRunDto>(
            await ApiTestClient.PostAsync(
                client,
                $"{BasePath}/run-billing-job",
                new RunBillingJobRequest(PeriodStart, PeriodEnd, "org_1", DueDate),
                "billing-it-" + runId));

        billingResult.Status.Should().Be("COMPLETED");
        billingResult.InvoicesGenerated.Should().Be(1);

        var invoice = _factory.Query(db => db.Invoices
            .Where(x => x.MeterId == meterId)
            .Select(x => new { x.Id, x.InvoiceNumber, x.TotalAmount, x.PaidAmount, x.Status })
            .Single());
        invoice.TotalAmount.Should().Be(57m); // 50 kWh * 1 EGP + 14% tax
        invoice.PaidAmount.Should().Be(0m);

        var reconciliationResult = await ApiTestClient.ReadSuccessAsync<ImportBankStatementResult>(
            await ApiTestClient.PostAsync(
                client,
                $"{BasePath}/import-bank-statement-for-reconciliation",
                new ImportBankStatementRequest("stmt_it_" + runId, "Test Bank", new[]
                {
                    new BankTransactionInputDto(
                        "TXN-" + runId,
                        DueDate.AddDays(-1),
                        invoice.TotalAmount,
                        $"Payment {invoice.InvoiceNumber} Cust:cust_it",
                        "EGP")
                }),
                "reconcile-it-" + runId));

        reconciliationResult.AutoMatchedCount.Should().Be(1);
        reconciliationResult.UnmatchedCount.Should().Be(0);

        var settled = _factory.Query(db => new
        {
            InvoicePaidAmount = db.Invoices.Single(x => x.Id == invoice.Id).PaidAmount,
            InvoiceStatus = db.Invoices.Single(x => x.Id == invoice.Id).Status,
            Reconciliations = db.PaymentReconciliations.Count(x => x.InvoiceId == invoice.Id),
            TransactionStatus = db.BankTransactions.Single().Status
        });
        settled.InvoicePaidAmount.Should().Be(invoice.TotalAmount);
        settled.InvoiceStatus.Should().Be(InvoiceStatus.Paid);
        settled.Reconciliations.Should().Be(1);
        settled.TransactionStatus.Should().Be(ReconciliationStatus.AutoMatched);
    }
}
