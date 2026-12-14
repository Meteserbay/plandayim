namespace Plandayim.Application.Accounts;

public interface IAccountService
{
    Task<AccountDto> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// E-posta ve şifre doğruysa hesabı, değilse null döner.
    /// </summary>
    Task<AccountDto?> ValidateCredentialsAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<AccountDto?> GetAsync(
        long userId,
        CancellationToken cancellationToken = default);

    Task<AccountDto> UpdateProfileAsync(
        long userId,
        UpdateAccountProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<ChangeEmailResult> ChangeEmailAsync(
        long userId,
        ChangeEmailRequest request,
        CancellationToken cancellationToken = default);

    Task ChangePasswordAsync(
        long userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Doğrulama linkini (yeniden) gönderir.</summary>
    Task SendVerificationEmailAsync(
        long userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Doğrulama ya da e-posta değişikliği linkini uygular; hesabı döner.
    /// </summary>
    Task<AccountDto> ConfirmEmailAsync(
        string token,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Hesap varsa şifre yenileme linki gönderir. Hesabın varlığını
    /// belli etmemek için her durumda sessizce tamamlanır.
    /// </summary>
    Task RequestPasswordResetAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<AccountDto> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default);
}
