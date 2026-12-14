using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Plandayim.Api.Analytics;
using Plandayim.Api.Auth;
using Plandayim.Application.Businesses;

namespace Plandayim.Api.Controllers;

[ApiController]
[Route("api/businesses")]
public sealed class BusinessesController : ControllerBase
{
    private readonly IBusinessService _businessService;
    private readonly VisitorFingerprint _visitorFingerprint;

    public BusinessesController(
        IBusinessService businessService,
        VisitorFingerprint visitorFingerprint)
    {
        _businessService = businessService;
        _visitorFingerprint = visitorFingerprint;
    }


    [HttpPost("{businessId:long}/interactions")]
    public async Task<IActionResult> RecordInteraction(
    long businessId,
    [FromBody] CreateBusinessInteractionRequest request,
    CancellationToken cancellationToken)
    {
        // Arama motoru botları ve admin olarak yapılan ziyaretler sayılmaz.
        if (VisitorFingerprint.IsBot(HttpContext) ||
            (await HttpContext.AuthenticateAsync(AuthSchemes.Admin)).Succeeded)
        {
            return NoContent();
        }

        // Varsayılan şema firma sahibi çerezidir; giriş yoksa kimlik boş kalır.
        long? viewerUserId = User.Identity?.IsAuthenticated == true
            ? User.GetUserId()
            : null;

        var profileViewCount = await _businessService.RecordInteractionAsync(
            businessId,
            request.Type,
            viewerUserId,
            _visitorFingerprint.Compute(HttpContext),
            cancellationToken);

        return Ok(new { profileViewCount });
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BusinessListItemDto>>> Search(
        [FromQuery] BusinessSearchRequest request,
        CancellationToken cancellationToken)
    {
        var businesses =
            await _businessService.SearchAsync(request, cancellationToken);

        return Ok(businesses);
    }

    [HttpGet("latest")]
    public async Task<ActionResult<IReadOnlyList<BusinessListItemDto>>> GetLatest(
        [FromQuery] int count = 6,
        CancellationToken cancellationToken = default)
    {
        var businesses = await _businessService.GetLatestAsync(
            Math.Clamp(count, 1, 12),
            cancellationToken);

        return Ok(businesses);
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<BusinessDetailDto>> GetBySlug(
        string slug,
        CancellationToken cancellationToken)
    {
        var business =
            await _businessService.GetBySlugAsync(
                slug,
                cancellationToken);

        if (business is null)
        {
            return NotFound();
        }

        return Ok(business);
    }
}