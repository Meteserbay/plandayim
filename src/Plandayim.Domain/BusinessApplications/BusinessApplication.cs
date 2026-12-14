using Plandayim.Domain.Common;

namespace Plandayim.Domain.BusinessApplications;

public class BusinessApplication : BaseEntity
{
    private BusinessApplication()
    {
    }

    public BusinessApplication(
        string businessName,
        string contactName,
        string phoneNumber,
        string email,
        BusinessApplicationType type,
        long? businessId = null,
        string? message = null,
        long? applicantUserId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(businessName);
        ArgumentException.ThrowIfNullOrWhiteSpace(contactName);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        if (type == BusinessApplicationType.ClaimBusiness &&
            !businessId.HasValue)
        {
            throw new ArgumentException(
                "Claim business applications require a BusinessId.");
        }

        BusinessName = businessName;
        ContactName = contactName;
        PhoneNumber = phoneNumber;
        Email = email;
        Type = type;
        BusinessId = businessId;
        Message = message;
        ApplicantUserId = applicantUserId;

        Status = BusinessApplicationStatus.Pending;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public long? BusinessId { get; private set; }

    // Başvuruyu gönderen hesap. Onaylanınca firma bu hesaba bağlanır.
    // Hesap sistemi öncesi gönderilen başvurularda boştur.
    public long? ApplicantUserId { get; private set; }

    public string BusinessName { get; private set; } = null!;

    public string ContactName { get; private set; } = null!;

    public string PhoneNumber { get; private set; } = null!;

    public string Email { get; private set; } = null!;

    public string? Message { get; private set; }

    public BusinessApplicationType Type { get; private set; }

    public BusinessApplicationStatus Status { get; private set; }

    // "İşletme ekle" başvurusunda başvuranın seçtiği konum, kategori ve
    // hizmet bölgeleri. Onayda firma bu bilgilerle oluşturulur. Bu alanlar
    // eklenmeden önce gönderilen başvurularda boştur; onları admin doldurur.
    public long? CityId { get; private set; }

    public long? DistrictId { get; private set; }

    public List<long> CategoryIds { get; private set; } = [];

    public long? PrimaryCategoryId { get; private set; }

    public List<long> ServiceAreaDistrictIds { get; private set; } = [];

    public string? Address { get; private set; }

    public bool HasBusinessDetails => CityId.HasValue && DistrictId.HasValue;

    public void SetBusinessDetails(
        long cityId,
        long districtId,
        IEnumerable<long> categoryIds,
        long primaryCategoryId,
        IEnumerable<long> serviceAreaDistrictIds,
        string? address)
    {
        if (Type != BusinessApplicationType.AddBusiness)
        {
            throw new InvalidOperationException(
                "Only add business applications carry business details.");
        }

        CityId = cityId;
        DistrictId = districtId;
        CategoryIds = categoryIds.ToList();
        PrimaryCategoryId = primaryCategoryId;
        ServiceAreaDistrictIds = serviceAreaDistrictIds.ToList();
        Address = address;
    }

    public void Approve(long? createdBusinessId = null)
    {
        if (Status != BusinessApplicationStatus.Pending)
        {
            throw new InvalidOperationException(
                "Only pending applications can be approved.");
        }

        if (Type == BusinessApplicationType.AddBusiness)
        {
            if (!createdBusinessId.HasValue)
            {
                throw new ArgumentException(
                    "Approving an add business application requires the created BusinessId.");
            }

            BusinessId = createdBusinessId;
        }

        Status = BusinessApplicationStatus.Approved;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Reject()
    {
        if (Status != BusinessApplicationStatus.Pending)
        {
            throw new InvalidOperationException(
                "Only pending applications can be rejected.");
        }

        Status = BusinessApplicationStatus.Rejected;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}