using Plandayim.Domain.Common;

namespace Plandayim.Domain.Users;

public class User : BaseEntity
{
    private User()
    {
    }

    public User(string fullName, string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        FullName = fullName;
        Email = NormalizeEmail(email);
        CreatedAtUtc = DateTime.UtcNow;
    }

    public string FullName { get; private set; } = null!;

    public string Email { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public DateTime? LastLoginAtUtc { get; private set; }

    /// <summary>E-posta adresine gönderilen link tıklandığında dolar.</summary>
    public DateTime? EmailVerifiedAtUtc { get; private set; }

    public bool IsEmailVerified => EmailVerifiedAtUtc.HasValue;

    public static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    public void SetPasswordHash(string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        PasswordHash = passwordHash;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void UpdateFullName(string fullName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        FullName = fullName.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Giriş e-postasını değiştirir. Yeni adres doğrulanmış olarak
    /// (linkten gelinmişse) ya da doğrulanmamış olarak kaydedilir.
    /// </summary>
    public void ChangeEmail(string email, bool verified)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        Email = NormalizeEmail(email);
        EmailVerifiedAtUtc = verified ? DateTime.UtcNow : null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void MarkEmailVerified()
    {
        EmailVerifiedAtUtc ??= DateTime.UtcNow;
    }

    public void RecordLogin()
    {
        LastLoginAtUtc = DateTime.UtcNow;
    }
}
