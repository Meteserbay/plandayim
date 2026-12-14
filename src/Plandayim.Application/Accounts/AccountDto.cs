namespace Plandayim.Application.Accounts;

public sealed record AccountDto(
    long Id,
    string FullName,
    string Email,
    IReadOnlyList<OwnedBusinessDto> Businesses)
{
    public bool EmailVerified { get; init; }

    /// <summary>
    /// E-posta gönderimi açıksa true: doğrulanmamış hesaplar başvuru yapamaz.
    /// </summary>
    public bool EmailVerificationRequired { get; init; }
}

public sealed record OwnedBusinessDto(
    long Id,
    string Name,
    string Slug);
