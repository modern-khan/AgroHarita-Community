# AgroHarita Community · v0.9.0-beta.2 (yayın adayı)

> Beta.2 henüz yayımlanmamışsa aşağıdaki doğrudan indirmeler yayımlanmış beta.1 içindir; [Releases](https://github.com/modern-khan/AgroHarita-Community/releases) sayfasından sürümü kontrol edin.

**Türkçe** · [English](README.en.md) · [Windows paketi](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/AgroHaritaAnkara-Windows-x64.zip) · [Kullanım kılavuzu](Kullanim.md) · [Veri kaynakları](data/Kaynaklar.md) · [Veriye erişim](docs/VERI_ERISIMI.md)

Ankara’da seçtiğiniz bir konumda **37 tarım ürününü** sıcaklık, su, toprak pH’ı ve eğim açısından karşılaştırın. Aynı noktada sulamanın ve sera koşullarının sıralamayı nasıl değiştirdiğini inceleyin. Uygulama Windows’ta çevrimdışı çalışır.

> **25 ilçenin tamamını çevrimdışı açın.** Windows paketini çıkarıp **AcikVeri.bat** dosyasını çalıştırın. Ankara il sınırı içinde bir nokta seçebilir veya koordinat girebilirsiniz. Hazır açık veri için ayrı indirme ve hesap gerekmez. [İçerik, kapsam ve kaynaklar](open-data/README.md) · [Diğer katmanlara erişim](docs/VERI_ERISIMI.md)

![Ürün renkleri açıkken sentetik arazide bir noktanın konumu, akış yolu ve en yüksek puanlı altı ürün](docs/preview.png)

*Demo görünümü. Renkler birinci sıradaki ürünü, çizgiler ortak birinciliği, noktalar sıralamanın yakın puanlara veya küçük pH değişikliklerine duyarlı olduğunu gösterir.*

## Başlarken

**Windows 10 veya 11 x64** ve **.NET Framework 4.8** gerekir. Arayüz Türkçedir. Demo ve hazır Ankara paketiyle çalışmak için Python veya API anahtarı gerekmez.

| Amacınız | Nasıl başlarsınız? |
| --- | --- |
| Derlemeden denemek | [Windows x64 ZIP’ini indirin](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/AgroHaritaAnkara-Windows-x64.zip) (yaklaşık 736 MB). [SHA-256 değerini doğrulayın](docs/INDIRME.md). Arşivin tamamını yazılabilir bir klasöre çıkarıp **AcikVeri.bat** dosyasını çalıştırın. |
| Kaynak koddan çalıştırmak | Depoyu klonlayın veya **Code → Download ZIP** ile indirip çıkarın. Proje klasöründeki **acikveri.bat** dosyası Windows’un C# derleyicisini kullanır ve uygulamayı açar. |
| Kendi Ankara verinizi açmak | **Ankara.bat** dosyasını çalıştırın. Klasör seçicisi açıldığında `grids.json` ile `terrain.bin` dosyalarını içeren klasörü seçin. [Dosya düzeni ve veri hazırlama](docs/VERI.md) |

[Beta sürümünden](https://github.com/modern-khan/AgroHarita-Community/releases/tag/v0.9.0-beta.1) Windows paketini, [kaynak kodunu](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/AgroHarita-Source.zip) ve [SHA-256 listesini](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/SHA256SUMS.txt) oturum açmadan indirebilirsiniz. Diğer çalışma seçenekleri için **Baslat.bat** dosyasını açın.

Ankara paketinin yolunu doğrudan da verebilirsiniz. Örneğin iki proje klasörü yan yanaysa PowerShell’de `.\ankara.bat "..\AgroHaritaAnkara\data"` komutunu çalıştırın. Sürekli aynı veri klasörünü kullanıyorsanız `AGROHARITA_DATA` ortam değişkenini bu klasöre ayarlayabilirsiniz.

## İlk karşılaştırmanızı yapın

1. Demoda **Dağyaka** düğmesine basın. **Ürün renkleri** ile **Sulu tarım** seçeneklerini açın ve bir noktaya tıklayın.
2. **Nokta** sekmesinde ilk altı adayın **Kısıt** sütununa bakın. Sulamayı kapatıp aynı noktadaki sıralamanın ve su talebinin karşılanan payının nasıl değiştiğini inceleyin.
3. **Dönem** menüsünden bir ay seçin. **Yıllık grafikler** ile diğer ayları, **Don haritası** ile dış ortamda seçilen sıcaklık eşiğine ulaşılan yılların oranını inceleyin.
4. **Sera senaryosu** ile sıcaklık farkını ve ışık geçirgenliğini değiştirin. **3B parsel** açık tarlada tek bir yağış olayından sonra çatı ve arazi akışını gösterir.

Ankara haritasında Dağyaka işareti, 2021 arazi örtüsünde yapılaşmış bir hücreye düşer. Yakında puanlanabilen bir örnek için **Yakındaki tarlayı göster** düğmesini kullanın.

## Sonuçları yorumlarken

| Gösterge | Nasıl okunur? |
| --- | --- |
| **Uygunluk · 0–100** | Sıcaklık, su, pH ve eğim puanlarının en düşüğüdür. Nokta ekranı en az 35 puan alan en fazla altı adayı gösterir. **Tüm puanları karşılaştır** ile eşik altındaki aktif ürünleri de görebilirsiniz. |
| **ET %** | Sezonluk su talebinin karşılanan payıdır. Tam sulamada model, su kaynağının yeterli olduğunu varsayar. |
| **Verim · kg/da** | Aynı koşullarda su stresi olmadan ulaşılabilen yerel verimi girmeniz gerekir. Kritik kısıt varsa, su açığı %50’yi aşarsa veya dinamik modda termal hedef tamamlanmazsa sonuç gösterilmez. |
| **Don sıklığı** | Gerçek pakette 1991–2020 arasında en az bir eşik olayı görülen yılların payıdır. Ürünün hasar olasılığını veya sera içi sıcaklığı ölçmez. |

**Modelin sınırı** · Uygunluk puanı hasat miktarını veya başarı olasılığını vermez. Model bağımsız parsel hasatlarıyla doğrulanmamıştır. Gerçek pakette arazi yaklaşık 30 m, iklim yaklaşık 1 km, don ve toprak nemi yaklaşık 9 km ölçeğindedir. Yakınlaştırma gözlemlerin çözünürlüğünü artırmaz.

[Yöntem ve varsayımlar](Kullanim.md) · [Katmanların kaynakları](data/Kaynaklar.md) · [37 ürünün parametreleri](data/crops_tr.json)

## Geliştirme ve doğrulama

Uygulamayı kapatıp kaynak klasöründe PowerShell açın. Aşağıdaki veri yolu, iki proje klasörünün yan yana olduğu örneğe aittir.

| Komut | Sonuç |
| --- | --- |
| `.\build.bat` | `bin\` altında uygulamayı derler, açık verinin bütünlüğünü doğrular ve sentetik örneği oluşturur. |
| `.\test.bat` | Açık pakette 25 ilçe kontrol noktasını ve 20.000 tarla hücresini sınar. Harita, don, su dengesi, sıralama ve parsel testlerini çalıştırır. |
| `.\test.bat "..\AgroHaritaAnkara\data"` | Ayrıca Ankara paketindeki 20.000 tarla hücresini ve bilinen kontrol noktalarını sınar. |
| `.\tools\package.ps1` | Derleme ve testlerden sonra taşınabilir ZIP’i `dist\` altında oluşturur. İçeriği denetler, ZIP’i açıp testleri tekrar çalıştırır. |

[Windows iş akışı](.github/workflows/windows.yml) her gönderim ve çekme isteğinde derleme ve test yapar. Gönderimlerde ayrı bir Windows makinesi ZIP’leri doğrular ve dört başlatıcıyı sınar. Ana dalda testleri geçen dosyalar yeniden derlenmeden taslağa taşınır. Eski özel il paketi ayrıca yerelde sınanır. [Katkı rehberi](CONTRIBUTING.md)

**Önceki sürümde ortak birincilikler neden önemliydi?** [Yerel testte](tools/ProductResultsCheck.cs) kullanılan 20.000 hücrenin 16.807’sinde sulamasız açık tarla senaryosunda buğday ve tritikale aynı en yüksek puanı aldı. Bu sayı yalnızca test örneklemini ve varsayılan ayarları kapsar. Bu sayı önceki yalnız minimum puan algoritmasına aittir. Yeni ikincil geometrik puan eşitlikleri ayırır; harita ve liste aynı sıralamayı kullanır.

[Bilimsel geliştirmeler: ışık–su–verim, saha CSV, Monte Carlo, sıralama ve meteoroloji CSV](docs/BILIMSEL_GELISTIRME.md)

## Yerel dosyalar ve kullanım hakları

- Uygulama katalog değişikliklerini çalıştırılabilir dosyanın yanındaki `crops.local.json` dosyasına yazar. Klasörü yenilemeden önce bu dosyayı yedekleyin. Testler her zaman depodaki kataloğu kullanır.
- `.agroparsel` kayıtları koordinat, yapı ve ölçüm bilgileri içerebilir. Bu dosyalar ve yaklaşık 1,37 GB’lık eski özel Ankara paketi Git dışında tutulur. Hata bildirirken ekran görüntülerindeki özel konumları gizleyin.
- Community Edition'ın proje sahibinin lisanslama hakkına sahip olduğu kodu [GNU AGPL v3](LICENSE) (AGPL-3.0-only) altında sunulur. [NOTICE](NOTICE) atıfları ve üçüncü taraf veri/varlık koşulları saklıdır. Veri sağlayıcılarının koşulları [kaynak kayıtlarında](data/Kaynaklar.md) yer alır. [CDLA Permissive 2.0](data/CDLA-Permissive-2.0.txt) Microsoft bina verisini kapsar.


## Bilimsel geliştirmeler

[Gölge, saha verileri, Monte Carlo, sıralama ve günlük hava verileri](docs/BILIMSEL_GELISTIRME.md)

[GDD/kök gelişimi, hidrolik toprak modeli, Sentinel-2 indeksleri ve Türkiye il paketleri](docs/GELISTIRME_6_9.md). Varsayılan sabit takvim korunur. Su dengesi → Sezon ve referans → **Dinamik GDD / kök / Kc** ile yıllıklarda ana harita yeniden hesaplanır; çok yıllıklar sabit modelde kalır. Özel hidrolik sekme ve Sentinel CSV ayrı senaryolardır. Yeni illerin gerçek verileri ayrıca hazırlanmalıdır.

## Yayın adayı

[Kurulum ve test](docs/YAYIN_KONTROL.md) · [Sürüm notları](CHANGELOG.md) · [Gizlilik](PRIVACY.md) · [Güvenlik](SECURITY.md) · [Haklar ve veri lisansları](NOTICE.md). Beta araştırma, eğitim ve ön değerlendirme içindir. Bağımsız saha doğrulaması ilk beta için önkoşul değildir. Sonuçlar kesin hasat veya sulama talimatı değildir. [Ankara açık veri kaydı](open-data/README.md) · [Community lisansı](LICENSE). [Ticari model ve lisans stratejisi](docs/LICENSING.md). Aynı Release içindeki AgroHarita-Source.zip ücretsiz edinilebilir.

## Beta.2 yenilikleri

Ankara açık veri ve AcikVeri.bat korunur. İsteğe bağlı dinamik fenoloji, doğrusal olmayan mikroparsel ışık-verim tepkisi, sera ET geçirgenlik düzeltmesi, korelasyonlu ve iptal edilebilir Monte Carlo, koşullu hata/kapsama analizi ve sınırlı mikroparsel önbelleği eklenmiştir. **Veri paketleri** ile harici il klasörü veya güvenilir SHA-256 değeriyle hakları teyit edilmiş çekirdek ZIP açılabilir; gömülü Ankara verisinin ayrı indirilmesi gerekmez. **Analiz CSV dışa aktar** noktasal sezon sonuçlarını kaydeder. Ticari modüller dağıtıma dahil değildir. Bu deneysel katsayılar saha verisiyle kalibre edilmemiştir. [Kullanım kılavuzu](Kullanim.md) · [Bilimsel yöntem](docs/BILIMSEL_GELISTIRME.md).
