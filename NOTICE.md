# AgroHarita Community · Yazılım ve veri hakları

12 Aralık 2026 · v0.9.0-beta.1 · Ankara, TR-06

**Dağıtım kapsamı** · Community sürümü yazılım, katalog ve sentetik örneğe ek olarak Dağyaka çevresinden dikdörtgen bir çalışma alanı içerir. Yaklaşık 63 × 60 km’lik bu kesit için üretici ve değişiklik kayıtları aşağıdadır. Tam Ankara paketi, ondan alınan çekirdek ZIP, idari sınır, EOX, HydroSHEDS, OpenLandMap ve özel parseller paylaşılmıyor. Ek bir dağıtım sözleşmesi varsayılmadı.

Proje sahibinin lisanslama yetkisine sahip olduğu kod [AGPL-3.0-only](LICENSE) kapsamındadır. Telif bilgisi [NOTICE](NOTICE) dosyasındadır. Üçüncü taraf veriler kendi koşullarını korur. Kaynak arşivinde dosya biçimleri, bilimsel atıflar ve dönüşümler [veri kaydında](https://github.com/modern-khan/AgroHarita-Community/blob/main/data/Kaynaklar.md) bulunur. İkonun ve ekran görüntülerinin hak sahipliği kamuya açılmadan önce doğrulanmalıdır.

## Yalnız yerel tam il paketinde kalan kaynaklar

| Dosya ve köken | Karar ve dayanak |
| --- | --- |
| `dir.bin`, `acc.bin` ve bunlardan türetilen `incoming.bin` · HydroSHEDS v1, 3 yay saniyesi | WWF’nin [teknik belgesi, Ek A, 2.1.1–2.2 ve Ek B](https://data.hydrosheds.org/file/technical-documentation/HydroSHEDS_TechDoc_v1_4.pdf#page=24) kullanım ve dağıtımı ayrı düzenler. [Ürün kaydı](https://www.hydrosheds.org/products/hydrosheds) ticari kullanıma da izin verir. Veriyi bağımsız ürün olarak dağıtmayın. Türev ürün için sağlayıcı hükümlerini karşılayan son kullanıcı sözleşmesi, koruma ve atıf şartları var. Bu koşullar mevcut veri ZIP’inde uygulanmıyor. Yön ve birikim dosyalarını biçim değiştirerek paylaşmayın. |
| `boundary.json` ve bu geometriyle kesilmiş çıktılar · geoBoundaries gbOpen 2021, `TUR-ADM1-25984515`, Ankara `TR-06` | [Dağıtıcı kaydı](https://www.geoboundaries.org/api/current/gbOpen/TUR/ADM1/) ile yerel üstveri [CC BY-SA 2.0](https://creativecommons.org/licenses/by-sa/2.0/) diyor. Aynı kaydın işaret ettiği [OpenStreetMap](https://www.openstreetmap.org/copyright) veri tabanı ODbL kapsamındadır. Kaynak zincirindeki farklı koşullar için yalnızca atıf yeterli kabul edilmedi. Geometriyi paylaşmadan önce veri tabanı ve türev ürün kapsamını netleştirin veya izinleri açık bir sınırla yeniden üretin. Kaynaklar geoBoundaries ve © OpenStreetMap contributors. |
| `uydu/` · EOxCloudless 2024, WMS `s2cloudless-2024` | [2018–2025 hizmet koşulları](https://cloudless.eox.at/license-non-commercial) ticari olmayan kullanım için [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/) öngörüyor. EOX IT Services GmbH, EOxCloudless, değiştirilmiş Copernicus Sentinel verileri 2024. Ticari uygulamaya veya indirilebilir veri paketine eklenmedi. [Ticari ürün koşullarında](https://cloudless.eox.at/license-legal) doğrudan yeniden dağıtım için ayrıca kapsam kontrolü gerekir. |

Uydu ve bina klasörlerini çıkarmak HydroSHEDS ve il sınırı sorunlarını çözmez. Bu il paketinin tümünü veya çekirdeğini tek lisansla paylaşmayın. Mevcut yerel araçtaki `--rights-reviewed` beyanı bu dosya seti için verilmedi. Bir dağıtım izni oluşturmaz.

## Dağyaka ve çevresi için dağıtılan veriler

Ankara girdileri çalışma dikdörtgenine kesildi ve çevrimdışı kullanım için ikili biçime aktarıldı. Geometri dört köşeden oluşturuldu. [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) kapsamındakilerde üretici, ürün, lisans, yapılan değişiklikler ve sağlanan bildirimleri koruyun. Aşağıdaki koşullar üçüncü taraf verilerine aittir.

| Katman | Kaynak ve kullanım kaydı |
| --- | --- |
| `terrain.bin`, `dir.bin`, `acc.bin`, `incoming.bin` · yükseklik, eğim, bakı ve yerel akış | [Copernicus DEM GLO-30](https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM), [ürün DOI](https://doi.org/10.5270/ESA-c5d3d65). AWS GLO-30 karoları birleştirildi ve eğim/bakı hesaplandı. 3 × 3 hücre ortalamalarından D8 yönü, kesit içi birikim ve GCN250 ile 35 mm yağışın üst havza katkısı hesaplandı. Bu dosyalarda HydroSHEDS verisi yoktur. Değiştirilmiş katmanın üretici bildirimi aşağıda. |
| `terrain.bin` · pH ve organik karbon | ISRIC [SoilGrids 2.0](https://isric.org/explore/soilgrids), [Poggio ve ark.](https://doi.org/10.5194/soil-7-217-2021), CC BY 4.0. 250 m WCS ortalama katmanları 0–5, 5–15, 15–30 cm kalınlıklarına göre birleştirildi ve en yakın komşuyla arazi ızgarasına aktarıldı. |
| `chemistry.bin` · azot ve CEC | ISRIC [SoilGrids 2.0](https://isric.org/explore/soilgrids), CC BY 4.0. 0–5, 5–15 ve 15–30 cm WCS kesitleri kalınlığa göre ağırlıklandırıldı. CUP4SOIL beta bu dosyada kullanılmıyor. |
| `chemistry.bin` ve `runoff.bin` | Jaafar ve Ahmad [GCN250 ARCII v1](https://doi.org/10.6084/m9.figshare.7756202.v1) ile Jaafar ve Sujud [2021 yüzey akışı v1](https://doi.org/10.6084/m9.figshare.19596157.v1). İki ürün CC BY 4.0 kapsamındadır. Veriler kesildi, fiziksel birimlere dönüştürüldü ve ikili biçime aktarıldı. |
| `climate.bin` | Karger ve ark. [CHELSA v2.1](https://www.chelsa-climate.org/datasets/chelsa_climatologies), [EnviDat](https://doi.org/10.16904/envidat.228). 1981–2010 aylık normallerinden 6 değişken, 72 katman. Ankara kesiti ve ölçek dönüşümü yapıldı. Sağlayıcı [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) bildiriyor. |
| `frost.bin`, `winter.bin`, `moisture.bin` | [Copernicus Climate Change Service, ERA5-Land](https://doi.org/10.24381/cds.e2161bac) ve [Open-Meteo açık veri arşivi](https://github.com/open-meteo/open-data), CC BY 4.0. Contains modified Copernicus Climate Change Service information (1990–2020). Saatlik verilerden 1990–2020 yerel günlük minimumları, kış özeti ve 1991–2020 için üç derinlikte aylık nem ortalamaları üretildi. Dönüşümler uygulama ekibine aittir. Copernicus veya ECMWF bu sonuçları onaylamamıştır. |
| `worldcover2021.bin.gz` | Zanaga ve ark. [ESA WorldCover 2021 v200](https://doi.org/10.5281/zenodo.7254221), [CC BY 4.0 ve kaynak bildirimi](https://esa-worldcover.org/en/data-access). 10 m örtüden baskın sınıf çıkarıldı. © ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium. |
| `buildings/` | © Microsoft [Global ML Building Footprints](https://github.com/microsoft/GlobalMLBuildingFootprints), [CDLA Permissive 2.0](https://cdla.dev/permissive-2-0/). Bina geometrileri ve mevcut yükseklikleri 0,1° gruplara dönüştürüldü. Çalışma alanıyla kesişen 74 dosya seçildi. Arşivle birlikte CDLA-Permissive-2.0.txt metnini koruyun. |

Copernicus DEM GLO-30 · [Değiştirilmiş ürün için sağlayıcı bildirimi](https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM)

> produced using Copernicus WorldDEM-30 © DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS by the European Union and ESA; all rights reserved.

## Community distribution

Community includes the software, catalogue, synthetic demo and a rectangular study area around Dağyaka. The local D8 flow grid uses Copernicus elevation. All soil properties use ISRIC SoilGrids. Microsoft building tiles are supplied with CDLA Permissive 2.0. The original province package, EOX imagery, HydroSHEDS, OpenLandMap layers, administrative boundary and user records are excluded. Third-party data retain the terms listed above. This document records project decisions based on standard provider terms.
