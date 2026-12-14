using System.Security.Cryptography;
using System.Text;

namespace Plandayim.Api.Analytics;

/// <summary>
/// Ziyaretçiyi istatistiklerde günde bir kez saymak için IP ve tarayıcı
/// bilgisinden geri çevrilemez bir özet üretir. Özet gizli bir anahtarla
/// alındığı ve her gün değiştiği için IP adresine geri dönülemez ve
/// ziyaretçi günler arasında izlenemez.
/// </summary>
public sealed class VisitorFingerprint
{
    private static readonly string[] BotMarkers =
    [
        "bot", "crawl", "spider", "slurp", "facebookexternalhit", "preview",
        "headless", "lighthouse", "curl", "wget", "python", "httpclient"
    ];

    private readonly byte[] _key;

    public VisitorFingerprint(IConfiguration configuration)
    {
        // Ayarda anahtar yoksa her açılışta yeni bir anahtar üretilir; bu
        // durumda yalnızca yeniden başlatma günü bazı ziyaretler iki kez sayılır.
        var configured = configuration["Analytics:VisitorKey"];

        _key = string.IsNullOrWhiteSpace(configured)
            ? RandomNumberGenerator.GetBytes(32)
            : Encoding.UTF8.GetBytes(configured);
    }

    public static bool IsBot(HttpContext httpContext)
    {
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();

        return string.IsNullOrWhiteSpace(userAgent) ||
               BotMarkers.Any(marker =>
                   userAgent.Contains(marker, StringComparison.OrdinalIgnoreCase));
    }

    public string Compute(HttpContext httpContext)
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();
        var day = DateTime.UtcNow.AddHours(3).ToString("yyyy-MM-dd");

        var hash = HMACSHA256.HashData(
            _key,
            Encoding.UTF8.GetBytes($"{day}|{ip}|{userAgent}"));

        return Convert.ToHexString(hash);
    }
}
