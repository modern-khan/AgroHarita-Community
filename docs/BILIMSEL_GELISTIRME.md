# Bilimsel geliştirmeler 1–5

## 1. Mikroparsel ışık–su–verim bağlantısı
Işık oranı f (0–1), %1 adımla gruplanır. ET talebi ET0*Kc*(0.35+0.65*f), yerel gölgesiz potansiyel verim Ym* L(f) * max(0,1-Ky*(1-ETa/ETm)), aşağıdaki doygunluk modeliyle. %65 ışınım payı ve ışık tepki çarpanı kalibre edilmemiş senaryo kabulleridir; gölge verim tahmini değildir. Sera geçirgenliği artık aynı yaklaşık ET talebi çarpanına katılır; sera için verilen ayrı yerel referans verime tekrar ışık çarpanı uygulanmaz. Eksik ışıkta sonuç hesaplanmaz.

## 2. Saha doğrulama
Su dengesi > Saha doğrulaması. UTF-8, virgülle ayrılmış, ondalık nokta:
```csv
sample_id,lat,lon,crop_id,irrigated,ph,reference_kg_da,observed_kg_da
```
Her örneğin benzersiz kimliği, ürün katalog kimliği, sulama 0/1 (1 = tam sulama), isteğe bağlı ölçülen pH (boş bırakılabilir), bağımsız yerel stressiz verim referansı ve gerçek hasat (kg/da) gerekir. Gerçek veri yoksa başlığa örnek uydurmayın. MAE, RMSE, ortalama işaretli hata (tahmin−ölçüm), ürün bazlı hata ve tahmin kapsaması raporlanır. İklim normalleri ile tarama yapılır; gerçek sezona ait hava serisi, bağımsız mekânsal test ve ayrık kalibrasyon parselleri ayrıca gereklidir. Demo kapalıdır.

## 3. Monte Carlo
Su dengesi > Monte Carlo. Düzgün marjinal dağılımlar (yağış–PET korelasyonu seçilebilir; diğerleri bağımsız): pH, AWC, Ky, sıcaklık, yağış, PET. Sınır değerleri kullanıcı tarafından girilir. P05/P50/P95 ve öneri eşiğini geçen senaryo oranı hesaplanır. Sabit tohum 20261212. Bu oran hasat başarı olasılığı veya istatistiksel güven aralığı değildir. Parametre korelasyonları ve belirsizlik dağılımları saha verisiyle kalibre edilmelidir.

## 4. Ürün sıralaması
Minimum faktör puanı ve 35 eşiği korunur. Tam eşit minimum puanda dört faktörün geometrik ortalaması 0–100 ölçeğinde tam puana yuvarlanır ve ikincil sırayı belirler. İki anahtar da eşitse ortak sıra devam eder. Harita ve nokta listesi aynı karşılaştırıcıyı kullanır. Harita pH duyarlılığı eski minimuma dayalı muhafazakâr işarettir. Önceki ortak birincilik sayıları yeni model için geçerli değildir.

## 5. Meteoroloji
Su dengesi > Günlük / saatlik hava. Seçili konum ve ekim yılı için kullanıcı verisi. CSV başlığı:
```csv
date,temp_c,rain_mm,et0_mm
2025-10-01,13.5,2.2,3.1
```
veya
```csv
timestamp,temp_c,rain_mm,et0_mm
2025-10-01T00:00,10.1,0.1,0.02
```
Yukarıdaki satırlar yalnız biçim örneğidir. Yerel sabit saat UTC+03, her gün tam 24 benzersiz saat; sıcaklık aritmetik ortalama, yağış ve ET0 saatlik artışların toplamı. ET0 hazır veri olarak sağlanır (Penman–Monteith burada hesaplanmaz). 365 günlük katalog korunur, 29 Şubat kullanılmaz. Tüm ürün sezonu kapsanmalı, yıl geçişi desteklenir. Sera yağış almaz; dış ET0 ışık geçirgenliğiyle yaklaşık ölçeklenir. Günlük model mevcut haritaya yazılmaz; ayrı seçili nokta senaryosudur. Saat içi hidroloji simüle edilmez. Bölgesel normalden farklı olarak günlük termal uygunluk hesaplanır; kış don ekranı eski arşivi kullanır. Bu veri yükleme desteğidir, otomatik API bağlantısı değildir.

## Testler
test.bat ile mevcut demo ve yeni gölge, su korunumu, ikincil sıralama, tekrarlanabilir Monte Carlo, günlük ve saatlik CSV, MAE/RMSE/sapma kontrolleri. Gerçek Ankara paketi isteğe bağlıdır. Kalibrasyon ve saha doğrulaması yapılmış sayılmaz.

## Ek sağlamlaştırma
Sera ET, dinamik kök ET ve günlük ET aynı geçirgenlik çarpanını kullanır; bu enerji dengesi çözümü değildir. Yağış/PET korelasyonu karışım kopulasıyla sınırlı düzgün marjinalleri korur; saha verisiyle kalibre edilmez. Monte Carlo arka iş parçacığında iptal edilebilir. Saha raporu ürün bazında kapsam ve hariç örneklerin ölçülen ortalamasını gösterir; koşullu MAE tüm örnekler için MAE değildir. Mikroparsel su bütçesi önbelleği FIFO 4096 kayıtla sınırlandırılır, su değerleri yuvarlanmaz.

## Ana motor: seçilebilir fenoloji ve doğrusal olmayan ışık tepkisi
Su dengesi → Sezon ve referans → Dinamik GDD/kök/Kc (deneysel, tüm harita). Varsayılan sabit takvim korunur. Yıllık bitkilerde katalog süreleri termal evre oranlarıdır; GDD hedefi tamamlandığında sezon durur; tamamlanmazsa termal puan tamamlanma oranıyla üstten sınırlanır ve kg/da raporlanmaz. Kök deposu büyüdükçe yeni bölgeden ilk doluluk oranında su girişini bütçe ayrı kaydeder. SCS-CN korunur; hidrolik kum/tın/kil deneyi ayrı bir sızma senaryosudur. Çok yıllıklarda sabit model korunur. Kışlık tahıl tabanı 0°C ve hedef 1600°C-gün, diğer yıllıklarda yaz 10°C, bahar 5°C ve hedef 0,8 × katalog gün × max(5, optimum sıcaklık ortalaması − taban); ilk kök %20. Bunlar ölçülmüş çeşit parametreleri değildir. Yerel katalogda isteğe bağlı gdd_base_c, gdd_target, initial_root_fraction ile değiştirilir. Referans verimler iki fenoloji modu için ayrıdır. Olgunluk sonrası yağış olayı sezon bütçesine katılmaz. Günlük ve Monte Carlo senaryoları seçili modu kullanır; 29 Şubat, fotoperiyot, vernalizasyon ve ısı üst sınırı çözülmez.

Mikroparsel için L(f)=(1-exp(-a f))/(1-exp(-a)); a=0 doğrusal limit. Marul/ıspanak 2,5, mısır/ayçiçeği/aspir/kavun/karpuz 0,75, diğerleri 1,5 varsayımsal doygunluk senaryosu; yerel katalog light_saturation (0–8) ile değiştirilebilir. L(0)=0, L(1)=1. Verim = yerel gölgesiz referans × L(f) × FAO su tepkisi; bu bir fotosentez/PAR kalibrasyonu değildir. ET ışık düzeltmesi ve sera referansları değişmedi. Mutlak ışınım, mevsimsel spektrum ve çeşit tepkileri sahada doğrulanmadı.
