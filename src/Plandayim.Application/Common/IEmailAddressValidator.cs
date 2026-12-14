namespace Plandayim.Application.Common;

/// <summary>
/// E-posta adresinin biçimini ve alan adının gerçekten e-posta alıp
/// alamadığını kontrol eder. Geçersizse <see cref="RequestValidationException"/>
/// fırlatır; geçerliyse adresi küçük harfli ve boşluksuz döner.
/// </summary>
public interface IEmailAddressValidator
{
    Task<string> ValidateAsync(
        string? email,
        CancellationToken cancellationToken = default);
}
