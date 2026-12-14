#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Sitenin e-posta gönderimini (Resend) açar.

.DESCRIPTION
    resend.com'dan aldığın API anahtarını ayar dosyasına yazar ve servisi
    yeniden başlatır. Anahtar ekranda gösterilmez, sadece bu bilgisayardaki
    ayar dosyasında saklanır.

    Yönetici olarak açılmış bir PowerShell penceresinde, proje klasöründe:
        powershell -ExecutionPolicy Bypass -File deploy\eposta-ayarla.ps1

    E-postayı kapatmak için:
        powershell -ExecutionPolicy Bypass -File deploy\eposta-ayarla.ps1 -Kapat
#>
param(
    [string]$Root = "C:\plandayim",
    [string]$From = "Plandayım <bildirim@plandayim.com.tr>",
    [string]$SiteUrl = "https://plandayim.com.tr",
    [switch]$Kapat
)

$ErrorActionPreference = "Stop"
$ServiceName = "Plandayim"
$ConfigFile = Join-Path $Root "config\appsettings.local.json"

if (-not (Test-Path $ConfigFile)) {
    throw "Ayar dosyası bulunamadı: $ConfigFile"
}

$config = Get-Content $ConfigFile -Raw -Encoding UTF8 | ConvertFrom-Json

if ($Kapat) {
    $config.PSObject.Properties.Remove("Email")
    Write-Host "E-posta gönderimi kapatılıyor."
}
else {
    $secure = Read-Host "Resend API anahtarı (re_ ile başlar)" -AsSecureString
    $apiKey = [Runtime.InteropServices.Marshal]::PtrToStringBSTR(
        [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))

    if (-not $apiKey.StartsWith("re_")) {
        throw "Anahtar 're_' ile başlamalı. Resend panelindeki API Keys bölümünden kopyala."
    }

    $email = [pscustomobject]@{
        ResendApiKey = $apiKey
        From = $From
        SiteUrl = $SiteUrl
    }

    $config | Add-Member -NotePropertyName Email -NotePropertyValue $email -Force
}

$json = $config | ConvertTo-Json -Depth 10
[IO.File]::WriteAllText($ConfigFile, $json, (New-Object Text.UTF8Encoding($false)))
Write-Host "Ayar dosyası güncellendi."

Restart-Service $ServiceName
Write-Host "Servis yeniden başlatıldı. Kayıt olup e-postanın geldiğini kontrol et." -ForegroundColor Green
