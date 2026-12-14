using Plandayim.Domain.Common;

namespace Plandayim.Domain.Users;

public enum UserTokenPurpose
{
    VerifyEmail = 1,
    ResetPassword = 2,
    ChangeEmail = 3
}

/// <summary>
/// E-postayla gönderilen tek kullanımlık link. Linkteki ham anahtar
/// saklanmaz; yalnızca SHA-256 özeti tutulur.
/// </summary>
public class UserToken : BaseEntity
{
    private UserToken()
    {
    }

    public UserToken(
        long userId,
        UserTokenPurpose purpose,
        string tokenHash,
        string email,
        TimeSpan lifetime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        UserId = userId;
        Purpose = purpose;
        TokenHash = tokenHash;
        Email = User.NormalizeEmail(email);
        CreatedAtUtc = DateTime.UtcNow;
        ExpiresAtUtc = CreatedAtUtc.Add(lifetime);
    }

    public long UserId { get; private set; }

    public UserTokenPurpose Purpose { get; private set; }

    public string TokenHash { get; private set; } = null!;

    /// <summary>Linkin gönderildiği adres (e-posta değişikliğinde yeni adres).</summary>
    public string Email { get; private set; } = null!;

    public DateTime ExpiresAtUtc { get; private set; }

    public DateTime? UsedAtUtc { get; private set; }

    public bool IsUsable(DateTime nowUtc) => UsedAtUtc is null && ExpiresAtUtc > nowUtc;

    public void MarkUsed()
    {
        UsedAtUtc = DateTime.UtcNow;
    }
}
