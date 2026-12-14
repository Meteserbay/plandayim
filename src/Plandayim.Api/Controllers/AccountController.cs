using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Plandayim.Api.Auth;
using Plandayim.Application.Accounts;
using Plandayim.Application.BusinessApplications;

namespace Plandayim.Api.Controllers;

[ApiController]
[Route("api/account")]
public sealed class AccountController : ControllerBase
{
    private readonly IAccountService _accountService;
    private readonly IBusinessApplicationService _applicationService;

    public AccountController(
        IAccountService accountService,
        IBusinessApplicationService applicationService)
    {
        _accountService = accountService;
        _applicationService = applicationService;
    }

    [HttpPost("register")]
    [EnableRateLimiting(RateLimitPolicies.Account)]
    public async Task<ActionResult<AccountDto>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var account = await _accountService.RegisterAsync(
            request,
            cancellationToken);

        await SignInAsync(account);

        return Ok(account);
    }

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Account)]
    public async Task<ActionResult<AccountDto>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var account = await _accountService.ValidateCredentialsAsync(
            request,
            cancellationToken);

        if (account is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "E-posta veya şifre hatalı.");
        }

        await SignInAsync(account);

        return Ok(account);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(AuthSchemes.Owner);

        return NoContent();
    }

    [Authorize(Policy = AuthPolicies.Owner)]
    [HttpGet("me")]
    public async Task<ActionResult<AccountDto>> Me(
        CancellationToken cancellationToken)
    {
        var account = await _accountService.GetAsync(
            User.GetUserId(),
            cancellationToken);

        if (account is null)
        {
            // Hesap silinmişse eski çerez geçersiz sayılır.
            await HttpContext.SignOutAsync(AuthSchemes.Owner);
            return Unauthorized();
        }

        return Ok(account);
    }

    [Authorize(Policy = AuthPolicies.Owner)]
    [HttpPut("profile")]
    public async Task<ActionResult<AccountDto>> UpdateProfile(
        [FromBody] UpdateAccountProfileRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _accountService.UpdateProfileAsync(
            User.GetUserId(),
            request,
            cancellationToken));
    }

    [Authorize(Policy = AuthPolicies.Owner)]
    [HttpPost("email")]
    [EnableRateLimiting(RateLimitPolicies.Account)]
    public async Task<ActionResult<ChangeEmailResult>> ChangeEmail(
        [FromBody] ChangeEmailRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _accountService.ChangeEmailAsync(
            User.GetUserId(),
            request,
            cancellationToken);

        if (!result.VerificationSent)
        {
            // Adres hemen değiştiyse çerezdeki e-posta da güncellenir.
            await SignInAsync(result.Account);
        }

        return Ok(result);
    }

    [Authorize(Policy = AuthPolicies.Owner)]
    [HttpPost("password")]
    [EnableRateLimiting(RateLimitPolicies.Account)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        await _accountService.ChangePasswordAsync(
            User.GetUserId(),
            request,
            cancellationToken);

        return NoContent();
    }

    [Authorize(Policy = AuthPolicies.Owner)]
    [HttpPost("verification-email")]
    [EnableRateLimiting(RateLimitPolicies.Account)]
    public async Task<IActionResult> SendVerificationEmail(
        CancellationToken cancellationToken)
    {
        await _accountService.SendVerificationEmailAsync(
            User.GetUserId(),
            cancellationToken);

        return NoContent();
    }

    // Link başka bir tarayıcıda açılabileceği için giriş gerektirmez;
    // anahtarın kendisi yetki yerine geçer.
    [HttpPost("confirm-email")]
    [EnableRateLimiting(RateLimitPolicies.Account)]
    public async Task<ActionResult<AccountDto>> ConfirmEmail(
        [FromBody] TokenRequest request,
        CancellationToken cancellationToken)
    {
        var account = await _accountService.ConfirmEmailAsync(
            request.Token,
            cancellationToken);

        // Aynı hesapla giriş yapılmışsa çerezdeki e-posta güncellenir.
        if (User.Identity?.IsAuthenticated == true &&
            User.FindFirstValue(ClaimTypes.NameIdentifier) == account.Id.ToString())
        {
            await SignInAsync(account);
        }

        return Ok(account);
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimitPolicies.Account)]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await _accountService.RequestPasswordResetAsync(
            request.Email,
            cancellationToken);

        return NoContent();
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimitPolicies.Account)]
    public async Task<ActionResult<AccountDto>> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var account = await _accountService.ResetPasswordAsync(
            request,
            cancellationToken);

        await SignInAsync(account);

        return Ok(account);
    }

    [Authorize(Policy = AuthPolicies.Owner)]
    [HttpGet("applications")]
    public async Task<ActionResult<IReadOnlyList<BusinessApplicationDto>>> Applications(
        CancellationToken cancellationToken)
    {
        return Ok(await _applicationService.ListForApplicantAsync(
            User.GetUserId(),
            cancellationToken));
    }

    private Task SignInAsync(AccountDto account)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.Email)
            ],
            AuthSchemes.Owner);

        return HttpContext.SignInAsync(
            AuthSchemes.Owner,
            new ClaimsPrincipal(identity));
    }
}
