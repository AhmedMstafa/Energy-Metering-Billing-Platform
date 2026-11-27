using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnergyMetering.Application.Common.Models;
using EnergyMetering.Application.Features.Meters;
using EnergyMetering.Domain.Enums;
using EnergyMetering.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace EnergyMetering.IntegrationTests.Endpoints;

public sealed class MinimalApiEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    private const string BasePath = "/api/v1/energy_conversion";
    private static readonly DateTimeOffset FixedTimestamp = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly TestWebApplicationFactory _factory;

    public MinimalApiEndpointTests(TestWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Post_WithoutIdempotencyKey_Returns400ProblemDetails()
    {
        using var client = ApiTestClient.Create(_factory);

        var response = await client.PostAsync(
            $"{BasePath}/register-meter",
            ApiTestClient.Json(RegisterEnvelope($"EM-NOKEY-{Guid.NewGuid():N}")));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Title.Should().Be("Idempotency-Key required");
        problem.Extensions.Should().ContainKey("correlationId");
    }

    [Fact]
    public async Task Post_WithTenantMismatch_Returns403()
    {
        using var client = ApiTestClient.Create(_factory);
        var envelope = RegisterEnvelope($"EM-TENANT-{Guid.NewGuid():N}", "org_2");

        var response = await ApiTestClient.PostEnvelopeAsync(
            client, $"{BasePath}/register-meter", envelope, "tenant-mismatch-test");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Title.Should().Be("Tenant mismatch");
    }

    [Fact]
    public async Task Post_WithValidEnvelope_CreatesMeterAndReplaysSameIdempotencyKey()
    {
        using var client = ApiTestClient.Create(_factory);
        var serialNumber = $"EM-IT-{Guid.NewGuid():N}";
        const string idempotencyKey = "register-meter-it-replay";
        var envelope = RegisterEnvelope(serialNumber);

        var first = await ApiTestClient.PostEnvelopeAsync(
            client, $"{BasePath}/register-meter", envelope, idempotencyKey);
        var firstBody = await first.Content.ReadAsStringAsync();
        var second = await ApiTestClient.PostEnvelopeAsync(
            client, $"{BasePath}/register-meter", envelope, idempotencyKey);
        var secondBody = await second.Content.ReadAsStringAsync();

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        var details = await ApiTestClient.ReadSuccessAsync<RegisterMeterResult>(first);
        details.SerialNumber.Should().Be(serialNumber);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        second.Headers.GetValues("Idempotency-Replayed").Should().Contain("true");
        secondBody.Should().Be(firstBody);
        _factory.Query(db => db.Meters.Count(x => x.SerialNumber == serialNumber)).Should().Be(1);
    }

    [Fact]
    public async Task Post_WithReusedKeyAndDifferentPayload_Returns409()
    {
        using var client = ApiTestClient.Create(_factory);
        const string idempotencyKey = "register-meter-conflict-test";

        await ApiTestClient.PostAsync(
            client, $"{BasePath}/register-meter", RegisterRequest($"EM-CONFLICT-A-{Guid.NewGuid():N}"), idempotencyKey);
        var response = await ApiTestClient.PostAsync(
            client, $"{BasePath}/register-meter", RegisterRequest($"EM-CONFLICT-B-{Guid.NewGuid():N}"), idempotencyKey);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Title.Should().Be("Idempotency key reuse");
    }

    [Fact]
    public async Task Get_ScalarOpenApiAndLiveness_AreAvailable()
    {
        using var client = ApiTestClient.Create(_factory);

        var scalar = await client.GetAsync("/scalar/v1");
        var openApi = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var liveness = await client.GetAsync("/health/live");

        scalar.StatusCode.Should().Be(HttpStatusCode.OK);
        openApi.GetProperty("paths").EnumerateObject().Count().Should().Be(20);
        liveness.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static RegisterMeterRequest RegisterRequest(string serialNumber) => new(
        serialNumber,
        MeterType.SmartSinglePhase,
        6,
        999_999m,
        FixedTimestamp,
        "cust_it",
        "tar_residential_tou",
        null);

    private static ApiEnvelope<RegisterMeterRequest> RegisterEnvelope(
        string serialNumber,
        string organizationId = "org_1") =>
        new(organizationId, "user_it", FixedTimestamp, RegisterRequest(serialNumber));
}
