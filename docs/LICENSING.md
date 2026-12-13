# AgroHarita lisans ve ticari ürün stratejisi

## Community
Community uygulamasının kaynak kodu, sahibinin gerekli lisanslama haklarına sahip olduğu kapsamda GNU AGPL v3 only (AGPL-3.0-only) olarak sunulur. Tüm mevcut özellikler Community sürümünde kalır. Ücretsiz dağıtım hedeflenir; AGPL üçüncü tarafların ticari kullanımını veya satışını yasaklamaz. İkili dosya dağıtılırken karşılık gelen kaynak lisansın 6. maddesine uygun sağlanmalıdır. Değiştirilmiş program ağ üzerinden etkileşim sunarsa 13. madde uyarınca ilgili kullanıcılara karşılık gelen kaynak ücretsiz sunulmalıdır. Lisans metni esastır.

## Professional ve Enterprise

| Ürün | Mevcut durum | Lisans ve dağıtım hedefi |
| --- | --- | --- |
| Community | v0.9.0-beta.1 araştırma betası; mevcut bilimsel özellikler ve nötr sezon CSV dışa aktarımı | AGPL-3.0-only, ücretsiz dağıtım hedefi |
| Professional | Özel, bağımsız ekonomik fizibilite ve PDF raporlama prototipi | Yetkili hak sahibinin ayrı ticari sözleşmesi; henüz yayımlanmadı |
| Enterprise | Kurumsal entegrasyon, barındırılan hizmetler ve kurumsal destek planı | Ayrı kurumsal sözleşme; henüz uygulanmadı |

Professional prototipi kullanıcı tarafından girilen fiyat, maliyet, alan ve verim üzerinden düşük/temel/yüksek senaryoları, gelir-gider, başabaş ve net marj hesaplarını üretir; CSV ve PDF çıktısı verir. Community ile nötr CSV dosyası üzerinden çalışır; Community kodunu içe aktarmaz veya ona bağlanmaz. Otomatik piyasa verisi, optimizasyon motoru, ücret tahsilatı, lisans doğrulama sistemi ve bağımsız ticari masaüstü arayüzü henüz yoktur. Prototipin özel geliştirme kaynakları ve ticari CI iş akışı Community kaynak ve ikili dağıtım arşivlerinden hariç tutulur. Ticari ürünün ayrı özel depoya taşınması planlanmaktadır; bu belge yeni bir uzak depo oluşturulduğunu veya ticari satışın başladığını belirtmez.

 Ayrı süreç, CSV değişimi veya HTTP API tek başına AGPL kapsamından muafiyet garantisi değildir; türev/birleşik eser niteliği ve bağımlılıklar hukukçu tarafından değerlendirilir. AGPL kapsamındaki birleşik kod kapalı dağıtılacaksa ilgili bütün hak sahiplerinden alternatif ticari lisans alınır. AGPL hakları olan kullanıcıların mevcut özellikleri kullanması veya değiştirmesi engellenmez.

## Çift lisanslama
Sahip, yalnız gerekli tüm hakları elinde tuttuğu kod için ayrıca ticari lisans sözleşmesi sunabilir. Fiyatlandırma, garanti, destek ve dağıtım hakları müşteri sözleşmesinde belirlenir. Bu belge bir ticari lisans teklifi veya imzalanmış sözleşme değildir. Dış katkıların CLA ile açıkça yetkilendirilmesi veya ayrı tutulması gerekir. [CLA politikası](CLA_POLICY.md) tek başına imzalanmış veya hukukça onaylanmış bir hak devri/lisans sözleşmesi değildir. Ücretli dağıtımdan önce kod, bağımlılıklar, veri ve görseller için haklar teyit edilmelidir. Üçüncü taraf lisansları saklıdır.

## Kamuya dağıtım
Community yayını, yalnız güncel AGPL-3.0-only kaynak anlık görüntüsünü içeren yeni ve bağımsız bir depo üzerinden yapılır. Özel geliştirme deposunun geçmişi, eski taslakları ve ticari kaynakları kamuya açılmaz. Temiz Community aktarımı [yayın kılavuzunda](COMMUNITY_RELEASE.md) açıklanır. Kaynak arşivinden dışlama, özel geliştirme deposunun tamamını Public yapmayı güvenli kılmaz. Ayrı ticari lisans yalnız yetkili hak sahibinin yazılı sözleşmesiyle verilebilir.

## Kaynak ve veri
Her release aynı commit'ten AgroHarita-Source.zip ve ikili ZIP sağlar. Üçüncü taraf veri/görsel/marka hakları NOTICE.md'dedir. EOX 2024 ticari kullanıma uygun kabul edilmez; ayrı izin veya uygun lisanslı görüntü gerekir. Veri paketleri yazılım lisansıyla otomatik lisanslanmaz.

Referanslar: https://www.gnu.org/licenses/agpl-3.0.html ; https://www.gnu.org/licenses/gpl-faq.html .
