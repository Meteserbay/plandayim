using Microsoft.EntityFrameworkCore;
using Plandayim.Application.BusinessApplications;
using Plandayim.Application.Common;
using Plandayim.Domain.BusinessApplications;
using Plandayim.Domain.Businesses;
using Plandayim.Infrastructure.Businesses;
using Plandayim.Infrastructure.Common;
using Plandayim.Infrastructure.Persistence;

namespace Plandayim.Infrastructure.BusinessApplications;

public sealed class BusinessApplicationService
    : IBusinessApplicationService
{
    private const int MaxListCount = 200;

    private readonly PlandayimDbContext _dbContext;
    private readonly IEmailAddressValidator _emailValidator;
    private readonly IEmailSender _emailSender;

    public BusinessApplicationService(
        PlandayimDbContext dbContext,
        IEmailAddressValidator emailValidator,
        IEmailSender emailSender)
    {
        _dbContext = dbContext;
        _emailValidator = emailValidator;
        _emailSender = emailSender;
    }

    public async Task<long> CreateAsync(
        CreateBusinessApplicationRequest request,
        long applicantUserId,
        CancellationToken cancellationToken = default)
    {
        // E-posta gönderimi açıksa yalnızca e-postasını doğrulamış hesaplar
        // başvurabilir; uydurma adreslerle başvuru yapılmasını engeller.
        if (_emailSender.IsEnabled)
        {
            var emailVerified = await _dbContext.Users
                .AnyAsync(
                    x => x.Id == applicantUserId && x.EmailVerifiedAtUtc != null,
                    cancellationToken);

            if (!emailVerified)
            {
                throw new RequestValidationException(
                    "Başvuru yapmadan önce e-posta adresini doğrulamalısın. Gelen kutunu kontrol et.");
            }
        }

        if (request.Type == BusinessApplicationType.ClaimBusiness)
        {
            if (!request.BusinessId.HasValue)
            {
                throw new ArgumentException(
                    "Claim business applications require a BusinessId.");
            }

            var business = await _dbContext.Businesses
                .AsNoTracking()
                .Where(x => x.Id == request.BusinessId && x.IsActive)
                .Select(x => new { x.OwnerUserId })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new KeyNotFoundException("Business not found.");

            if (business.OwnerUserId == applicantUserId)
            {
                throw new RequestValidationException(
                    "Bu işletme zaten senin hesabına bağlı.");
            }

            if (business.OwnerUserId.HasValue)
            {
                throw new RequestValidationException(
                    "Bu işletmenin zaten doğrulanmış bir sahibi var. Bir hata olduğunu düşünüyorsan bizimle iletişime geç.");
            }
        }

        var hasPendingDuplicate = await _dbContext.BusinessApplications
            .AsNoTracking()
            .AnyAsync(
                x => x.ApplicantUserId == applicantUserId &&
                     x.Status == BusinessApplicationStatus.Pending &&
                     x.Type == request.Type &&
                     (request.Type == BusinessApplicationType.ClaimBusiness
                         ? x.BusinessId == request.BusinessId
                         : x.BusinessName == request.BusinessName.Trim()),
                cancellationToken);

        if (hasPendingDuplicate)
        {
            throw new RequestValidationException(
                "Bu işletme için zaten bekleyen bir başvurun var.");
        }

        var businessId = request.Type == BusinessApplicationType.ClaimBusiness
            ? request.BusinessId
            : null;

        // Firmanın konumunu, kategorilerini ve hizmet bölgelerini başvuran
        // seçer; onayda firma bu bilgilerle oluşturulur.
        BusinessClassification? details = null;

        if (request.Type == BusinessApplicationType.AddBusiness)
        {
            details = await BusinessClassification.ValidateAsync(
                _dbContext,
                request.CityId,
                request.DistrictId,
                request.CategoryIds,
                request.PrimaryCategoryId,
                request.ServiceAreaDistrictIds,
                cancellationToken);
        }

        var application = new BusinessApplication(
            request.BusinessName.Trim(),
            request.ContactName.Trim(),
            PhoneNumber.Normalize(request.PhoneNumber),
            await _emailValidator.ValidateAsync(request.Email, cancellationToken),
            request.Type,
            businessId,
            string.IsNullOrWhiteSpace(request.Message)
                ? null
                : request.Message.Trim(),
            applicantUserId);

        if (details is not null)
        {
            application.SetBusinessDetails(
                details.CityId,
                details.DistrictId,
                details.CategoryIds,
                details.PrimaryCategoryId,
                details.ServiceAreaDistrictIds,
                NullIfEmpty(request.Address));
        }

        _dbContext.BusinessApplications.Add(application);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return application.Id;
    }

    public async Task<IReadOnlyList<BusinessApplicationDto>> ListForApplicantAsync(
        long applicantUserId,
        CancellationToken cancellationToken = default)
    {
        var applications = _dbContext.BusinessApplications
            .AsNoTracking()
            .Where(x => x.ApplicantUserId == applicantUserId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(MaxListCount);

        return await WithBusinessDetailsAsync(
            await ProjectToDto(applications).ToListAsync(cancellationToken),
            cancellationToken);
    }

    public async Task<IReadOnlyList<BusinessApplicationDto>> ListAsync(
        BusinessApplicationStatus? status,
        CancellationToken cancellationToken = default)
    {
        var applications = _dbContext.BusinessApplications.AsNoTracking();

        if (status.HasValue)
        {
            applications = applications.Where(x => x.Status == status.Value);
        }

        applications = applications
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(MaxListCount);

        return await WithBusinessDetailsAsync(
            await ProjectToDto(applications).ToListAsync(cancellationToken),
            cancellationToken);
    }

    public async Task<BusinessApplicationDto> ApproveAsync(
        long applicationId,
        ApproveBusinessApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        var application = await GetPendingAsync(
            applicationId,
            cancellationToken);

        if (application.Type == BusinessApplicationType.ClaimBusiness)
        {
            var claimedBusiness = await _dbContext.Businesses
                .FirstOrDefaultAsync(
                    x => x.Id == application.BusinessId,
                    cancellationToken)
                ?? throw new KeyNotFoundException("Business not found.");

            if (application.ApplicantUserId.HasValue)
            {
                if (claimedBusiness.OwnerUserId.HasValue &&
                    claimedBusiness.OwnerUserId != application.ApplicantUserId)
                {
                    throw new RequestValidationException(
                        "Bu işletmenin zaten başka bir sahibi var. Önce o sahipliği kaldırmak gerekir.");
                }

                claimedBusiness.AssignOwner(application.ApplicantUserId.Value);
            }

            application.Approve();

            await _dbContext.SaveChangesAsync(cancellationToken);

            return await GetDtoAsync(applicationId, cancellationToken);
        }

        // Başvuranın seçtikleri kullanılır. Bu alanlar eklenmeden önce
        // gönderilen başvurularda bilgileri onay sırasında admin girer.
        var useApplicationDetails = application.HasBusinessDetails;

        var input = useApplicationDetails
            ? await BusinessClassification.ValidateAsync(
                _dbContext,
                application.CityId,
                application.DistrictId,
                application.CategoryIds,
                application.PrimaryCategoryId,
                application.ServiceAreaDistrictIds,
                cancellationToken)
            : await BusinessClassification.ValidateAsync(
                _dbContext,
                request.CityId,
                request.DistrictId,
                request.CategoryIds,
                request.PrimaryCategoryId,
                request.ServiceAreaDistrictIds,
                cancellationToken);

        var description = useApplicationDetails
            ? application.Message
            : NullIfEmpty(request.Description);

        var address = useApplicationDetails
            ? application.Address
            : NullIfEmpty(request.Address);

        var slug = await SlugGenerator.GenerateUniqueBusinessSlugAsync(
            _dbContext,
            application.BusinessName,
            cancellationToken);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Başvurudaki telefon firma profilinde gösterilir; kişisel e-posta
        // ise profilde yayınlanmaz, admin isterse sonradan ekler.
        var business = new Business(
            application.BusinessName,
            slug,
            application.PhoneNumber,
            input.CityId,
            input.DistrictId);

        if (application.ApplicantUserId.HasValue)
        {
            business.AssignOwner(application.ApplicantUserId.Value);
        }

        business.UpdateDetails(
            application.BusinessName,
            slug,
            description);

        business.UpdateLocation(
            input.CityId,
            input.DistrictId,
            address,
            null,
            null);

        _dbContext.Businesses.Add(business);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await input.ApplyToAsync(_dbContext, business.Id, cancellationToken);

        application.Approve(business.Id);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return await GetDtoAsync(applicationId, cancellationToken);
    }

    public async Task<BusinessApplicationDto> RejectAsync(
        long applicationId,
        CancellationToken cancellationToken = default)
    {
        var application = await GetPendingAsync(
            applicationId,
            cancellationToken);

        application.Reject();

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetDtoAsync(applicationId, cancellationToken);
    }

    private async Task<BusinessApplication> GetPendingAsync(
        long applicationId,
        CancellationToken cancellationToken)
    {
        var application = await _dbContext.BusinessApplications
            .FirstOrDefaultAsync(x => x.Id == applicationId, cancellationToken)
            ?? throw new KeyNotFoundException("Business application not found.");

        if (application.Status != BusinessApplicationStatus.Pending)
        {
            throw new RequestValidationException(
                "Bu başvuru zaten sonuçlandırılmış.");
        }

        return application;
    }

    private async Task<BusinessApplicationDto> GetDtoAsync(
        long applicationId,
        CancellationToken cancellationToken)
    {
        var applications = _dbContext.BusinessApplications
            .AsNoTracking()
            .Where(x => x.Id == applicationId);

        var dto = await ProjectToDto(applications)
            .FirstAsync(cancellationToken);

        return (await WithBusinessDetailsAsync([dto], cancellationToken))[0];
    }

    // Başvurudaki konum, kategori ve bölge kimliklerini adlarıyla DTO'ya
    // ekler. Ana kategori listenin başına konur.
    private async Task<List<BusinessApplicationDto>> WithBusinessDetailsAsync(
        List<BusinessApplicationDto> dtos,
        CancellationToken cancellationToken)
    {
        var ids = dtos.Select(x => x.Id).ToList();

        var details = await _dbContext.BusinessApplications
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id) && x.CityId != null)
            .Select(x => new
            {
                x.Id,
                x.CityId,
                x.DistrictId,
                x.CategoryIds,
                x.PrimaryCategoryId,
                x.ServiceAreaDistrictIds,
                x.Address
            })
            .ToListAsync(cancellationToken);

        if (details.Count == 0)
        {
            return dtos;
        }

        var cityIds = details.Select(x => x.CityId!.Value).Distinct().ToList();
        var districtIds = details
            .SelectMany(x => x.ServiceAreaDistrictIds.Append(x.DistrictId!.Value))
            .Distinct()
            .ToList();
        var categoryIds = details.SelectMany(x => x.CategoryIds).Distinct().ToList();

        var cities = await _dbContext.Cities.AsNoTracking()
            .Where(x => cityIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
        var districts = await _dbContext.Districts.AsNoTracking()
            .Where(x => districtIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
        var categories = await _dbContext.Categories.AsNoTracking()
            .Where(x => categoryIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var byId = details.ToDictionary(x => x.Id);

        return dtos
            .Select(dto =>
            {
                if (!byId.TryGetValue(dto.Id, out var detail))
                {
                    return dto;
                }

                return dto with
                {
                    CityName = cities.GetValueOrDefault(detail.CityId!.Value),
                    DistrictName = districts.GetValueOrDefault(detail.DistrictId!.Value),
                    Address = detail.Address,
                    CategoryNames = detail.CategoryIds
                        .OrderByDescending(id => id == detail.PrimaryCategoryId)
                        .Select(id => categories.GetValueOrDefault(id))
                        .OfType<string>()
                        .ToList(),
                    ServiceAreaNames = detail.ServiceAreaDistrictIds
                        .Select(id => districts.GetValueOrDefault(id))
                        .OfType<string>()
                        .OrderBy(name => name)
                        .ToList()
                };
            })
            .ToList();
    }

    // Filtre ve sıralama bu projeksiyondan ÖNCE uygulanmalı; EF Core
    // record constructor'ı üzerinden filtrelemeyi SQL'e çeviremez.
    private IQueryable<BusinessApplicationDto> ProjectToDto(
        IQueryable<BusinessApplication> applications)
    {
        return
            from application in applications
            join business in _dbContext.Businesses.AsNoTracking()
                on application.BusinessId equals (long?)business.Id
                into businesses
            from business in businesses.DefaultIfEmpty()
            join applicant in _dbContext.Users.AsNoTracking()
                on application.ApplicantUserId equals (long?)applicant.Id
                into applicants
            from applicant in applicants.DefaultIfEmpty()
            select new BusinessApplicationDto(
                application.Id,
                application.Type,
                application.Status,
                application.BusinessId,
                business != null ? business.Slug : null,
                application.BusinessName,
                application.ContactName,
                application.PhoneNumber,
                application.Email,
                application.Message,
                application.ApplicantUserId,
                applicant != null ? applicant.Email : null,
                application.CreatedAtUtc,
                application.UpdatedAtUtc);
    }

    private static string? NullIfEmpty(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
