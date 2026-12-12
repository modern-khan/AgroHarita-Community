# AgroHarita Community · İndirme ve kurulum

[Türkçe rehber](../README.md) · [English guide](../README.en.md) · [Windows x64](https://github.com/modern-khan/AgroHarita-Community/actions/workflows/windows.yml) · [Sürümler](https://github.com/modern-khan/AgroHarita-Community/releases)

## Windows 10 ve 11 x64

1. Depoya erişimi olan hesapla oturum açın. **Windows x64** sayfasında `main` dalındaki başarılı çalışmayı açın. **Artifacts** altında `AgroHarita-Windows-x64-…` paketini indirin. Dış ZIP’i açtığınızda Windows ZIP’i, aynı sürümün kaynak ZIP’i ve `SHA256SUMS.txt` birlikte görünür. Yayımlanmış sürüm varsa üç dosyayı **Releases** sayfasından da aynı klasöre alabilirsiniz.
2. Üç dosyanın olduğu klasörde PowerShell açın ve aşağıdaki kontrolü çalıştırın. Uyuşmazlık varsa dosyayı çalıştırmayın. Bu kontrol bütünlüğü sınar. Deneme sürümünde dijital kod imzası yoktur.
3. `AgroHaritaAnkara-Windows-x64.zip` dosyasının **tamamını** yazılabilir bir klasöre çıkarın. `Baslat.bat` ile açın. **Hayır** sentetik demoyu açar. **Evet** seçerseniz kendi il paketinizdeki `grids.json` ve `terrain.bin` dosyalarının bulunduğu klasörü seçin. **İptal** uygulamayı kapatır.
4. `Demo.bat` demoyu doğrudan başlatır. `Ankara.bat` gerçek veri modunu açar. Gerçek Ankara verisi bu indirmeye dahil değildir. .NET Framework 4.8 gerekir. Harita arayüzü Türkçedir.

## English

Sign in with access to this repository. Open a successful `main` run under **Windows x64**, download the artifact and extract the outer ZIP. The three files below will also be available separately on **Releases** once published. Verify them in PowerShell before opening the Windows ZIP. Stop if either checksum fails. The beta is unsigned.

Extract the entire inner Windows ZIP to a writable folder. On Windows 10/11 x64 with .NET Framework 4.8, open **Demo.bat** for the offline synthetic example. **Baslat.bat** offers a choice between real data and the demo. **Ankara.bat** requires a separate provincial dataset. The interface is in Turkish.

## SHA-256

```powershell
$lines = @(Get-Content -LiteralPath .\SHA256SUMS.txt -ErrorAction Stop)
if ($lines.Count -ne 2) { throw 'Invalid checksum list' }
foreach ($file in 'AgroHaritaAnkara-Windows-x64.zip','AgroHarita-Source.zip') {
    $sha = (Get-FileHash -LiteralPath $file -Algorithm SHA256 -ErrorAction Stop).Hash.ToLowerInvariant()
    if ("$sha  $file" -cnotin $lines) { throw "Checksum mismatch for $file" }
    Write-Host "OK $file"
}
```

[Ankara verisinin kullanım koşulları](../NOTICE.md) · [Veri paketi biçimi](VERI.md) · [AGPL-3.0-only](../LICENSE)
