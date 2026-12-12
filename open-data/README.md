# Ankara · 25 ilçe için çevrimdışı veri

[Atıflar ve lisanslar](CREDITS.md) · [Veriye erişim](../docs/VERI_ERISIMI.md) · [Arşiv özetleri](SHA256SUMS.txt)

Windows ZIP’ini tamamen çıkarın. `AcikVeri.bat` ile tüm ili açın. Harita merkezindeki Dağyaka işaretinin konumu çalışma alanını sınırlamaz. Örneğin Nallıhan için 40.186, 31.351 ve Şereflikoçhisar için 38.940, 33.539 koordinatlarını deneyin. Bu işaretler yerleşim içindedir. Ürünleri incelemek için yakındaki bir tarla hücresine geçin.

## Kapsama ve veri boşlukları

Uygulama WGS84 sisteminde 11.124 × 7.704 hücre kullanır. Yatay ve düşey aralık 1 yay saniyesidir. 85.699.296 hücrenin 35.027.919'u Ankara il sınırının içinde kalır. Bunların 13.646.019'u ESA WorldCover 2021 verisinde tarla sınıfındadır. İl genelinde her hücre için ürün puanı bulunmaz. 34.835 tarla hücresinde ham pH eksiktir. Uygulama mevcut yakın tarla kuralı ile doldurabildiği değerlerin tahmini olduğunu belirtir.

Sınır © OpenStreetMap contributors, [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). [Ankara ilişkisi](https://www.openstreetmap.org/relation/223422) sürüm 175, TR-06. `ankara.zip` içindeki `boundary.json` düzenlenebilir koordinatların tamamını içerir. Açılışta sınırdan geçici bir maske çıkarılır. Diğer rasterler bu sınıra göre kesilmemiştir. Dışarıdan ile su girişi ve ızgara kenarlarındaki hesaplar için veri dikdörtgeni sınırın ötesine taşar. Ekranda ve alan özetinde yalnız il içindeki hücreler kullanılır.

| Kaynak arşivi | İçerik |
| --- | --- |
| `terrain-0.zip` … `terrain-5.zip` | Copernicus GLO-30 yükseklikleri, ISRIC SoilGrids pH ve organik karbon. Altı parça tek arazi ızgarası oluşturur. |
| `ankara.zip` | İl geometrisi, ızgaralar, 72 CHELSA normali, azot, CEC, GCN250 ARCII ve 2021 ortalama yüzey akışı. |
| `weather.zip` | ERA5-Land 1990–2020 yerel günlük minimumları, 1991–2020 kış özeti ve üç derinlikte aylık toprak nemi. |
| `water.zip` | ESA WorldCover ile yerel D8 akış yönü, üst hücre sayısı ve 35 mm olayında gelen su. |
| `footprints.zip` | Microsoft Global ML Building Footprints, 952 dosyada 1.370.008 bina geometrisi ve CDLA Permissive 2.0 metni. Çalışma alanına komşu kayıtlar da bulunur. |

İklim yaklaşık 1 km, toprak özellikleri 250 m, sıcaklık geçmişi ve nem 0,1° çözünürlüklüdür. Yakınlaştırma bu girdileri parsel ölçümü haline getirmez. Uydu altlığı, HydroSHEDS, eski OpenLandMap ve geoBoundaries katmanları, özel parseller ve yerel kataloglar bulunmaz.

## Hesaplama ve doğrulama

- Birleştirilen 12 DEM karosundan yatay farkların bitleri kayıpsız sıkıştırıldı. Derleme aracı her şeridin iki yanındaki birer komşu hücreyi kullanıp WGS84 metre aralıklarında merkezî farklarla eğim ve bakı hesaplar. Düz zeminde bakı tanımsızdır.
- ISRIC 0–5, 5–15, 15–30 cm ortalamaları sırasıyla 5/30, 10/30, 15/30 ağırlıklarıyla birleştirildi. pH ve organik karbon en yakın komşuyla arazi ızgarasına örneklendi. Azot ve CEC kimya ızgarasındadır.
- 3.708 × 2.568 hücreli D8 modelinde her 3 × 3 DEM bloğu ortalandı. Yön sekiz komşu arasındaki en dik iniştir. Çukurlar doldurulmadı. GCN250 ARCII ve 0,2 S başlangıç kaybı ile 35 mm olayında üretilen hacim, enleme göre hücre alanı kullanılarak yönlendirildi. Üstten gelen hacim yerel üretimi içermez. Katkı veren noktalarda eksik eğri numarası varsa hacim boş kalır. İl içindeki 3.891.996 akış hücresinin 112.664’ü bu durumdadır. Veri alanı dışındaki havza katkısı bilinmiyor. Olay senaryosu tarihsel toprak nemini değiştirmez.
- `test.bat` 25 ilçe kontrol noktasını, il içi ve dışı ayrımını, 20.000 tarla hücresini, sera ve açık tarla senaryolarını, don, akış ve su bütçesini sınar. Gerçek hasatlarla bağımsız verim doğrulaması yapılmadı.

## Kaynak koddan çalışma

Son kullanıcı için Python gerekmez. Kaynak ağacında `acikveri.bat` çalıştırıldığında `tools/OpenData.cs` on arşivi SHA-256 ile doğrular ve `bin/ankara-data` altında yerel veri oluşturur. Taşınabilir Windows paketinde bu işlem önceden yapılmıştır. Harici il paketini ayrı tutun. Yeni girdilerle yeniden üretim için [teknik şemaya](../docs/ANKARA_KAYNAK.md) bakın.
