namespace Plandayim.Application.Common;

public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string TextBody);

public interface IEmailSender
{
    /// <summary>
    /// Gerçekten e-posta gönderilebiliyorsa true. Kapalıyken e-posta
    /// doğrulaması zorunlu tutulmaz; mesajlar sadece log'a yazılır.
    /// </summary>
    bool IsEnabled { get; }

    Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default);
}
