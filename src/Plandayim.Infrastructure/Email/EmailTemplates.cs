using System.Net;
using Plandayim.Application.Common;

namespace Plandayim.Infrastructure.Email;

public static class EmailTemplates
{
    public static EmailMessage VerifyEmail(string to, string fullName, string link) =>
        Build(
            to,
            "E-posta adresini doğrula",
            fullName,
            "Plandayım hesabını oluşturduğun için teşekkürler. E-posta adresini doğrulamak için aşağıdaki butona tıkla.",
            "E-postamı doğrula",
            link,
            "Link 48 saat geçerlidir. Bu hesabı sen açmadıysan bu e-postayı yok sayabilirsin.");

    public static EmailMessage ChangeEmail(string to, string fullName, string link) =>
        Build(
            to,
            "Yeni e-posta adresini onayla",
            fullName,
            "Plandayım hesabının giriş e-postasını bu adresle değiştirmek istedin. Onaylamak için aşağıdaki butona tıkla.",
            "Yeni adresi onayla",
            link,
            "Link 24 saat geçerlidir. Bu isteği sen yapmadıysan bu e-postayı yok sayabilirsin; hesabın değişmez.");

    public static EmailMessage ResetPassword(string to, string fullName, string link) =>
        Build(
            to,
            "Şifreni yenile",
            fullName,
            "Plandayım hesabın için şifre yenileme isteği aldık. Yeni şifre belirlemek için aşağıdaki butona tıkla.",
            "Şifremi yenile",
            link,
            "Link 1 saat geçerlidir. Bu isteği sen yapmadıysan bu e-postayı yok sayabilirsin; şifren değişmez.");

    private static EmailMessage Build(
        string to,
        string subject,
        string fullName,
        string intro,
        string buttonText,
        string link,
        string footer)
    {
        var name = WebUtility.HtmlEncode(fullName);
        var href = WebUtility.HtmlEncode(link);

        var html = $"""
            <!DOCTYPE html>
            <html lang="tr">
            <body style="margin:0;padding:24px;background:#f5f5f7;font-family:Arial,Helvetica,sans-serif;color:#1d1d1f">
              <div style="max-width:520px;margin:0 auto;background:#ffffff;border-radius:12px;padding:32px">
                <p style="font-size:20px;font-weight:bold;margin:0 0 24px;color:#4f46e5">Plandayım</p>
                <p style="font-size:16px;margin:0 0 12px">Merhaba {name},</p>
                <p style="font-size:15px;line-height:1.5;margin:0 0 24px">{intro}</p>
                <p style="margin:0 0 24px">
                  <a href="{href}" style="display:inline-block;background:#4f46e5;color:#ffffff;text-decoration:none;padding:12px 24px;border-radius:8px;font-weight:bold">{buttonText}</a>
                </p>
                <p style="font-size:13px;color:#6e6e73;line-height:1.5;margin:0 0 8px">Buton çalışmazsa bu adresi tarayıcına yapıştır:<br><a href="{href}" style="color:#4f46e5;word-break:break-all">{href}</a></p>
                <p style="font-size:13px;color:#6e6e73;line-height:1.5;margin:16px 0 0">{footer}</p>
              </div>
            </body>
            </html>
            """;

        var text = $"Merhaba {fullName},\n\n{intro}\n\n{link}\n\n{footer}\n\nPlandayım";

        return new EmailMessage(to, subject, html, text);
    }
}
