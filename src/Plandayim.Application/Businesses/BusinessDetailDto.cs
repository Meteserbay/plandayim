namespace Plandayim.Application.Businesses;

public sealed record BusinessDetailDto(
    long Id,
    string Name,
    string Slug,
    string? Description,
    string PhoneNumber,
    string? WhatsAppNumber,
    string? Email,
    string? WebsiteUrl,
    string? Address,
    string? LogoUrl,
    long CityId,
    string CityName,
    long DistrictId,
    string DistrictName,
    decimal? Latitude,
    decimal? Longitude,
    bool IsVerified,
    // Bir hesaba bağlı işletmelerde "profili sahiplen" bağlantısı gösterilmez.
    bool IsClaimed,
    int ProfileViewCount,
    IReadOnlyList<string> Categories,
    IReadOnlyList<string> ServiceAreas,
    IReadOnlyList<BusinessCampaignDto> Campaigns,
    IReadOnlyList<BusinessImageDto> Images);