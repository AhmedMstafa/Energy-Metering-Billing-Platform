using System.Security.Cryptography;
using System.Text;
using EnergyMetering.Domain.Common;
using EnergyMetering.Domain.Exceptions;

namespace EnergyMetering.Domain.Entities;

public sealed class WebhookSubscription : BaseEntity, IAggregateRoot
{
    public WebhookSubscription()
    {
    }

    public WebhookSubscription(
        string id,
        string organizationId,
        string targetUrl,
        IEnumerable<string> events,
        string secretKey)
        : base(id)
    {
        if (!Uri.TryCreate(targetUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new DomainValidationException("Webhook target URL must be an absolute HTTP(S) URL.");
        }

        if (string.IsNullOrWhiteSpace(secretKey))
        {
            throw new DomainValidationException("Webhook secret key is required.");
        }

        OrganizationId = organizationId;
        TargetUrl = targetUrl;
        EventsJson = System.Text.Json.JsonSerializer.Serialize(events.Distinct().ToList());
        SecretHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secretKey)));
        Status = "Active";
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public string OrganizationId { get; set; } = default!;
    public string TargetUrl { get; set; } = default!;
    public string EventsJson { get; set; } = "[]";
    public string SecretHash { get; set; } = default!;
    public string Status { get; set; } = "Active";
}
