# Bilimsel geliştirmeler 1–5

## 1. Mikroparsel ışık–su–verim bağlantısı
Işık oranı f (0–1), %1 adımla gruplanır. ET talebi ET0*Kc*(0.35+0.65*f), yerel gölgesiz potansiyel verim Ym* f * max(0,1-Ky*(1-ETa/ETm)). %65 ışınım payı ve doğrusal verim çarpanı kalibre edilmemiş senaryo kabulleridir; gölge verim tahmini değildir. Sera normalleri değişmedi. Eksik ışıkta sonuç hesaplanmaz.

## 2. Saha doğrulama
Su dengesi > Saha doğrulaması. UTF-8, virgülle ayrılmış, ondalık nokta:
```csv
sample_id,lat,lon,crop_id,irrigated,ph,reference_kg_da,observed_kg_da
```
Her örneğin benzersiz kimliği, ürün katalog kimliği, sulama 0/1 (1 = tam sulama), isteğe bağlı ölçülen pH (boş bırakılabilir), bağımsız yerel stressiz verim referansı ve gerçek hasat (kg/da) gerekir. Gerçek veri yoksa başlığa örnek uydurmayın. MAE, RMSE, ortalama işaretli hata (tahmin−ölçüm), ürün bazlı hata ve tahmin kapsaması raporlanır. İklim normalleri ile tarama yapılır; gerçek sezona ait hava serisi, bağımsız mekânsal test ve ayrık kalibrasyon parselleri ayrıca gereklidir. Demo kapalıdır.

## 3. Monte Carlo
Su dengesi > Monte Carlo. Bağımsız düzgün dağılımlar: pH, AWC, Ky, sıcaklık, yağış, PET. Sınır değerleri kullanıcı tarafından girilir. P05/P50/P95 ve öneri eşiğini geçen senaryo oranı hesaplanır. Sabit tohum 20261212. Bu oran hasat başarı olasılığı veya istatistiksel güven aralığı değildir. Parametre korelasyonları ve belirsizlik dağılımları saha verisiyle kalibre edilmelidir.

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
Yukarıdaki satırlar yalnız biçim örneğidir. Yerel sabit saat UTC+03, her gün tam 24 benzersiz saat; sıcaklık aritmetik ortalama, yağış ve ET0 saatlik artışların toplamı. ET0 hazır veri olarak sağlanır (Penman–Monteith burada hesaplanmaz). 365 günlük katalog korunur, 29 Şubat kullanılmaz. Tüm ürün sezonu kapsanmalı, yıl geçişi desteklenir. Sera yağış almaz ve dış ET0 kullanılır. Günlük model mevcut haritaya yazılmaz; ayrı seçili nokta senaryosudur. Saat içi hidroloji simüle edilmez. Bölgesel normalden farklı olarak günlük termal uygunluk hesaplanır; kış don ekranı eski arşivi kullanır. Bu veri yükleme desteğidir, otomatik API bağlantısı değildir.

## Testler
test.bat ile mevcut demo ve yeni gölge, su korunumu, ikincil sıralama, tekrarlanabilir Monte Carlo, günlük ve saatlik CSV, MAE/RMSE/sapma kontrolleri. Gerçek Ankara paketi isteğe bağlıdır. Kalibrasyon ve saha doğrulaması yapılmış sayılmaz.
