# Ankara verisini kullanma ve doğrulama

[Başlangıç](../README.md) · [Veri kaynakları ve atıflar](../data/Kaynaklar.md) · [Modelin sınırları](../Kullanim.md)

## Hazır veri paketi

Dağyaka kesiti için `acikveri.bat` yeterlidir. [Veriye erişim](VERI_ERISIMI.md) ve [paket kaydı](../open-data/README.md) bu verileri açıklar. Tam il paketi ayrı hazırlanır. Elinizde yerel bir kurulum varsa veriyi kopyalamadan kullanabilirsiniz. PowerShell’de proje kökünde aşağıdaki komutları çalıştırın. Örnekteki yolu kendi veri dizininizle değiştirin.

```powershell
$paket = (Resolve-Path "..\AgroHaritaAnkara\data").Path
.\test.bat "$paket"
.\ankara.bat "$paket"
```

Uygulama aşağıdaki dosyaları seçilen paketten okur. Kaynak koduyla gelen ürün kataloğunu kullanır. Harici klasördeki katalog üzerinde değişiklik yapmaz.

| Katman | Paket içindeki dosyalar |
| --- | --- |
| Izgaralar ve il sınırı | `grids.json`, `boundary.json` |
| Topografya, pH, organik karbon, arazi örtüsü | `terrain.bin`, `worldcover2021.bin.gz` |
| Azot, katyon değişim kapasitesi ve eğri numarası | `chemistry.bin` |
| İklim, don ve toprak nemi | `climate.bin`, `frost.bin`, `winter.bin`, `moisture.bin` |
| Yüzey akışı ve akış ağı | `runoff.bin`, `dir.bin`, `acc.bin`, `incoming.bin` |
| Uydu ve 3B parsel | `uydu/0` … `uydu/6` içindeki JPEG karoları, `buildings/index.json` ve bina dosyaları |

`ankara.bat` yalnızca gerçek veriyi açar. Komut satırında yol verilmemişse önce `AGROHARITA_DATA` değişkeni, ardından projenin `data\grids.json` dosyası kontrol edilir. İkisi de yoksa açılan klasör seçicisinde veri klasörünü seçin. Ana ızgaraların konumu, arazi hücre aralığı ve sabit boyutlu dosyaların uzunluğu açılışta denetlenir.

`bin\AgroHaritaAnkara.exe` doğrudan çalıştırıldığında `AGROHARITA_DATA` ayarlıysa o klasörü açar. Değişken boşsa ve demo hazırsa `bin\demo-data` kullanılır. İkisi de yoksa klasör seçicisi açılır. `demo.bat` bu değişkeni yalnızca kendi oturumu için temizler. Gerçek paketi `bin\demo-data` içine koymayın.

Uydu klasörü yoksa görüntü seçeneği kapanır. Bir karo eksik veya bozuksa aynı yerin daha düşük çözünürlüklü karosu aranır. Bina dizini bulunamazsa 3B parselde sadece elle eklenen nesneler kullanılır. Uygulama bir klasördeki her karonun eksiksizliğini denetlemez.

## Kaynak rasterlerden paket hazırlama

Bu adım yalnızca kaynak katmanları elinde bulunan geliştiriciler içindir. Betikler önceden hizalanmış Ankara rasterlerini bekler. İl paketini veya tüm ham verileri otomatik indiren bir araç bulunmuyor. `buildings.py` Microsoft kataloğuna internet üzerinden erişir. `open_area.py` ise yalnızca kesit oluştururken eksik SoilGrids katmanlarını indirir.

Çalışma ortamı Python 3.12 x64 ile sınandı. Bu bağımlılıklar masaüstü uygulamasının çalışması için gerekli değildir.

```powershell
py -3.12 -m venv .venv
$python = ".\.venv\Scripts\python.exe"
& $python -m pip install -r tools\requirements.txt
```

Kaynaklar varsayılan olarak `raw\` altından okunur. Başka bir klasör için `$env:AGROHARITA_SOURCE` değişkenini kullanın. Gruplar aşağıdaki adlarla eşleşmelidir.

| Konum | Beklenen girdiler |
| --- | --- |
| Kök | `ankara.geojson` içinde ilk nesne Ankara sınır poligonu, `Ankara_Yukseklik.vrt` ve varsa `Ankara_Uydu_2024.vrt` ile bunların başvurduğu karolar |
| `topografya/` | `egim_30m.tif` ve `baki_30m.tif`. Arazi ızgarası WGS84’te 1 yay saniyesi adım kullanır. |
| `toprak/` | `ph.h2o.tif`, `soc.tif`, `nitrogen_0-5cm_mean.tif` ve `cec_0-5cm_mean.tif` ile her iki değişkenin 5–15 ve 15–30 cm karşılıkları |
| `hidroloji/` | `GCN250_ARCII.tif`, `GCN250Runoff_2021.tif`, `HydroSHEDS_dir_3s.tif` ve `HydroSHEDS_acc_3s.tif` |
| `iklim/` | `CHELSA_{değişken}_{ay}_1981-2010_V.2.1.tif`. Değişkenler `tas`, `pr`, `pet`, `rsds`, `sfcWind` ve `hurs`, aylar 01–12. |
| `don/` | `ERA5Land_Tmin_{yıl}.tif`, 1990–2020. Günlük minimumlar 0,01 °C birimindedir. |
| `toprak_nemi/` | `ERA5Land_{derinlik}_{yıl}.tif`, 1991–2020. Derinlikler `0_to_7cm`, `7_to_28cm` ve `28_to_100cm`. |
| Ayrı WorldCover klasörü | `ESA_WorldCover_10m_2021_v200_N36E030_Map.tif` ile N36/E033, N39/E030 ve N39/E033 eşleri |

Yeni bir çıktı klasörü kullanın. Çalışan bir paketle karıştırmayın. [Ürün kaynaklarını ve ölçekleri](../data/Kaynaklar.md) kontrol edin. Uydu mozaiğini işlemek için yalnız gerekli erişim haklarınız varsa `AGROHARITA_SKIP_IMAGERY` satırını kaldırın. `buildings.py` isteğe bağlıdır.

```powershell
$env:AGROHARITA_SOURCE = (Resolve-Path ".\raw").Path
$env:AGROHARITA_OUTPUT = (New-Item -ItemType Directory -Path ".\local-data\ankara-yeni" -ErrorAction Stop).FullName
$env:AGROHARITA_SKIP_IMAGERY = "1"
& $python tools\prepare.py
& $python tools\worldcover.py ".\raw\worldcover"
& $python tools\buildings.py
& $python tools\source_check.py "$env:AGROHARITA_OUTPUT"
.\test.bat "$env:AGROHARITA_OUTPUT"
.\ankara.bat "$env:AGROHARITA_OUTPUT"
```

Her adımın başarıyla tamamlandığını kontrol edin. `prepare.py` akış hesabını `storm.py` üzerinden çağırır. Bina kataloğunun sürüm adresi `tools/buildings.py` içinde belirtilmiştir. Sağlayıcının bağlantıları zaman içinde değişebilir.

## Neyi doğruluyoruz?

- `tools/source_check.py` 72 iklim katmanını, kimya ızgarasını, akış yönünü, yukarı havza birikimini, yüzey akışını, 100 adet 32 × 32 arazi penceresini, günlük don serilerini ve üç derinlikteki nem ortalamalarını kaynaklarla karşılaştırır. Hazır paketi yeniden üretmeden denetlemek için son argümana o paketin klasörünü verin.
- `test.bat` sentetik veriyle her ürünü açık tarla ve serada, sulamalı ve sulamasız koşullarda çalıştırır. Dağyaka kesiti için 100 tarla hücresi sınanır. Tam Ankara paketi yolu verilirse sabit tohumla seçilen 20.000 tarla hücresini ve bilinen kontrol noktalarını da sınar.
- Bu testler yazılım ve veri aktarımı hatalarını bulmaya yarar. Modelin hasat tahminlerini bağımsız gözlemlerle doğrulamaz.

## Paylaşım

`raw\`, `bin\`, `.agroparsel` kayıtları, özel JSON dosyaları ve `data\` altındaki gerçek katmanlar Git dışında tutulur. Katalog, [kaynak kayıtları](../data/Kaynaklar.md) ve [Microsoft bina verisi koşulları](../data/CDLA-Permissive-2.0.txt) depoda takip edilir. Özellikle EOX uydu mozaiğinin atıf, ticari kullanım ve yeniden dağıtım koşullarını kontrol edin.
