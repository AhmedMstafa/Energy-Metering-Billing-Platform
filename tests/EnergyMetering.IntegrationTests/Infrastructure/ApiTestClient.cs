using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EnergyMetering.Application.Common.Models;

namespace EnergyMetering.IntegrationTests.Infrastructure;

/// <summary>
/// Serializes documented envelopes and attaches the mandatory mutating-request headers.
/// </summary>
public static class ApiTestClient
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static HttpClient Create(TestWebApplicationFactory factory, string organizationId = "org_1")
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Dev-User", "user_it");
        client.DefaultRequestHeaders.Add("X-Dev-Organization", organizationId);
        return client;
    }

    public static StringContent Json<T>(T value) =>
        new(JsonSerializer.Serialize(value, JsonOptions), Encoding.UTF8, "application/json");

    public static Task<HttpResponseMessage> PostAsync<TData>(
        HttpClient client,
        string path,
        TData data,
        string idempotencyKey,
        string organizationId = "org_1",
        string requesterId = "user_it") =>
        PostEnvelopeAsync(
            client,
            path,
            new ApiEnvelope<TData>(organizationId, requesterId, DateTimeOffset.UtcNow, data),
            idempotencyKey);

    public static Task<HttpResponseMessage> PostEnvelopeAsync<TData>(
        HttpClient client,
        string path,
        ApiEnvelope<TData> envelope,
        string idempotencyKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = Json(envelope) };
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        return client.SendAsync(request);
    }

    public static async Task<T> ReadSuccessAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonOptions);
        return envelope!.Details;
    }
}
