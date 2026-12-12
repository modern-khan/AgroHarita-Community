# Geliştirme ve hata bildirimi

Bir hatayı mümkünse `.\demo.bat` ile yeniden üretin. Bildirime Windows sürümünü, seçilen ürünü, dönemi, sulama ve sera ayarlarını, beklenen sonucu ve gerçekleşen sonucu ekleyin. Gerçek konumları ve özel dosya yollarını ekran görüntüsünden çıkarın.

## Değişiklikleri sınama

1. Uygulama kapalıyken `.\test.bat` çalıştırın. Son satırda `PASS` görünmelidir. Testler kullanıcı kataloğunu atlar.
2. Arayüz değişikliklerinde seçili nokta, dönem, grafikler ve demo uyarısını kontrol edin. Dar ve geniş pencereyi deneyin.
3. Hesaplama değişikliklerinde girdi birimini, dayanağı, varsayımı ve test ettiğiniz sınır durumlarını açıklayın. Gerçek veriniz varsa [paket doğrulamasını](docs/VERI.md) da çalıştırın.
4. `git diff --check` ve `git diff --cached --stat` çıktılarını inceleyin. Yerel parselleri, erişim bilgilerini, gerçek veri dosyalarını ve derlenmiş çıktıları göndermeyin.

Paket içeriğini veya başlatıcıları değiştirirseniz PowerShell’de `.\tools\package.ps1` çalıştırın. Betik ZIP’i ayrı bir klasöre çıkarır, izin verilen dosya listesiyle karşılaştırır ve demo testlerini bu kopyada tekrar çalıştırır. Ardından `dist\AgroHaritaAnkara-Windows-x64.zip` dosyasını yeni bir klasöre çıkarıp `Demo.bat` ile açılışı kontrol edin. Kullanıcıya dönük değişiklikleri [Türkçe](README.md) ve [İngilizce](README.en.md) rehberlere yansıtın.

## Kodun yerleşimi

| Dosya | Sorumluluk |
| --- | --- |
| `DataPackage.cs`, `TerrainModel.cs`, `Province.cs` | Paket doğrulama, veri okuma, nokta sorgulama, sıralama ve harita |
| `Balance.cs`, `FrostHistory.cs` | Kök bölgesi su bütçesi, suya bağlı yanıt ve don sıklığı |
| `Desktop.cs`, `ProductResults.cs`, `CropColours.cs`, `Satellite.cs` | Ana pencere, harita ve ürün renkleri |
| `AnnualWindow.cs`, `BalanceWindow.cs` | Grafikler ve senaryo karşılaştırmaları |
| `MicroModel.cs`, `MicroWindow.cs` | 3B parsel hesabı ve görünümü |
| `tools/MakeDemo.cs`, `tools/ProductResultsCheck.cs` | Sentetik veri üretimi ve regresyon testleri |

Derleme, .NET Framework ile gelen C# derleyicisini kullanır. Yeni bir uygulama kaynak dosyası eklediğinizde `build.bat` içindeki dosya listesini de güncelleyin. Katalogdaki ürün kimlikleri benzersiz olmalıdır. Bilimsel parametreleri değiştirirken kaynak ve ölçü birimlerini koruyun.

## Lisans

Community kodu [AGPL-3.0-only](LICENSE) altında sunulur. Dış kod katkıları, hak sahipliği ve ayrı ticari yeniden lisanslama yetkisi doğrulanıp yazılı CLA kabul edilene kadar birleştirilmez. PR veya DCO tek başına ticari yeniden lisanslama hakkı vermez. [Katkı politikası](docs/CLA_POLICY.md). AGPL ile verilen haklara ek kısıtlama getirilmez.
