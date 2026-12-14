using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.Logging;
using Plandayim.Application.Common;

namespace Plandayim.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>resend.com API anahtarı. Boşsa e-posta gönderilmez.</summary>
    public string? ResendApiKey { get; set; }

    /// <summary>Gönderen adres; alan adı Resend'de doğrulanmış olmalı.</summary>
    public string From { get; set; } = "Plandayım <bildirim@plandayim.com.tr>";

    /// <summary>E-postadaki linklerin başına eklenen site adresi.</summary>
    public string SiteUrl { get; set; } = "https://plandayim.com.tr";

    /// <summary>
    /// Sadece geliştirme için: dolu ise e-postalar bu klasöre .html olarak
    /// yazılır ve gönderim açık sayılır.
    /// </summary>
    public string? DevPickupDirectory { get; set; }
}

/// <summary>Resend (resend.com) üzerinden gönderir. Ücretsiz paket günde 100 e-posta.</summary>
public sealed class ResendEmailSender : IEmailSender
{
    private readonly HttpClient _httpClient;
    private readonly EmailOptions _options;
    private readonly ILogger<ResendEmailSender> _logger;

    public ResendEmailSender(
        HttpClient httpClient,
        EmailOptions options,
        ILogger<ResendEmailSender> logger)
    {
        _httpClient = httpClient;
        _options = options;
        _logger = logger;
    }

    public bool IsEnabled => true;

    public async Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails")
        {
            Content = JsonContent.Create(new
            {
                from = _options.From,
                to = new[] { message.To },
                subject = message.Subject,
                html = message.HtmlBody,
                text = message.TextBody
            })
        };

        request.Headers.Authorization = new("Bearer", _options.ResendApiKey);

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "E-posta gönderilemedi ({Status}): {Body}",
                (int)response.StatusCode,
                body);

            throw new RequestValidationException(
                "E-posta şu anda gönderilemedi. Biraz sonra tekrar dene.");
        }
    }
}

/// <summary>Geliştirmede e-postaları klasöre yazar.</summary>
public sealed class PickupDirectoryEmailSender : IEmailSender
{
    private readonly string _directory;

    public PickupDirectoryEmailSender(EmailOptions options)
    {
        _directory = options.DevPickupDirectory!;
        Directory.CreateDirectory(_directory);
    }

    public bool IsEnabled => true;

    public Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        var fileName = $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.html";
        var content = $"<!-- To: {message.To} | Subject: {message.Subject} -->\n{message.HtmlBody}";

        return File.WriteAllTextAsync(
            Path.Combine(_directory, fileName),
            content,
            Encoding.UTF8,
            cancellationToken);
    }
}

/// <summary>
/// Anahtar girilmemişken kullanılır: e-posta gönderilmez, doğrulama
/// zorunlu tutulmaz. Linkler log'a yazılmaz (hesap ele geçirmeye açık olur).
/// </summary>
public sealed class DisabledEmailSender : IEmailSender
{
    private readonly ILogger<DisabledEmailSender> _logger;

    public DisabledEmailSender(ILogger<DisabledEmailSender> logger)
    {
        _logger = logger;
    }

    public bool IsEnabled => false;

    public Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        _logger.LogWarning(
            "E-posta gönderimi kapalı (Email:ResendApiKey yok); \"{Subject}\" gönderilmedi.",
            message.Subject);

        return Task.CompletedTask;
    }
}
