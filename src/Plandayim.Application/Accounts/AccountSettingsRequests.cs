using System.ComponentModel.DataAnnotations;

namespace Plandayim.Application.Accounts;

public sealed class UpdateAccountProfileRequest
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [MaxLength(150, ErrorMessage = "Ad soyad en fazla 150 karakter olabilir.")]
    public string FullName { get; init; } = null!;
}

public sealed class ChangeEmailRequest
{
    [Required(ErrorMessage = "Yeni e-posta zorunludur.")]
    [MaxLength(254, ErrorMessage = "E-posta en fazla 254 karakter olabilir.")]
    public string NewEmail { get; init; } = null!;

    [Required(ErrorMessage = "Mevcut şifren zorunludur.")]
    public string CurrentPassword { get; init; } = null!;
}

public sealed class ChangePasswordRequest
{
    [Required(ErrorMessage = "Mevcut şifren zorunludur.")]
    public string CurrentPassword { get; init; } = null!;

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [MinLength(8, ErrorMessage = "Şifre en az 8 karakter olmalı.")]
    [MaxLength(128, ErrorMessage = "Şifre en fazla 128 karakter olabilir.")]
    public string NewPassword { get; init; } = null!;
}

public sealed class TokenRequest
{
    [Required(ErrorMessage = "Link geçersiz.")]
    [MaxLength(100, ErrorMessage = "Link geçersiz.")]
    public string Token { get; init; } = null!;
}

public sealed class ForgotPasswordRequest
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [MaxLength(254, ErrorMessage = "E-posta en fazla 254 karakter olabilir.")]
    public string Email { get; init; } = null!;
}

public sealed class ResetPasswordRequest
{
    [Required(ErrorMessage = "Link geçersiz.")]
    [MaxLength(100, ErrorMessage = "Link geçersiz.")]
    public string Token { get; init; } = null!;

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [MinLength(8, ErrorMessage = "Şifre en az 8 karakter olmalı.")]
    [MaxLength(128, ErrorMessage = "Şifre en fazla 128 karakter olabilir.")]
    public string NewPassword { get; init; } = null!;
}

/// <summary>E-posta değişikliğinde onay linki gönderildiyse true.</summary>
public sealed record ChangeEmailResult(bool VerificationSent, AccountDto Account);
