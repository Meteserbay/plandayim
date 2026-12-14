using Plandayim.Domain.Businesses;

namespace Plandayim.Application.Businesses;

public interface IBusinessService
{
    Task<IReadOnlyList<BusinessListItemDto>> SearchAsync(
        BusinessSearchRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Yayındaki en son eklenen firmalar, yeniden eskiye.</summary>
    Task<IReadOnlyList<BusinessListItemDto>> GetLatestAsync(
        int count,
        CancellationToken cancellationToken = default);

    Task<BusinessDetailDto?> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Etkileşimi kaydeder ve firmanın güncel görüntülenme sayısını döner.
    /// Ziyaretçi işletmenin sahibiyse ya da aynı ziyaretçi bu etkileşimi
    /// bugün zaten yaptıysa kaydetmez; sayılar şişmemeli.
    /// </summary>
    Task<int> RecordInteractionAsync(
    long businessId,
    BusinessInteractionType type,
    long? viewerUserId,
    string? visitorHash,
    CancellationToken cancellationToken = default);
}