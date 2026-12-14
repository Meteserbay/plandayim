using Plandayim.Domain.BusinessApplications;

namespace Plandayim.Application.BusinessApplications;

public sealed record BusinessApplicationDto(
    long Id,
    BusinessApplicationType Type,
    BusinessApplicationStatus Status,
    long? BusinessId,
    string? BusinessSlug,
    string BusinessName,
    string ContactName,
    string PhoneNumber,
    string Email,
    string? Message,
    long? ApplicantUserId,
    string? ApplicantEmail,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc)
{
    // "İşletme ekle" başvurusunda başvuranın seçtikleri (adlarıyla).
    public string? CityName { get; init; }

    public string? DistrictName { get; init; }

    public string? Address { get; init; }

    // Ana kategori ilk sıradadır.
    public IReadOnlyList<string> CategoryNames { get; init; } = [];

    public IReadOnlyList<string> ServiceAreaNames { get; init; } = [];

    public bool HasBusinessDetails => CityName is not null;
}
