# Ankara açık verisinin üretim kaydı

Normal kullanım için `AcikVeri.bat` yeterlidir. Bu sayfa [sağlayıcıdan alınan verileri](VERI_ERISIMI.md) yeniden işlemek isteyenler içindir. Kaynak arşivdeki on ZIP’ten uygulamayı derlemek için aşağıdaki girdilere ihtiyaç yoktur.

## Girdi dizinleri

`tools/open_area.py` yerel önbellekleri okur. Çalışan il kurulumunu girdi ve çıktı için aynı dizinde kullanmayın. [Atıflar](../open-data/CREDITS.md) ve sürümleri kontrol edin. Örnek komut proje kökünde Python 3.12, `tools/requirements.txt` bağımlılıkları ve Windows’ta `tzdata` ile çalışır.

```powershell
.\.venv\Scripts\python.exe tools\open_area.py .tmp\province .tmp\isleme .tmp\yeni-arsiv raw\yukseklik raw\worldcover raw\buildings
```

- `raw/yukseklik` içinde [Copernicus GLO-30](https://registry.opendata.aws/copernicus-dem/) N38, N39, N40 ve E030–E033 kombinasyonlarının 12 GeoTIFF karosu gerekir. Dosya adı örneği `Copernicus_DSM_COG_10_N40_00_E032_00_DEM.tif`. Varsa önbellekteki aynı isimli karo kullanılır.
- `raw/worldcover` içinde ESA 2021 v200 N36E030, N36E033, N39E030, N39E033 Map karoları gerekir. `tools/worldcover.py` baskın sınıfı üretir.
- `raw/buildings` içinde `tools/buildings.py` ile Microsoft kataloğundan üretilmiş indeks ve bina parçaları bulunur. Batı 30,82°, güney 38,64°, doğu 33,91°, kuzey 40,78°. Bu sürümdeki dosya sayısı 952'dir.

## Önbellek biçimleri

`.tmp/province` altında aşağıdaki girdiler aranır. Ham indirilen dosyalarda düzenleyici bilgileri bulunabilir. Kaynak arşivde yalnız koordinatları ve sayısal katmanları tutun.

1. [Ankara, OpenStreetMap 223422](https://www.openstreetmap.org/relation/223422) sürüm 175 için tam ilişki JSON'u `osm-223422.json` olarak kullanıldı. Güncel kaydı [OSM API](https://api.openstreetmap.org/api/0.6/relation/223422/full.json) üzerinden kontrol edin. Sürüm değişirse geometrinin kaynağını ve kapsamını yeniden doğrulayın. Program dış yol dizilerini bağlar ve yalnız koordinatları ayrı bir ODbL dosyasına yazar.
2. ISRIC WCS 2.0.1 GetCoverage hizmetinde `phh2o`, `soc`, `nitrogen`, `cec` için 0-5, 5-15 ve 15-30 cm mean GeoTIFF'leri. Ad örneği `soc_5-15cm_mean.tif`. Yerel Homolosine sisteminde x 3407500–3680750 m, y 4300250–4540750 m aralığı, 250 m hücre. Fiziksel birimler için [ISRIC dönüşüm tablosunu](https://docs.isric.org/globaldata/soilgrids/SoilGrids_faqs_01.html) kullanın.
3. WGS84 iklim ve akış penceresi 30,82° D–33,91° D ve 38,64° K–40,78° K arasındaki köşeleri içeren hücrelerden oluşur. Her NPZ dosyasında `data` tek bantlı Float32, `transform` rasterio Affine dönüşümünün ilk altı elemanı, eksik değer NaN. CHELSA v2.1 `CHELSA_tas_01_1981-2010_V.2.1.npz` ve diğer 71 dosya için ölçek ve ofset uygulanır. Sıcaklık °C olmalıdır. `GCN250_ARCII.npz` eğri numarasıdır. `GCN250Runoff.npz` ham değerdir, betik 0,001 ile çarpar.
4. `era` içinde [Open-Meteo ERA5-Land](https://github.com/open-meteo/open-data) saatlik arşivinden alınan hücre merkezleri 40,8–38,6° K ve 30,8–33,9° D arasında kuzeyden güneye, batıdan doğuya 23 × 32 hücredir. Adlar `temperature_2m_YYYY.npz` ve `soil_moisture_0_to_7cm_YYYY.npz` biçimindedir. Sıcaklık 1989–2020, nem 1991–2020 için 0–7, 7–28 ve 28–100 cm aralıklarında hazırlanır.
5. Sıcaklık `data` dizisi gün × 23 × 32 Int16 ve °C × 100 biçimindedir. Europe/Istanbul gün sınırlarına göre o UTC yılı içindeki saatlerden minimum alınır. `tail` son üç UTC saatini içerir. Betik önceki yılın gerekli saatlerini ilk güne ekler. 1989'dan yalnız `tail` kullanılır. Nem `data` dizisi ay × 23 × 32 Float32 ve m³/m³ biçimindedir. Her ay tüm UTC saatlerinin ortalamasını içerir. Otuz yılın aylık ortalamaları eşit ağırlıkla birleştirilir.

## Yayın öncesi denetim

Çıktıları yeni bir dizinde üretin. Başlangıç ve bitiş hücrelerini, sayısal birimleri, düz alanları, sınıra yakın örnekleri ve 25 ilçe testini denetleyin. Akış, toplam katkı sayısı ve üretilen hacim korunmadığında üretim durur. Yeni veri sürümlerini ve ZIP içeriklerini incelemeden kabul edilen özetleri değiştirmeyin. Arşivlere yalnız `tools/open_area.py` tarafından seçilen dosyalar konur. Tam indirme önbelleği, kullanıcının yerel veri klasörü ve parseller Git dışında kalır.
