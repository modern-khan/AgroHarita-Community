# AgroHarita Community · Yazılım ve veri hakları

12 Aralık 2026 · v0.9.0-beta.1 · Ankara, TR-06

**Dağıtım kararı** — Bu sürüm, uygulamayı, ürün kataloğunu ve sentetik örneği içerir. Gerçek Ankara paketini, çekirdek veri ZIP’ini, EOX görsellerini, bina dosyalarını veya özel parselleri bu sürüme eklemeyin. Mevcut Ankara verisi için standart sağlayıcı koşulları incelendi. Ek sözleşme veya özel yeniden dağıtım izni bulunmuyor.

Proje sahibinin lisanslama yetkisine sahip olduğu kod [AGPL-3.0-only](LICENSE) kapsamındadır. Telif bilgisi [NOTICE](NOTICE) dosyasındadır. Üçüncü taraf veriler kendi koşullarını korur. Kaynak arşivinde dosya biçimleri, bilimsel atıflar ve dönüşümler [veri kaydında](https://github.com/modern-khan/AgroHarita-Community/blob/main/data/Kaynaklar.md) bulunur. İkonun ve ekran görüntülerinin hak sahipliği kamuya açılmadan önce doğrulanmalıdır.

## Birleşik veri paketini sınırlayan katmanlar

| Dosya ve köken | Karar ve dayanak |
| --- | --- |
| `dir.bin`, `acc.bin` ve bunlardan türetilen `incoming.bin` · HydroSHEDS v1, 3 yay saniyesi | WWF’nin [teknik belgesi, Ek A, 2.1.1–2.2 ve Ek B](https://data.hydrosheds.org/file/technical-documentation/HydroSHEDS_TechDoc_v1_4.pdf#page=24) kullanım ve dağıtımı ayrı düzenler. [Ürün kaydı](https://www.hydrosheds.org/products/hydrosheds) ticari kullanıma da izin verir. Veriyi bağımsız ürün olarak dağıtmayın. Türev ürün için sağlayıcı hükümlerini karşılayan son kullanıcı sözleşmesi, koruma ve atıf şartları var. Bu koşullar mevcut veri ZIP’inde uygulanmıyor. Yön ve birikim dosyalarını biçim değiştirerek paylaşmayın. |
| `boundary.json` ve bu geometriyle kesilmiş çıktılar · geoBoundaries gbOpen 2021, `TUR-ADM1-25984515`, Ankara `TR-06` | [Dağıtıcı kaydı](https://www.geoboundaries.org/api/current/gbOpen/TUR/ADM1/) ile yerel üstveri [CC BY-SA 2.0](https://creativecommons.org/licenses/by-sa/2.0/) diyor. Aynı kaydın işaret ettiği [OpenStreetMap](https://www.openstreetmap.org/copyright) veri tabanı ODbL kapsamındadır. Kaynak zincirindeki farklı koşullar için yalnızca atıf yeterli kabul edilmedi. Geometriyi paylaşmadan önce veri tabanı ve türev ürün kapsamını netleştirin veya izinleri açık bir sınırla yeniden üretin. Kaynaklar geoBoundaries ve © OpenStreetMap contributors. |
| `uydu/` · EOxCloudless 2024, WMS `s2cloudless-2024` | [2018–2025 hizmet koşulları](https://cloudless.eox.at/license-non-commercial) ticari olmayan kullanım için [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/) öngörüyor. EOX IT Services GmbH, EOxCloudless, değiştirilmiş Copernicus Sentinel verileri 2024. Ticari uygulamaya veya indirilebilir veri paketine eklenmedi. [Ticari ürün koşullarında](https://cloudless.eox.at/license-legal) doğrudan yeniden dağıtım için ayrıca kapsam kontrolü gerekir. |

Uydu ve bina klasörlerini çıkarmak HydroSHEDS ve il sınırı sorunlarını çözmez. Bu il paketinin tümünü veya çekirdeğini tek lisansla paylaşmayın. Mevcut yerel araçtaki `--rights-reviewed` beyanı bu dosya seti için verilmedi. Bir dağıtım izni oluşturmaz.

## Diğer kaynaklar ve ayrı kullanım koşulları

Aşağıdaki kayıtlar her kaynak için ayrı değerlendirilir. [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) kapsamındakilerde üreticiyi, ürün ve lisans bağlantılarını, verilmiş bildirimleri ve değişiklikleri koruyun. Bu sürümde üçüncü taraf katmanları dağıtılmıyor.

| Katman | Kaynak ve kullanım kaydı |
| --- | --- |
| `terrain.bin` · yükseklik, eğim ve bakı | [Copernicus DEM GLO-30](https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM), [ürün DOI](https://doi.org/10.5270/ESA-c5d3d65). AWS GLO-30 karoları birleştirildi ve eğim/bakı hesaplandı. Değiştirilmiş katmanın üretici bildirimi aşağıda. |
| `terrain.bin` · pH ve organik karbon | OpenGeoHub, OpenLandMap-soildb `v20250204`, 2020–2022 ortalaması, 0–30 cm, 30 m. S3 ürünleri `ph.h2o_iso.10390.2021.index` ve `oc_iso.10694.1995.wpml`. Ankara kesiti yeniden örneklendi. [Hengl ve ark.](https://essd.copernicus.org/articles/18/989/2026/) ve [Consoli ve ark.](https://doi.org/10.5281/zenodo.15470431) ürün serisini CC BY olarak tanımlıyor. Yerel listenin iki satırında DOI alanı boş. Bu S3 sürümünün lisans sürümünü kesinleştirmeden birleşik katmanı dağıtmayın. |
| `chemistry.bin` · azot ve CEC | ISRIC [SoilGrids 2.0](https://isric.org/explore/soilgrids), CC BY 4.0. 0–5, 5–15 ve 15–30 cm WCS kesitleri kalınlığa göre ağırlıklandırıldı. CUP4SOIL beta bu dosyada kullanılmıyor. |
| `chemistry.bin` ve `runoff.bin` | Jaafar ve Ahmad [GCN250 ARCII v1](https://doi.org/10.6084/m9.figshare.7756202.v1) ile Jaafar ve Sujud [2021 yüzey akışı v1](https://doi.org/10.6084/m9.figshare.19596157.v1). İndirilen iki Figshare sürümünün kayıtları CC BY 4.0 gösteriyor. Veriler kesildi, fiziksel birimlere dönüştürüldü ve ikili biçime aktarıldı. |
| `climate.bin` | Karger ve ark. [CHELSA v2.1](https://www.chelsa-climate.org/datasets/chelsa_climatologies), [EnviDat](https://doi.org/10.16904/envidat.228). 1981–2010 aylık normallerinden 6 değişken, 72 katman. Ankara kesiti ve ölçek dönüşümü yapıldı. Sağlayıcı [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) bildiriyor. |
| `frost.bin`, `winter.bin`, `moisture.bin` | [Copernicus Climate Change Service, ERA5-Land](https://doi.org/10.24381/cds.e2161bac) ve [Open-Meteo açık veri arşivi](https://github.com/open-meteo/open-data), CC BY 4.0. Saatlik verilerden 1990–2020 yerel günlük minimumları, kış özeti ve 1991–2020 için üç derinlikte aylık nem ortalamaları üretildi. Dönüşümler uygulama ekibine aittir. Copernicus veya ECMWF bu sonuçları onaylamamıştır. |
| `worldcover2021.bin.gz` | Zanaga ve ark. [ESA WorldCover 2021 v200](https://doi.org/10.5281/zenodo.7254221), [CC BY 4.0 ve kaynak bildirimi](https://esa-worldcover.org/en/data-access). 10 m örtüden baskın sınıf çıkarıldı. © ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium. |
| `buildings/` | © Microsoft [Global ML Building Footprints](https://github.com/microsoft/GlobalMLBuildingFootprints). Ayrı dağıtım yapılırsa [CDLA Permissive 2.0](https://cdla.dev/permissive-2-0/) koşullarını ve lisans metnini koruyun. Yerel şekiller bölgelere ayrıldı. Binalar bu yazılım paketine eklenmedi. |

Copernicus DEM GLO-30 · [Değiştirilmiş ürün için sağlayıcı bildirimi](https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM)

> produced using Copernicus WorldDEM-30 © DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS by the European Union and ESA; all rights reserved.

## Community distribution

Community includes the software, catalogue and a synthetic demonstration. The real Ankara dataset, its core ZIP, imagery, buildings and user records are excluded. The AGPL covers project-owned code. Each external dataset retains its own terms. The current real-data package has no clearance for general redistribution. This is a project distribution decision based on the available source records, not a legal opinion.
