using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Plandayim.Application.Accounts;
using Plandayim.Application.Common;
using Plandayim.Domain.Users;
using Plandayim.Infrastructure.Email;
using Plandayim.Infrastructure.Persistence;

namespace Plandayim.Infrastructure.Accounts;

public sealed class AccountService : IAccountService
{
    private static readonly TimeSpan VerifyEmailLifetime = TimeSpan.FromHours(48);
    private static readonly TimeSpan ChangeEmailLifetime = TimeSpan.FromHours(24);
    private static readonly TimeSpan ResetPasswordLifetime = TimeSpan.FromHours(1);

    private const string InvalidLinkMessage =
        "Bu link geçersiz ya da süresi dolmuş. Yeni bir link iste.";

    private readonly PlandayimDbContext _dbContext;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IEmailAddressValidator _emailValidator;
    private readonly IEmailSender _emailSender;
    private readonly EmailOptions _emailOptions;

    public AccountService(
        PlandayimDbContext dbContext,
        IPasswordHasher<User> passwordHasher,
        IEmailAddressValidator emailValidator,
        IEmailSender emailSender,
        EmailOptions emailOptions)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _emailValidator = emailValidator;
        _emailSender = emailSender;
        _emailOptions = emailOptions;
    }

    public async Task<AccountDto> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = await _emailValidator.ValidateAsync(request.Email, cancellationToken);

        await EnsureEmailFreeAsync(email, null, cancellationToken);

        var user = new User(request.FullName.Trim(), email);

        user.SetPasswordHash(
            _passwordHasher.HashPassword(user, request.Password));
        user.RecordLogin();

        _dbContext.Users.Add(user);

        await _dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            await SendTokenEmailAsync(user, UserTokenPurpose.VerifyEmail, user.Email, cancellationToken);
        }
        catch (RequestValidationException)
        {
            // Hesap açıldı; kullanıcı panelden linki yeniden isteyebilir.
        }

        return (await GetAsync(user.Id, cancellationToken))!;
    }

    public async Task<AccountDto?> ValidateCredentialsAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = User.NormalizeEmail(request.Email);

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

        if (user is null || !VerifyPassword(user, request.Password))
        {
            return null;
        }

        user.RecordLogin();

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetAsync(user.Id, cancellationToken);
    }

    public async Task<AccountDto?> GetAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new { x.Id, x.FullName, x.Email, x.EmailVerifiedAtUtc })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return null;
        }

        var businesses = await _dbContext.Businesses
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .OrderBy(x => x.Name)
            .Select(x => new OwnedBusinessDto(x.Id, x.Name, x.Slug))
            .ToListAsync(cancellationToken);

        return new AccountDto(user.Id, user.FullName, user.Email, businesses)
        {
            EmailVerified = user.EmailVerifiedAtUtc.HasValue,
            EmailVerificationRequired = _emailSender.IsEnabled
        };
    }

    public async Task<AccountDto> UpdateProfileAsync(
        long userId,
        UpdateAccountProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId, cancellationToken);

        user.UpdateFullName(request.FullName);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return (await GetAsync(userId, cancellationToken))!;
    }

    public async Task<ChangeEmailResult> ChangeEmailAsync(
        long userId,
        ChangeEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId, cancellationToken);

        if (!VerifyPassword(user, request.CurrentPassword))
        {
            throw new RequestValidationException("Mevcut şifren hatalı.");
        }

        var email = await _emailValidator.ValidateAsync(request.NewEmail, cancellationToken);

        if (email == user.Email)
        {
            throw new RequestValidationException("Bu zaten hesabının e-posta adresi.");
        }

        await EnsureEmailFreeAsync(email, userId, cancellationToken);

        // Gönderim açıksa adres, yeni adrese giden link tıklanınca değişir;
        // böylece kimse ulaşamadığı bir adresi hesabına yazamaz.
        if (_emailSender.IsEnabled)
        {
            await SendTokenEmailAsync(user, UserTokenPurpose.ChangeEmail, email, cancellationToken);

            return new ChangeEmailResult(true, (await GetAsync(userId, cancellationToken))!);
        }

        user.ChangeEmail(email, verified: false);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ChangeEmailResult(false, (await GetAsync(userId, cancellationToken))!);
    }

    public async Task ChangePasswordAsync(
        long userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId, cancellationToken);

        if (!VerifyPassword(user, request.CurrentPassword))
        {
            throw new RequestValidationException("Mevcut şifren hatalı.");
        }

        user.SetPasswordHash(_passwordHasher.HashPassword(user, request.NewPassword));

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SendVerificationEmailAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId, cancellationToken);

        if (user.IsEmailVerified)
        {
            throw new RequestValidationException("E-posta adresin zaten doğrulanmış.");
        }

        if (!_emailSender.IsEnabled)
        {
            throw new RequestValidationException("E-posta gönderimi şu anda kapalı.");
        }

        await SendTokenEmailAsync(user, UserTokenPurpose.VerifyEmail, user.Email, cancellationToken);
    }

    public async Task<AccountDto> ConfirmEmailAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        var userToken = await FindUsableTokenAsync(
            token,
            [UserTokenPurpose.VerifyEmail, UserTokenPurpose.ChangeEmail],
            cancellationToken);

        var user = await GetUserAsync(userToken.UserId, cancellationToken);

        if (userToken.Purpose == UserTokenPurpose.ChangeEmail)
        {
            await EnsureEmailFreeAsync(userToken.Email, user.Id, cancellationToken);
            user.ChangeEmail(userToken.Email, verified: true);
        }
        else if (userToken.Email == user.Email)
        {
            user.MarkEmailVerified();
        }
        else
        {
            // Link gönderildikten sonra e-posta değiştirilmiş.
            throw new RequestValidationException(InvalidLinkMessage);
        }

        userToken.MarkUsed();

        await _dbContext.SaveChangesAsync(cancellationToken);

        return (await GetAsync(user.Id, cancellationToken))!;
    }

    public async Task RequestPasswordResetAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalized = User.NormalizeEmail(email);

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(x => x.Email == normalized, cancellationToken);

        if (user is null || !_emailSender.IsEnabled)
        {
            return;
        }

        // Aynı adrese kısa sürede çok fazla e-posta gitmesini engeller.
        var recentCount = await _dbContext.UserTokens
            .CountAsync(
                x => x.UserId == user.Id &&
                     x.Purpose == UserTokenPurpose.ResetPassword &&
                     x.CreatedAtUtc > DateTime.UtcNow.AddHours(-1),
                cancellationToken);

        if (recentCount >= 3)
        {
            return;
        }

        await SendTokenEmailAsync(user, UserTokenPurpose.ResetPassword, user.Email, cancellationToken);
    }

    public async Task<AccountDto> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var userToken = await FindUsableTokenAsync(
            request.Token,
            [UserTokenPurpose.ResetPassword],
            cancellationToken);

        var user = await GetUserAsync(userToken.UserId, cancellationToken);

        if (userToken.Email != user.Email)
        {
            throw new RequestValidationException(InvalidLinkMessage);
        }

        user.SetPasswordHash(_passwordHasher.HashPassword(user, request.NewPassword));

        // Linke tıklayabildiyse e-posta adresine erişimi var demektir.
        user.MarkEmailVerified();
        user.RecordLogin();
        userToken.MarkUsed();

        await _dbContext.SaveChangesAsync(cancellationToken);

        return (await GetAsync(user.Id, cancellationToken))!;
    }

    private async Task SendTokenEmailAsync(
        User user,
        UserTokenPurpose purpose,
        string email,
        CancellationToken cancellationToken)
    {
        if (!_emailSender.IsEnabled)
        {
            return;
        }

        // Aynı amaçla gönderilmiş eski linkler geçersiz olur.
        var previous = await _dbContext.UserTokens
            .Where(x => x.UserId == user.Id && x.Purpose == purpose && x.UsedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in previous)
        {
            token.MarkUsed();
        }

        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        var lifetime = purpose switch
        {
            UserTokenPurpose.VerifyEmail => VerifyEmailLifetime,
            UserTokenPurpose.ChangeEmail => ChangeEmailLifetime,
            _ => ResetPasswordLifetime
        };

        _dbContext.UserTokens.Add(
            new UserToken(user.Id, purpose, HashToken(rawToken), email, lifetime));

        await _dbContext.SaveChangesAsync(cancellationToken);

        var siteUrl = _emailOptions.SiteUrl.TrimEnd('/');

        var message = purpose switch
        {
            UserTokenPurpose.VerifyEmail => EmailTemplates.VerifyEmail(
                email, user.FullName, $"{siteUrl}/hesap/dogrula?anahtar={rawToken}"),
            UserTokenPurpose.ChangeEmail => EmailTemplates.ChangeEmail(
                email, user.FullName, $"{siteUrl}/hesap/dogrula?anahtar={rawToken}"),
            _ => EmailTemplates.ResetPassword(
                email, user.FullName, $"{siteUrl}/hesap/sifre-yenile?anahtar={rawToken}")
        };

        await _emailSender.SendAsync(message, cancellationToken);
    }

    private async Task<UserToken> FindUsableTokenAsync(
        string rawToken,
        UserTokenPurpose[] purposes,
        CancellationToken cancellationToken)
    {
        var hash = HashToken(rawToken.Trim());

        var token = await _dbContext.UserTokens
            .FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);

        if (token is null ||
            !purposes.Contains(token.Purpose) ||
            !token.IsUsable(DateTime.UtcNow))
        {
            throw new RequestValidationException(InvalidLinkMessage);
        }

        return token;
    }

    private async Task EnsureEmailFreeAsync(
        string email,
        long? exceptUserId,
        CancellationToken cancellationToken)
    {
        var taken = await _dbContext.Users
            .AnyAsync(x => x.Email == email && x.Id != exceptUserId, cancellationToken);

        if (taken)
        {
            throw new RequestValidationException(
                exceptUserId is null
                    ? "Bu e-posta ile zaten bir hesap var. Giriş yapmayı dene."
                    : "Bu e-posta başka bir hesapta kullanılıyor.");
        }
    }

    private async Task<User> GetUserAsync(long userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Users
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");
    }

    private bool VerifyPassword(User user, string password)
    {
        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

        if (result == PasswordVerificationResult.Failed)
        {
            return false;
        }

        // Hash algoritması güncellendiyse şifre yeni formatta yeniden saklanır.
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.SetPasswordHash(_passwordHasher.HashPassword(user, password));
        }

        return true;
    }

    private static string HashToken(string rawToken)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
    }
}
