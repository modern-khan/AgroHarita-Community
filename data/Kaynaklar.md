# Ankara kaynak veri kayıtları

Community sürümünde [Ankara il geneli](../open-data/README.md) için pH, karbon, azot ve CEC, ISRIC SoilGrids 2.0 verisinden gelir. Akış yönü ve birikim Copernicus DEM üzerinden yerel D8 yöntemiyle üretildi. İl sınırı [© OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0. [Tüm açık katmanlar](../open-data/CREDITS.md) · [Erişim rehberi](../docs/VERI_ERISIMI.md) · [Sentetik demo](../tools/MakeDemo.cs)

## Önceki harici il paketindeki kaynaklar

Aşağıda özgün dosyalar ve birimleri listelenir. Ankara uygulaması yerel ikili kopyaları ve görüntü karolarını kullanır. Nicel azot hesabında SoilGrids kullanılır.

## Arazi ve görüntü

- **Arazi örtüsü.** Zanaga ve diğerleri, ESA WorldCover 2021 v200 (10 m). © ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium. N36/E030, N36/E033, N39/E030 ve N39/E033 kaynak karolarındaki baskın sınıf arazi ızgarasına aktarıldı. Tarla (40), yapılaşma (50) ve kalıcı su (80) kodları çevrimdışı katmanda korunur. Bu sınıflama 2021 koşullarını temsil eder. [Veri kümesi](https://doi.org/10.5281/zenodo.7254221) · [Dağıtım ve yöntem](https://esa-worldcover.org/en/data-access) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)

İl bütününü hızlı görüntülemek için iki mozaiğin yanına düşük yakınlaştırma düzeylerini içeren `.ovr` dosyaları eklendi. Yakından incelerken kaynak karoların tam çözünürlüğü kullanılabilir.

- **İl sınırı.** geoBoundaries gbOpen, 2021 yılı Türkiye il sınırları, Ankara (TR-06). Kaynak OpenStreetMap katılımcılarıdır. `ankara.geojson` yalnızca bu ili içerir. [Sürüm ve lisans bilgileri](https://www.geoboundaries.org/api/current/gbOpen/TUR/ADM1/)
- **Yükseklik.** Copernicus DEM GLO-30, metre, 1 yay saniyesi. On özgün karonun il sınırı dışındaki kısımları da korunmuştur. Üretici atfı — produced using Copernicus WorldDEM-30 © DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS by the European Union and ESA; all rights reserved. [Copernicus DEM](https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM)
- **Eğim ve bakı.** `topografya` içindeki iki katman, birleşik yükseklik mozaiğinde komşu hücreler arasındaki yükseklik farklarından türetildi. Yatay mesafeler WGS84 elipsoidi üzerinde enleme göre hesaplandı. Bakı kuzeyden saat yönünde ölçülür. Tam düz hücrelerde bakı tanımsızdır. Depolanan sayı × 0,1 = derece.
- **Uydu.** 2024 bulutsuz Sentinel-2 renkli mozaiği, Ankara enleminde yaklaşık 10 m piksel aralığı. Her JPEG dosyasının yanında konumlandırma dosyası bulunur. EOxCloudless https://cloudless.eox.at by EOX IT Services GmbH (Contains modified Copernicus Sentinel data 2024). CC BY-NC-SA 4.0, ticari kullanım ayrı lisansa tabidir. [EOX lisansı](https://cloudless.eox.at/license-non-commercial)

## İklim, don ve toprak nemi

- **İklim normalleri.** CHELSA v2.1, 1981–2010, 30 yay saniyesi. `iklim` klasöründe ay başına altı dosya vardır. `tas` sıcaklık (°C), `pr` yağış (mm/ay), `pet` potansiyel evapotranspirasyon (mm/ay), `rsds` güneş ışınımı (W/m²), `sfcWind` rüzgâr hızı (m/s) ve `hurs` bağıl nem (%) verir. Fiziksel değer = ham sayı × bant ölçeği + bant ofseti. [CHELSA veri tanımları](https://www.chelsa-climate.org/datasets/chelsa_climatologies)
- **Günlük minimum sıcaklık.** `don/ERA5Land_Tmin_YYYY.tif` dosyalarında 1990–2020 için her bant bir yerel takvim günüdür. UTC saatlik ERA5-Land 2 m hava sıcaklıkları Europe/Istanbul gün sınırlarıyla gruplandı. Kış ve yaz saati değişimleri hesaba katıldı. Ham sayı × 0,01 = °C. Kaynak ızgarası 0,1° olup Ankara'da yaklaşık 8,5 × 11,1 km'dir. [ERA5-Land](https://cds.climate.copernicus.eu/datasets/reanalysis-era5-land) · [Open-Meteo açık arşivi](https://github.com/open-meteo/open-data)
- **Don sıklığı.** `don_sikligi` dosyalarının 12 bandı ocaktan aralığa gider. Her hücre için o ay en az bir gün minimum sıcaklığın seçilen eşiğe (0, −2 veya −4 °C) düştüğü veya altına indiği yılların 1991–2020 içindeki yüzdesidir. Hesap için 30 tam yıl gerekir. Tarla düzeyinde don çukuru, bitkinin gelişim evresi ve doku hasarı ayrıca değerlendirilir.
- **Toprak nemi.** `toprak_nemi` içindeki ERA5-Land katmanları, 0–7, 7–28 ve 28–100 cm derinliklerde hacimsel su içeriğini (m³/m³) verir. Her yılın 12 bandı UTC takvim aylarındaki saatlik değerlerin ortalamasıdır. Dönem 1991–2020, kaynak ızgarası 0,1°'dir. Bu bölgesel model, bir tarladaki yağış sonrası nem değişimini ölçmek için gereken sızma ve drenaj gözlemlerinin yerini tutmaz. [ERA5-Land değişkenleri](https://cds.climate.copernicus.eu/datasets/reanalysis-era5-land)

## Toprak kimyası

- **pH ve organik karbon.** OpenLandMap-soildb üst toprak tahminleri, 0–30 cm, 2020–2022, nominal 30 m. Her iki dosyada bant ölçeği 0,1'dir. `ph.h2o` suda pH, `soc` g/kg organik karbon verir. [Hengl ve diğerleri, veri ve yöntem](https://essd.copernicus.org/articles/18/989/2026/)
- **Toplam azot ve katyon değişim kapasitesi.** ISRIC SoilGrids 2.0, 250 m. Her özellik için 0–5, 5–15 ve 15–30 cm derinlikler ayrı kaydedildi. `nitrogen` dosyaları g/kg, `cec` dosyaları cmol(c)/kg biriminde fiziksel değer içerir. WCS kesitlerindeki sıfır arka plan değerleri eksik işaretlendi. [SoilGrids katman kataloğu](https://maps.isric.org/soilgrids.html)
- **20 m toplam azot.** CUP4SOIL beta, 0–30 cm, EPSG:3035. WCS'nin sıfır arka planı ve il dışı eksik işaretlendi. Dosya yayımlanan ham değerleri korur. Kaynakların birim çarpanı açıklamaları uyuşmadığından nicel analizde birimi açık olan SoilGrids azot katmanları kullanılabilir. CUP4SOIL, CC BY 4.0. [ISRIC ürün kaydı](https://data.isric.org/geonetwork/srv/api/records/3cc719a6-cbf5-4bc8-94c3-cd7d2b3db3c3) · [Proje sunumu](https://edepot.wur.nl/711183)

## Su akışı

- **Akış yönü ve yukarı havza.** HydroSHEDS v1, 3 yay saniyesi (nominal 90 m). `dir` sekiz komşuya yönü kodlar. Doğudan başlayarak saat yönünde kodlar 1, 2, 4, 8, 16, 32, 64 ve 128'dir. `acc` yukarı havzadan katkı veren ızgara hücrelerinin sayısıdır. Birikim, kaynakta il sınırına kesilmeden önce hesaplanmıştır. İl sınırı dışından gelen katkılar böylece korunur. [HydroSHEDS ürünleri ve teknik belgeler](https://www.hydrosheds.org/hydrosheds-core-downloads)
- **Yağıştan yüzey akışı hesabı için eğri numarası.** Jaafar ve diğerleri, GCN250. `ARCI`, `ARCII` ve `ARCIII` sırasıyla kuru, ortalama ve ıslak ön koşulları temsil eder. Bu sayılar boyutsuzdur. [Yöntem ve kaynak veri](https://doi.org/10.1038/s41597-019-0155-x)
- **2021 yüzey akışı.** `GCN250Runoff_2021.tif`, SMAP, GPM ve GCN250 ile modellenen yıllık ortalama günlük yüzey akışıdır. Ham değer × 0,001 = mm/gün. Belirli bir sağanakta parsele giren su hacmini hesaplamak için olay yağışı ve akış güzergâhı da gerekir. [Veri kaydı](https://doi.org/10.6084/m9.figshare.19596157) · [Yöntem ve ölçek](https://doi.org/10.1038/s41597-022-01834-0)

## Bina ayak izleri

3B parsel aracı, gerçek pakette © Microsoft [Global ML Building Footprints](https://github.com/microsoft/GlobalMLBuildingFootprints) kayıtlarını kullanır. Yapı geometrileri yerel dosyalarda bölgelere ayrılır. Bina yüksekliğinin eksik olduğu durumlarda uygulama senaryo değeri kullanır. [CDLA Permissive 2.0 metni](CDLA-Permissive-2.0.txt) bu veri kümesine aittir.
