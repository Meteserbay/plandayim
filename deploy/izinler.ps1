#Requires -RunAsAdministrator
<#
.SYNOPSIS
    C:\plandayim klasörünün izinlerini sıkılaştırır.

.DESCRIPTION
    Varsayılan olarak C:\ altındaki klasörler "Kimliği doğrulanmış kullanıcılar"
    için değiştirme izni devralır. Bu, bilgisayarda yönetici olmadan çalışan
    herhangi bir programın sitenin dosyalarını (ve çerez anahtarlarını)
    değiştirebilmesi demektir. Bu betik devralmayı kapatır ve sadece gereken
    hesaplara izin verir:
      - Yöneticiler ve SYSTEM: tam yetki
      - Site servisi: app okuma/çalıştırma, data (görseller, anahtarlar) değiştirme,
        ayar dosyası okuma
      - SQL Server: backups yazma

    kurulum.ps1 ve guncelle.ps1 tarafından otomatik çalıştırılır; tek başına da
    çalıştırılabilir:
        powershell -ExecutionPolicy Bypass -File deploy\izinler.ps1
#>
param(
    [string]$Root = "C:\plandayim",
    [string]$ServiceAccount = "NT SERVICE\Plandayim"
)

$ErrorActionPreference = "Stop"

function Invoke-Icacls {
    icacls @args /Q | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "icacls başarısız: $args" }
}

$admins = "*S-1-5-32-544"
$system = "*S-1-5-18"

# Kök: devralma kapatılır, yalnızca yöneticiler ve SYSTEM kalır. Alt
# klasörler bu izinleri kökten devralır.
Invoke-Icacls $Root /inheritance:r /grant:r "${admins}:(OI)(CI)F" "${system}:(OI)(CI)F"

# Alt klasör ve dosyalardaki eski açık izinler temizlenip kökten devralmaya
# döndürülür (ör. eskiden "Users" için verilmiş izinler).
Invoke-Icacls "$Root\*" /reset /T /C

Invoke-Icacls (Join-Path $Root "app") /grant "${ServiceAccount}:(OI)(CI)RX"
Invoke-Icacls (Join-Path $Root "data") /grant "${ServiceAccount}:(OI)(CI)M"
Invoke-Icacls (Join-Path $Root "config") /grant "${ServiceAccount}:(OI)(CI)R"
Invoke-Icacls (Join-Path $Root "backups") /grant "NT SERVICE\MSSQL`$SQLEXPRESS:(OI)(CI)M"

# Servis kök klasörü okuyabilmeli (yol çözümü için), içeriğini değil.
Invoke-Icacls $Root /grant "${ServiceAccount}:RX"

Write-Host "Klasör izinleri sıkılaştırıldı: $Root"
