using Plandayim.Domain.Common;

namespace Plandayim.Domain.Businesses;

public class BusinessInteraction : BaseEntity
{
    private BusinessInteraction()
    {
    }

    public BusinessInteraction(
        long businessId,
        BusinessInteractionType type,
        string? visitorHash = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(businessId);

        BusinessId = businessId;
        Type = type;
        VisitorHash = visitorHash;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public long BusinessId { get; private set; }

    public BusinessInteractionType Type { get; private set; }

    /// <summary>
    /// Ziyaretçinin günlük, geri çevrilemez özeti (IP ve tarayıcıdan). Aynı
    /// kişinin aynı gün tekrar tekrar sayılmasını engellemek için kullanılır;
    /// IP adresinin kendisi saklanmaz.
    /// </summary>
    public string? VisitorHash { get; private set; }
}