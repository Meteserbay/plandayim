using System.Net.Mail;
using DnsClient;
using Microsoft.Extensions.Logging;
using Plandayim.Application.Common;

namespace Plandayim.Infrastructure.Common;

public sealed class EmailAddressValidator : IEmailAddressValidator
{
    // Geçici (tek kullanımlık) e-posta servisleri. Liste kısa tutuldu; en çok
    // kullanılanları kapsar.
    private static readonly HashSet<string> DisposableDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "mailinator.com", "guerrillamail.com", "guerrillamail.net", "sharklasers.com",
        "10minutemail.com", "10minutemail.net", "temp-mail.org", "tempmail.com",
        "tempmail.net", "tempmailo.com", "yopmail.com", "yopmail.net", "trashmail.com",
        "getnada.com", "nada.email", "dispostable.com", "maildrop.cc", "mailnesia.com",
        "throwawaymail.com", "fakeinbox.com", "mohmal.com", "emailondeck.com",
        "mintemail.com", "spamgourmet.com", "burnermail.io", "moakt.com",
        "tempail.com", "tmpmail.org", "tmpmail.net", "mail.tm", "inboxkitten.com"
    };

    private readonly ILookupClient _dns;
    private readonly ILogger<EmailAddressValidator> _logger;

    public EmailAddressValidator(
        ILookupClient dns,
        ILogger<EmailAddressValidator> logger)
    {
        _dns = dns;
        _logger = logger;
    }

    public async Task<string> ValidateAsync(
        string? email,
        CancellationToken cancellationToken = default)
    {
        var invalid = new RequestValidationException("Geçerli bir e-posta adresi girin.");

        if (string.IsNullOrWhiteSpace(email))
        {
            throw invalid;
        }

        var normalized = email.Trim().ToLowerInvariant();

        if (normalized.Length > 254 ||
            !MailAddress.TryCreate(normalized, out var address) ||
            address.Address != normalized)
        {
            throw invalid;
        }

        var domain = address.Host;

        if (!domain.Contains('.') ||
            domain.StartsWith('.') ||
            domain.EndsWith('.') ||
            domain.Split('.')[^1].Length < 2)
        {
            throw invalid;
        }

        if (DisposableDomains.Contains(domain))
        {
            throw new RequestValidationException(
                "Geçici e-posta adresleri kabul edilmiyor. Kendi e-posta adresini kullan.");
        }

        if (!await CanReceiveMailAsync(domain, cancellationToken))
        {
            throw new RequestValidationException(
                $"\"{domain}\" alan adı e-posta almıyor. Adresi kontrol et.");
        }

        return normalized;
    }

    // Alan adında MX kaydı (ya da MX yoksa A kaydı) varsa e-posta alabilir.
    // DNS'e ulaşılamazsa kullanıcıyı engellememek için geçerli sayılır.
    private async Task<bool> CanReceiveMailAsync(
        string domain,
        CancellationToken cancellationToken)
    {
        try
        {
            var mx = await _dns.QueryAsync(domain, QueryType.MX, cancellationToken: cancellationToken);

            if (mx.Header.ResponseCode == DnsHeaderResponseCode.NotExistentDomain)
            {
                return false;
            }

            if (mx.HasError)
            {
                _logger.LogWarning("MX sorgusu başarısız: {Domain} {Error}", domain, mx.ErrorMessage);
                return true;
            }

            if (mx.Answers.MxRecords().Any(x => x.Exchange.Value != "."))
            {
                return true;
            }

            var a = await _dns.QueryAsync(domain, QueryType.A, cancellationToken: cancellationToken);

            return a.HasError || a.Answers.ARecords().Any();
        }
        catch (DnsResponseException exception)
        {
            _logger.LogWarning(exception, "DNS'e ulaşılamadı: {Domain}", domain);
            return true;
        }
    }
}
