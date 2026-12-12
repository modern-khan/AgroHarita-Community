# AgroHarita Community · Veriye erişim

## 1. İndirmeden kullanabileceğiniz veriler

Windows ZIP’inin tamamını bir klasöre çıkarın. `AcikVeri.bat` dosyasını açın veya `Baslat.bat` içinde “Ankara il geneli” seçeneğini kullanın. İnternet ve hesap gerekmez. İlk kontrol için enlem 40.0776, boylam 32.655701 girebilirsiniz. Dağyaka işareti yapılaşmış bir hücreye denk gelir. Puanları görmek için “Yakındaki tarlayı göster” düğmesine basın.

Harita Ankara’nın 25 ilçesini kapsar. “Tüm Ankara” il görünümüne, “Dağyaka” başlangıç konumuna döner. İl içinde haritayı yakınlaştırın, tarlayı seçin veya enlem ve boylam girin. Alan özeti ekrandaki örneklere aittir. Yapılaşmış alan, kalıcı su ve gerekli girdileri eksik noktalar puanlanmaz.

[Ankara il sınırı · © OpenStreetMap contributors](https://www.openstreetmap.org/relation/223422)

[Open Database Licence 1.0](https://opendatacommons.org/licenses/odbl/1-0/)

Sürüm 175’in tam sınır veritabanı `ankara-data/boundary.json` içindedir. Sınır uygulama içinde hesaplamaya dahil edilecek hücreleri seçer. Kadastro veya resmî parsel sınırı doğrulaması için yetkili kuruma başvurun.

Yükseklik, eğim ve bakı yaklaşık 30 m aralıklıdır. Toprak özellikleri 250 m, iklim normalleri yaklaşık 1 km, don ve toprak nemi yaklaşık 9 km ölçeğindedir. Yakınlaştırma ve haritada 30 m aralıklarla gösterim, toprak örneğinin çözünürlüğünü değiştirmez. Ürün puanları ön değerlendirme içindir. Hasat tahmini için yerel kalibrasyon ve saha kontrolü gerekir.

Su yolları Ankara’yı ve çevresini kapsayan yüksekliklerden hesaplandı. Her 3 × 3 hücrenin ortalama yüksekliği alınır. D8 yöntemi suyu sekiz komşudan aşağı yönde en dik olana yönlendirir. İl sınırını geçen akışlar veri alanı içinde izlenir. Dikdörtgen veri alanı dışından gelen su bilinmiyor. Çukurlarda ve düz alanlarda iz erken bitebilir. Gelen su 35 mm örnek yağış ve GCN250 eğri numarasına dayalı bir senaryodur. Katkı veren hücrelerde eğri numarası eksikse hacim boş bırakılır. 2021 ortalama akışı ve geçmiş toprak nemi ayrı katmanlardır.

## 2. Elinizde hazır bir il paketi varsa

`Baslat.bat` içinde “Bilgisayarımdaki bir il paketini aç” seçeneğini kullanın. Alternatif olarak `Ankara.bat` dosyasını açın. ZIP'i önce çıkarın. `grids.json`, `boundary.json` ve `terrain.bin` dosyalarının birlikte bulunduğu klasörü seçin. Harici verileri kurulumun `ankara-data` klasöründen ayrı tutun. Bir paketteki tek bir dosyayı diğerine kopyalamak ızgaraları kaydırabilir. İndirilen ham GeoTIFF veya GeoJSON dosyaları doğrudan uygulamada açılmaz.

## 3. Eski harici paketteki alternatif katmanlar

Aşağıdaki indirmeler Community sürümünde Ankara’yı incelemek için gerekli değildir. Bu kaynakları daha önce hazırlanan harici veri paketini yeniden kurmak isteyenler kullanabilir.

### Akış yönü ve birikimi · HydroSHEDS

[HydroSHEDS ürün ve indirme sayfası](https://www.hydrosheds.org/products/hydrosheds)

[Lisans koşulları, Ek A ve B](https://data.hydrosheds.org/file/technical-documentation/HydroSHEDS_TechDoc_v1_4.pdf#page=24)

V1 için Flow direction ve Flow accumulation ürünlerini seçin. 3 arc-second çözünürlükte Avrupa listesinden her iki ürünün n30e030 ve n40e030 karolarını alın. Yön için `n30e030_dir.zip` ve `n40e030_dir.zip`, birikim için aynı adların `_acc.zip` biçimleri gerekir. İki grubu ayrı birleştirin. WGS84'te aynı başlangıç ve hücre aralığını koruyun. Yön kodları kategoriktir. Ortalama almayın. Maske dışındaki değerler yön için 255, birikim için 4294967295 olmalıdır. Yerel dönüştürücü `hidroloji/HydroSHEDS_dir_3s.tif` ve `hidroloji/HydroSHEDS_acc_3s.tif` bekler. Gelen suyu araç hesaplar. Kullanma ve yeniden dağıtma koşullarını ayrı inceleyin.

### Önceki il sınırı · geoBoundaries

[Türkiye, ADM1 üstverisi ve indirme adresleri](https://www.geoboundaries.org/api/current/gbOpen/TUR/ADM1/)

[OpenStreetMap kaynak ve kullanım koşulları](https://www.openstreetmap.org/copyright)

JSON kaydındaki `gjDownloadURL` adresinden GeoJSON indirin. QGIS ile açın. `shapeISO` alanında `TR-06` olan Ankara kaydını seçin. Yalnız seçili nesneyi EPSG 4326 koordinat sisteminde `ankara.geojson` olarak kaydedin. İlk nesnenin Ankara olduğuna bakın. Yerel il çalışmasında kullanılan kayıt TUR-ADM1-25984515 idi. Güncel sürüm değişebilir. Sürümün kaynak ve lisans alanlarını saklayın. Kaynak zinciri netleşmeden geometrisini veya ona göre maskelenmiş il paketini dağıtmayın.

### Uydu altlığı · EOxCloudless 2024

[EOX hizmetleri ve lisans seçenekleri](https://cloudless.eox.at/documentation/license)

[Standart ticari olmayan kullanım şartları](https://cloudless.eox.at/license-non-commercial)

Önce amacınıza uygun erişim koşullarını kontrol edin. Görüntü yalnızca altlıktır. Uygunluk hesabı için gerekli değildir. QGIS içinde WMS bağlantısı olarak `https://tiles.maps.eox.at/wms` adresini ekleyin. Bağlantıda sunuluyorsa `s2cloudless-2024` katmanını seçin. Çevrimdışı depolama, toplu indirme, ticari kullanım veya başka kullanıcıya dağıtım için sağlayıcının ilgili koşullarını ayrıca kontrol edin. Yetkili bir yerel mozaik varsa `Ankara_Uydu_2024.vrt` ve bağlı karoları kaynak klasörüne koyun. Görüntü olmadan da dönüştürebilirsiniz.

### Önceki pH ve karbon haritaları · OpenLandMap

Aşağıdaki bağlantılar eski tam il paketinde kullanılan v20250204 sürümüne aittir.

[Su içinde pH, 0–30 cm, 2020–2022](https://s3.opengeohub.org/global-soil/global_soil_props_v20250204_mosaics/ph.h2o_iso.10390.2021.index_m_30m_b0cm..30cm_20200101_20221231_g_epsg.4326_v20250204.tif)

[Organik karbon, 0–30 cm, 2020–2022](https://s3.opengeohub.org/global-soil/global_soil_props_v20250204_mosaics/oc_iso.10694.1995.wpml_m_30m_b0cm..30cm_20200101_20221231_g_epsg.4326_v20250204.tif)

Küresel dosyalar çok büyüktür. QGIS'te bağlantıyı uzak raster olarak açıp çalışma alanını kesin. Kaynak ölçeğini ve eksik değerleri inceleyin. İl dönüştürücüsü `toprak/ph.h2o.tif` ve `toprak/soc.tif` içinde pH × 10 ve g/kg × 10 ham değerleri bekler. Bu sürümün paylaşım koşulları ayrıca doğrulanmalıdır. Ankara açık veri paketi iki özelliği de ISRIC'ten alır.

## 4. Dahil edilen katmanların asıl kaynakları

[Copernicus DEM GLO-30](https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM)

GLO-30 karolarını seçin. Yerel il dönüştürücüsünde bunları `Ankara_Yukseklik.vrt` olarak birleştirin. Eğim ve bakıyı 1 yay saniyelik WGS84 ızgarasında derece × 10 olarak hazırlayın. Bu ürün yüzey yüksekliği içerir.

[ISRIC SoilGrids veri erişimi](https://isric.org/explore/soilgrids)

[SoilGrids değişkenleri ve birimleri](https://docs.isric.org/globaldata/soilgrids/SoilGrids_faqs_01.html)

QGIS'te WCS hizmeti olarak `https://maps.isric.org/mapserv/phh2o` ekleyin. Son kısmı `soc`, `nitrogen` ve `cec` ile değiştirerek diğer özelliklere ulaşın. Her birinde 0–5, 5–15, 15–30 cm için `mean` katmanlarını seçin. 0–30 cm ortalaması için ağırlıklar 5/30, 10/30 ve 15/30'dur. Eksik katmanı sıfır saymayın. Yerel il aracının azot ve CEC girdileri fiziksel g/kg ve cmol(c)/kg birimlerinde olmalıdır.

[CHELSA v2.1 iklim normalleri](https://www.chelsa-climate.org/datasets/chelsa_climatologies)

1981–2010 dönemini seçin. Her ay için sıcaklık, yağış, potansiyel evapotranspirasyon, ışınım, rüzgâr ve bağıl nem katmanlarını alın. Bant ölçeği ve ofsetini koruyun.

[ERA5-Land saatlik arşivi](https://cds.climate.copernicus.eu/datasets/reanalysis-era5-land)

[Open-Meteo açık veri arşivi](https://github.com/open-meteo/open-data)

CDS üzerinden indirmek için hesapla oturum açıp ürün koşullarını kabul edin. 2 m sıcaklığının 1990–2020 yerel gün minimumlarını ve ilk üç toprak katmanının 1991–2020 aylık hacimsel nem ortalamalarını hazırlayın. Sıcaklığı °C'ye dönüştürün. Gün sınırı için Europe/Istanbul kullanın. Paketin kaynak arşivi Open-Meteo'dur.

[GCN250 ARCII eğri numarası](https://doi.org/10.6084/m9.figshare.7756202.v1)

[GCN250 2021 yüzey akışı](https://doi.org/10.6084/m9.figshare.19596157.v1)

Figshare üzerinde ARCII ve 2021 katmanlarını seçin. Çalışma alanını keserken iki kaynağın kendi hücre aralıklarını koruyun.

[ESA WorldCover 2021 v200](https://esa-worldcover.org/en/data-access)

Ankara için Map ürününde N36E030, N36E033, N39E030 ve N39E033 karolarını seçin. `worldcover.py` baskın sınıfı arazi ızgarasına taşır.

[Microsoft Global ML Building Footprints](https://github.com/microsoft/GlobalMLBuildingFootprints)

Türkiye kayıtları için veri bağlantıları kataloğunu kullanın. `buildings.py` kapsama ile kesişen karoları indirir ve yerel dizin oluşturur. Binaların yükseklikleri her kayıtta bulunmayabilir. Paketteki CDLA-Permissive-2.0.txt metnini koruyun.

## 5. Kendi il paketinizi hazırlama

[Kaynak klasörü, dosya adları ve çalıştırma komutları](https://github.com/modern-khan/AgroHarita-Community/blob/main/docs/VERI.md)

Harici paket için kaynak arşivindeki `docs/VERI.md` dosyasını açın. Bu teknik işlem Python ve önceden hazırlanmış rasterler gerektirir. Araç tüm internet kaynaklarını kendiliğinden indirmez. `AGROHARITA_SOURCE` ile girdi, `AGROHARITA_OUTPUT` ile ayrı ve boş bir çıktı klasörü seçin. Görüntüyü atlamak için `AGROHARITA_SKIP_IMAGERY` değerini 1 yapın. Sırayla `tools/prepare.py` ve `tools/worldcover.py` çalıştırın. Binalar isteğe bağlıdır. Çıktıyı `test.bat` ile sınayın ve il paketi olarak açın.

Atıflar, yapılan değişiklikler ve lisans bağlantıları uygulamanın yanındaki `NOTICE.md` dosyasında yer alır. Sağlayıcı koşulları değişebilir. Başka bir paket paylaşmadan önce kullandığınız sürümün koşullarını kontrol edin.
