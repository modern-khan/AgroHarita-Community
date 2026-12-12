# Dağyaka ve çevresi · 12 Aralık 2026

[Kaynaklar ve dağıtım koşulları](../NOTICE.md) · [Veriye erişim](../docs/VERI_ERISIMI.md) · [Arşiv özetleri](SHA256SUMS.txt)

Windows paketinde bu veriler hazır gelir. Kaynak ağacından `acikveri.bat` çalıştırıldığında iki arşiv SHA-256 ile kontrol edilir ve `bin/open-data` altına açılır. Sıkıştırılmış toplam boyut 54,1 MB, açılmış boyut 94,3 MB'dir. Kişisel parsel, yerel katalog, il sınırı, EOX, HydroSHEDS ve OpenLandMap içermez.

| Arşiv | İçerik |
| --- | --- |
| `dagyaka.zip` | Copernicus DEM, ISRIC SoilGrids, GCN250, CHELSA, ERA5-Land, ESA WorldCover, yerel D8 hesapları, dikdörtgen ve ızgaralar. Atıflar `CREDITS.md` içindedir. |
| `buildings.zip` | Alanla kesişen 74 Microsoft bina dosyası, 390.671 geometri, indeks, atıflar ve [CDLA Permissive 2.0](../data/CDLA-Permissive-2.0.txt). Kenardaki dosyalar dikdörtgen dışında kalan binaları da içerir. |

## Üretim kaydı

Arazi ızgarası EPSG 4326, 1 yay saniyesi, 2.700 × 1.944 hücredir. Kaynağın hücre kenarlarına oturtulmuş yaklaşık 32,30–33,05° D ve 39,82–40,36° K penceresi kullanıldı. Birleştirilmiş arazi kaydından yalnız Copernicus yükseklik, eğim ve bakı alanları okundu. Diğer iki alan ISRIC'in 250 m WCS kesitlerinden yeniden oluşturuldu. Azot ve CEC aynı derinlik ağırlıklarını kullanır. Tarla ve yapı maskeleri ESA WorldCover sınıflarıdır.

Akış 900 × 648 hücrede çalışır. Yön için 3 × 3 yükseklik ortalamasından en dik iniş seçildi. Çukurlar doldurulmadı. Yağış 35 mm, başlangıç kaybı 0,2 S, CN kaynağı GCN250 ARCII'dir. Hücreler enleme göre alan ağırlıklıdır. Üst komşuların katkısı m³ cinsindendir. Eksik CN girdisi nedeniyle 1.947 hücrede gelen hacim belirsizdir. Bu alanlar boş gösterilir. Kesit dışından gelen su, ara akış ve gözlemsel kalibrasyon yoktur.

## Yeniden üretim

Aynı sürümlerde [yerel Ankara girdileri](../docs/VERI.md), Microsoft bina dizini ve coğrafi Python ortamı gerekir. İlk parametre dönüştürülmüş il paketidir. İkinci parametre eksik altı SoilGrids katmanının indirileceği önbellektir. Üçüncüsü yeni arşivler için ayrı çıktı dizinidir.

```powershell
.\.venv\Scripts\python.exe tools\open_area.py "..\AgroHaritaAnkara\data" ".tmp\wcs" ".tmp\yeni-kesit"
Get-FileHash .tmp\yeni-kesit\*.zip -Algorithm SHA256
```

Sağlayıcı değişiklikleri veya farklı sıkıştırma sürümleri özetleri etkileyebilir. Yeniden üretilen arşivleri otomatik olarak depoya eklemeyin. Veri kökenini, atıfları, dosya listesini ve karşılaştırma noktalarını tekrar inceleyin. Git geçmiş denetimi yalnız bu iki dosyanın incelenen baytlarını kabul eder.
