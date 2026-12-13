# AgroHarita Community · İndirme ve kurulum

[Türkçe rehber](../README.md) · [English guide](../README.en.md) · [v0.9.0-beta.1](https://github.com/modern-khan/AgroHarita-Community/releases/tag/v0.9.0-beta.1)

> Her zaman aynı sürümün üç dosyasını birlikte [Releases](https://github.com/modern-khan/AgroHarita-Community/releases) sayfasından alın. Aşağıdaki doğrudan bağlantılar beta.1 içindir; beta.2 yayımlandığında beta.2 dosyalarını seçin. SHA-256 listelerini sürümler arasında karıştırmayın.

## Windows 10 ve 11 x64

1. [Windows x64 ZIP’ini](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/AgroHaritaAnkara-Windows-x64.zip) ve [SHA256SUMS.txt](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/SHA256SUMS.txt) dosyasını aynı klasöre indirin. GitHub hesabı gerekmez. [Kaynak kodunu](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/AgroHarita-Source.zip) da indirirseniz aşağıdaki komut her iki arşivi kontrol eder.
2. Bu klasörde PowerShell açıp aşağıdaki komutları çalıştırın. Doğrulama başarısız olursa uygulamayı açmayın. Kontrol dosya bütünlüğünü sınar. Beta sürümünde dijital kod imzası yoktur.
3. Windows ZIP’inin tamamını yazılabilir bir klasöre çıkarın. `Baslat.bat` ile Ankara il genelini, yerel il paketini veya demoyu seçin.
4. `AcikVeri.bat` Ankara’nın tamamını, `Demo.bat` sentetik örneği açar. `Ankara.bat` yalnız [harici il paketi](VERI_ERISIMI.md) açmak içindir. .NET Framework 4.8 gerekir. Arayüz Türkçedir.

## English

Download the [Windows x64 ZIP](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/AgroHaritaAnkara-Windows-x64.zip) and [SHA256SUMS.txt](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/SHA256SUMS.txt) into the same folder. No sign-in is required. The [source ZIP](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/AgroHarita-Source.zip) is optional. Open PowerShell in that folder and run the commands below. Stop if verification fails. The beta is unsigned.

Extract the entire Windows ZIP to a writable folder. On Windows 10/11 x64 with .NET Framework 4.8, run **AcikVeri.bat** to explore all 25 districts offline. **Demo.bat** opens the synthetic example. **Ankara.bat** requires a separate provincial dataset. **Baslat.bat** offers all three modes. The interface is in Turkish.

## SHA-256

```powershell
$lines = @(Get-Content -LiteralPath .\SHA256SUMS.txt -ErrorAction Stop)
if ($lines.Count -ne 2) { throw 'Invalid checksum list' }
$files = @('AgroHaritaAnkara-Windows-x64.zip')
if (Test-Path -LiteralPath .\AgroHarita-Source.zip -PathType Leaf) {
    $files += 'AgroHarita-Source.zip'
}
foreach ($file in $files) {
    $sha = (Get-FileHash -LiteralPath $file -Algorithm SHA256 -ErrorAction Stop).Hash.ToLowerInvariant()
    if ("$sha  $file" -cnotin $lines) { throw "Checksum mismatch for $file" }
    Write-Host "OK $file"
}
```

[Ankara verisinin kullanım koşulları](../NOTICE.md) · [Veri paketi biçimi](VERI.md) · [AGPL-3.0-only](../LICENSE)
