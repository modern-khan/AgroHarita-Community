# Bilimsel geliştirmeler 6–9

Önceki [1–5 geliştirmelerinin](BILIMSEL_GELISTIRME.md) üzerine eklenmiştir.

## 6. Dinamik kök ve GDD fenolojisi
Nokta → Su, kg/da ve hassas dönemde don → Kök gelişimi / toprak.
GDD = toplam max(0, Tmean − Tbase). Hedef GDD kullanıcı tarafından çeşide göre verilir; katalog evre sürelerinin oranları termal evre sınırları olarak kullanılır. Başlangıç kök derinliği maksimum derinliğin kullanıcı seçtiği payıdır, gelişme evresinde maksimuma doğru doğrusal büyür. Kc termal evreye göre değişir. Olgunluk hedefine ulaşınca durulur; katalog sezonunun sonunda hedef tamamlanmazsa rapor bunu belirtir. Vernalizasyon, fotoperiyot, yüksek sıcaklık üst eşiği ve çok yıllık bitkilerin özel fenolojisi henüz yoktur. Normaller veya önceki günlük/saatlik meteoroloji CSV'si kullanılabilir; 29 Şubat hariçtir. Günlük kök, Kc, depo, ET ve akış CSV dışa aktarılır. Bu ayrı deneysel senaryo; varsayılan haritayı, verimi veya kalıcı ürün kataloğunu değiştirmez.

## 7. Toprak hidrolik parametreleri
Aynı sekmede kum/tın/kil örnekleri ya da ölçülen hacimsel FC, WP, SAT ve Ks girilir.
TAW = 1000(FC−WP)Zr [mm]. Olay sızma sınırı Ks × süre (mm). Bu alternatif model SCS-CN kaybıyla birlikte uygulanmaz; ikisini toplamak çift sayım olur. Tarla kapasitesini aşan depo aynı gün derin drenaj kabul edilir. Kök büyüdükçe yeni katmandaki başlangıç doluluğuna göre ek su girişinin bütçesi tutulur. SAT yalnız fiziksel tutarlılık sınırıdır; doygunluk ve basınç başı çözülmez. Yeşil-Ampt veya Richards çözümü değildir. Toprak homojen ve Ks sabit kabul edilir; varsayılan değerler ölçüm değil, örnek senaryodur. Yağış süresi sabittir; saatlik seri kullanılsa da günlük toplam esas alınır. Modelden otomatik kg/da üretilmez; saha kalibrasyonu gerekir.

## 8. Sentinel-2 spektral indeksleri
Nokta → Su, kg/da ve hassas dönemde don → Sentinel-2 indeksleri.
L2A yüzey yansıtımı kullanın; RGB mozaikten indeks hesaplanamaz. B04 kırmızı, B08 yakın kızılötesi, B11 SWIR. NDVI=(B08−B04)/(B08+B04), NDMI=(B08−B11)/(B08+B11), SAVI=1.5(B08−B04)/(B08+B04+0.5). SCL 4/5/6 dışı (bulut/gölge/kar dahil) elenir; eksik bant ve sıfır payda elenir. NDMI bitki su içeriğine duyarlı, doğrudan hacimsel toprak nemi değildir.

Yerel tek bantlı aynı edinime ait GeoTIFF/JP2 dosyalarını hazırlayın. Her ürünün metadata ölçek/ofsetini kontrol edin; örnek komuttaki ofsetler her ürün için geçerli değildir:
```powershell
python tools/sentinel_indices.py --lat 40.0776 --lon 32.655701 --scale 0.0001 --offsets 0 0 0 --scene 2025-06-01 B04.tif B08.tif B11.tif SCL.tif --csv sentinel.csv --maps indices
```
Birden fazla --scene ile zaman serisi. B11 ızgarasına B04/B08 ortalama örneklenir, SCL en yakın komşu; ortak ölçek nominal 20 m. --maps isteğe bağlı NDVI/NDMI/SAVI GeoTIFF çıktıları (QGIS'te açılabilir). Uygulama CSV'den seçili noktanın 35 m içindeki kayıtlarını tabloda gösterir. Otomatik veri indirme, uygulama içinde raster katmanı ve atmosferik düzeltme yoktur. Bulut maskesi SCL sınıflandırmasıyla sınırlıdır. Veri tarih ve konum bilgisi hazırlayan kişinin sorumluluğundadır.

## 9. Türkiye il paketleri
Tek ülke rasteri yerine 81 il kodu (TR-01…TR-81) desteklenir. Her il ayrı dosya paketidir, tek süreç bir il açar. Eski Ankara paketi region.json olmadan çalışmaya devam eder. Yeni paket için region.json (örnek):
```json
{"id":"TR-42","name":"Konya","center_lat":37.87,"center_lon":32.49}
```
Merkez bütün ızgaraların ve sınır poligonunun içinde olmalıdır. Başlıklar, merkez düğmesi ve koordinat kontrolleri seçili ile göre değişir. Gerçek il rasterleri depoya eklenmedi. Yeni il için bütün kaynaklar önceden indirilmiş, uygun ölçek ve hizalamada olmalıdır. Ürün takvimleri Ankara kökenlidir; il/çeşit bazlı kalibrasyon ayrıca gereklidir.

Örnek PowerShell (yollar yalnız örnek):
```powershell
$env:AGROHARITA_SOURCE = "D:\Agro\Konya\raw"
$env:AGROHARITA_OUTPUT = "D:\Agro\Konya\package"
$env:AGROHARITA_REGION_ID = "TR-42"
$env:AGROHARITA_REGION_NAME = "Konya"
$env:AGROHARITA_CENTER_LAT = "37.87"
$env:AGROHARITA_CENTER_LON = "32.49"
$env:AGROHARITA_BOUNDARY = "konya.geojson"
$env:AGROHARITA_DEM = "Konya_Yukseklik.vrt"
$env:AGROHARITA_IMAGERY = "Konya_Uydu_2024.vrt"
python tools/prepare.py
python tools/worldcover.py "D:\Agro\Konya\raw\worldcover"
python tools/source_check.py "$env:AGROHARITA_OUTPUT"
.\test.bat "$env:AGROHARITA_OUTPUT"
.\ankara.bat "$env:AGROHARITA_OUTPUT"
```
Yeni çıktı klasörü boş olmalı. prepare.py Polygon/MultiPolygon kabul eder, arazi dışını maskeler ve il metadata üretir. WorldCover gerekli 3° karoları otomatik belirler. buildings.py varsa paket sınır kutusunu kullanır (isteğe bağlı). Yüksek çözünürlüklü kaynak rasterleri ve 31 yıllık don dosyaları il başına disk/RAM tüketir; ülke çapında birleştirilmiş harita, iller arası hidrolojik aktarım ve otomatik indirme yoktur. Ankara dışı gerçek paket testi 100 geçerli tarla hücresinde sınır, puan ve su korunumu kontrol eder. Ankara'ya özgü 20.000 hücrelik eski checksum denetimi korunur.

## Doğrulama
Demo testleri GDD, kök derinliği, su korunumu, tam sulama, FC−WP, Ks sınırı, Sentinel indeksleri/maske/CSV koordinat kontrolü ve il manifestini sınar. Gerçek veri kalibrasyonu yapılmış sayılmaz.

Güncel not: [ana motorun seçilebilir dinamik fenoloji entegrasyonu ve ışık tepki modeli](BILIMSEL_GELISTIRME.md#ana-motor-seçilebilir-fenoloji-ve-doğrusal-olmayan-işik-tepkisi) eklendi. Varsayılan sabit harita korunur; opt-in yıllıklar için ortak GDD/evre/kök fonksiyonları kullanır.
