# AgroHarita Ankara

İlk kurulum için [başlangıç kılavuzunu](README.md) izleyin. **acikveri.bat** [Ankara’nın 25 ilçesini](docs/VERI_ERISIMI.md), **demo.bat** sentetik örneği, **ankara.bat** harici bir paketi açar. Aşağıdaki koordinatlar, çözünürlükler ve kaynaklar tam Ankara paketine aittir. Demoda yalnızca küçük bir örnek alan vardır.

## Veri paketi yöneticisi

Community dağıtımındaki Ankara açık verisi AcikVeri.bat ile doğrudan açılır. Başka bir il veya harici paket için:

1. **Baslat.bat** dosyasını çalıştırıp Bilgisayarımdaki bir il paketini aç seçeneğini seçin veya açık uygulamada **Veri paketleri** düğmesine basın.
2. Klasör kullanacaksanız **Yerel klasör aç** ile `grids.json` ve `terrain.bin` dahil gerekli dosyaları içeren klasörü seçin.
3. ZIP kullanacaksanız yayıncının güvenilir bir kaynaktan sağladığı 64 karakterlik SHA-256 değerini **ZIP SHA-256** alanına girin. **ZIP içe aktar** ile arşivi seçin.
4. Uygulama arşivin ve manifestteki dosyaların özetlerini/boyutlarını, dosya adlarını ve temel paket yapısını denetler. Başarıyla doğrulanan paket `%LOCALAPPDATA%\AgroHarita\packages` altında ayrı klasöre kurulur; önceki paket değiştirilmez. İçe aktarım sırasında **Kapat / iptal** ile işlemi iptal edebilirsiniz.
5. Kurulu paketi listeden seçip **Seçili paketi aç** düğmesine basın. İl değişiminde yeni uygulama süreci açılır. Önce kaydedilmemiş parsel çalışmalarınızı saklayın.

SHA-256 dosya bütünlüğünü gösterir; veri lisansını, yayıncı kimliğini veya bilimsel doğruluğu tek başına ispatlamaz. Otomatik internetten indirme ve imzalı paket kataloğu henüz yoktur. Gerçek verinin hazırlanması için [veri kılavuzu](docs/VERI.md) ve [çekirdek paket akışı](docs/COMMUNITY_RELEASE.md).

## Konum ve dönem seçme

Harita Ankara ilinin tamamıyla açılır. Enlem ve boylamı ondalık derece olarak girip **Konuma git** düğmesine veya Enter tuşuna basın. Nokta ve virgül kabul edilir. **Dağyaka** referans noktasını seçer. **Tüm Ankara** il görünümüne döner. Dar pencerelerde araçları **Konum**, **Yetiştirme** ve **Katmanlar** düğmeleriyle açıp kapatabilirsiniz.

Haritaya tıklayarak noktayı sabitleyin. Tekerlekle yakınlaştırın, sürükleyerek gezinin. Klavye odağı haritadayken ok tuşlarıyla komşu arazi hücresini seçin, + ve − tuşlarıyla ölçeği değiştirin. **Seçimi kaldır** veya Esc ile fareyi izleyen önizlemeye dönün. Nokta sekmesindeki koordinatlar hesapta kullanılan hücrenin merkezini gösterir.

## Sonuçları nasıl okumalısınız?

AgroHarita çevrimdışı bir ön eleme ve senaryo aracıdır. Puan yüzde başarı olasılığı vermez. Ankara parsellerinde, modelin kurulmasından bağımsız hasatlarla yapılmış bir doğrulaması yoktur.

**Dağyaka** işareti ESA WorldCover 2021’e göre yapılaşmış bir hücrede kalıyor. Yakın örnek için **Yakındaki tarlayı göster** düğmesini kullanın. Kendi araziniz için parsel içinden bir noktaya tıklayın. Kalıcı su ve yapılaşmış hücreler puanlanmaz. Diğer örtü sınıflarında sonuç varsayımsaldır. Bahçeler, ormanlar ve meralar bu grupta yer alabilir. Arazi kullanım izni ve ekilebilirlik ayrıca değerlendirilmelidir.

**pH ölçümü** yalnızca sabitlediğiniz yaklaşık 30 m’lik arazi hücresine uygulanır. Konumu değiştirdiğinizde ölçüm devreden çıkar. Geniş görünümde haritanın örneklediği hücreyle tıkladığınız hücre farklı olabilir. Nokta hesabı tıkladığınız hücreden yapılır. Tarla sınıfında eksik toprak özellikleri aynı sınıftaki yakın kaynak komşularından tamamlanabilir. Noktada bu özellikler belirtilir.

**Nokta**, en az 35 puan alan en fazla altı aktif adayı gösterir. **Tüm puanları karşılaştır** seçili dönemde puanlanan bütün ürünleri, 35 puanın altındakiler dahil, listeler. Takvim dışındaki veya dinlenmedeki ürünler bu dönem için sıralanmaz. **ET %**, sezon su talebinin karşılanan payıdır. Varsa yerel kg/da değeri sezonun tamamına aittir. **Kısıt** en düşük bileşeni belirtir. Ana puanlar eşitse dört bileşenin geometrik ortalaması 100 üzerinden tam sayıya yuvarlanarak karşılaştırılır. İki puan da eşitse ürünler aynı sırayı paylaşır. Birinci gruptaki ürünler kimliklerine göre listelenir.

Otomatik seçimde hiçbir aday eşiği geçmezse su dengesi ve 3B parsel için **Ürün** kutusundan bir bitki seçin. Karşılaştırmadaki bir satıra çift tıklayarak da ürünü haritada açabilirsiniz. **Yıllık grafikler** ürün seçmeden iklim bilgilerini gösterir.

### Haritadaki bitki renkleri

**Harita → Ürün renkleri** seçeneği en yüksek puanlı adayları gösterir. Dar pencerede önce **Katmanlar** düğmesini açın. İki ortak birinci varsa iki renk aynı genişlikte çizgilerle dönüşümlü gösterilir. Daha kalabalık gruplar ortak renkle taranır. **Renkler** sekmesinde bir bitki seçerseniz ortak birinci olduğu hücrelerde onun rengi öne çıkar. Bu tercih puanı ve alan paylaşımını değiştirmez.

**Noktalı alanlarda** tek birincinin üstünlüğü hassastır. Test, geçerli pH ile bu değerin 0,1 ve 0,3 birim üstünü ve altını dener. Birinci bu beş denemeden birinde 35 puanın altına iner veya diğer adayları en az bir puan farkla geçemezse işaretlenir. İşaret bulunmaması yalnızca bu testin geçildiğini gösterir. Test bir hata payı vermez.

**Alan özeti** ortak birinciler arasında her örneğin payını eşit böler. **Renkler** sekmesi çizilen renklerin paylarını verir. Yüzdelerin paydası görünümde örneklenen tüm il içi hücrelerdir. Eksik, yapılaşmış, kalıcı su, dönem dışı ve 35 puan altındaki hücreler bitki payı almaz. Alan özetindeki ET %, ilgili ürünün birinci olduğu örneklerin basit ortalamasıdır. Tek ürün seçildiğinde tüm puanlanan örnekler kullanılır. Ekran boyutu ve yakınlaştırma örneklemeyi değiştirir.

## Puanın hesabı

Puan, sıcaklık, pH, eğim ve su bileşenlerinin en düşüğünün 100 katıdır. Böylece bir bileşendeki sıfırı diğerleri örtemez. **S1 ≥ 75, S2 ≥ 55, S3 ≥ 35, N < 35** bu uygulamanın ön eleme eşikleridir. Bunların ve minimumu kullanma tercihinin yerel doğrulaması yoktur.

- Sıcaklık ve pH, katalogdaki iki ideal sınır arasında tam puan alır. İdeal sınırlarla dış sınırlar arasında doğrusal düşer. Dış sınırlarda sıfır olur. Sezon sıcaklık puanı, aylık tepkilerin aktif gün sayısıyla ağırlıklı ortalamasıdır. Kışlık tahılda aylık ortalamanın 2 °C veya altında olduğu aylar ısı puanına katılmaz. O aylarda su dengesi sürer.
- Çok yıllık bitkide dış ortamın aralık–şubat günlük minimumlarının ikinci yüzdeliği katalogdaki soğuk sınırının altındaysa sıcaklık puanı sıfırlanır. Eğimin katalog sınırını aşması da puanı sıfırlar. Bunlar ihtiyatlı eleme kurallarıdır. Çeşit, teraslama veya sera ısıtmasıyla koruma varsayılmaz.
- Su puanı sezonun ET oranı ve bağıl verim tepkisinden düşük olanıdır. Ay seçilirse ayrıca o ayın sıcaklık uygunluğu ve ET oranı değerlendirilir. İyi bir ay sezonun kritik kısıtlarını ortadan kaldırmaz.
- Azot, organik karbon, katyon değişim kapasitesi, bakı ve topografik ıslaklık indisi ayrı göstergelerdir. Toplam azottan bitkiye yarayışlı azot veya gübre ihtiyacı çıkarılmaz. Kalibre edilmemiş katsayılarla hasat çarpılmaz. Rüzgâr, nem ve güneş ayrı gösterilir. Su talebinde CHELSA’nın Penman–Monteith ile hesapladığı potansiyel evapotranspirasyon kullanılır. Yerel, ölçülmüş referans ET değerine eşit olduğu garanti edilmez. [CHELSA değişken tanımları](https://www.chelsa-climate.org/datasets/chelsa_climatologies)

## Su dengesi, sera ve kg/da

Bir noktayı ve ürünü seçip **Su, kg/da ve hassas dönemde don** düğmesini açın. **Sezon ve referans** sayfasında toprak ve yağış varsayımlarını değiştirebilirsiniz. **Ayarları uygula** ile etkinleştirin. Su varsayımları o oturumdaki bütün haritayı etkiler.

1. Kök deposu (mm), bir metre toprakta tarla kapasitesi ile solma noktası arasındaki kullanılabilir su (mm/m) ve etkin kök derinliği (m) çarpımıdır. Başlangıçta 120 mm/m, %50 doluluk ve ayda 4 eşit yağış olayı seçilidir. Bunlar örnek değerlerdir. Varsayılan sabit takvimde kök derinliği sezon boyunca sabittir; dinamik mod yıllıklarda değişir.
2. Aylık yağış normali ayın içine eşit aralıklarla dağıtılır. Her olayın yüzey akışı, GCN250 eğri numarası ve ortalama ön nem koşuluyla ayrı hesaplanır. Kalan su depoya girer. Kapasite fazlası drene olur. Kar, kapiler yükselme ve değişken ön nem modellenmez. [Olay bazında eğri numarası yöntemi](https://www.hec.usace.army.mil/confluence/hmsdocs/hmstrm/canopy-surface-infiltration-and-runoff-volume/infiltration/scs-curve-number-loss-model)
3. Günlük talep, aylık potansiyel ET’nin günlük ortalaması ve gelişme evresindeki Kc çarpımıdır. Günlük p eşiği talebe göre ayarlanır. Depo kritik düzeyin altına indiğinde tek Kc yaklaşımında ET, su stresi katsayısı Ks ile azalır. **Sulu tarım** stres oluşmasını önleyecek net suyu ekler. Sulama randımanı ve kaynak sınırı hesaba katılmaz. [FAO-56, bölüm 8 ve tablolar 19, 22](https://www.fao.org/4/x0490e/x0490e0e.htm)
4. Bağıl sezon verimi `Ya/Ym = 1 − Ky × (1 − ETa/ETm)` ile hesaplanıp 0–1 arasına sınırlanır. **kg/da** için aynı yer, ürün, çeşit, üretim ortamı ve takvimde su stresi olmadan ulaşılabilir yerel verimi (Ym) girin. Bu değer yalnızca o oturumda ilgili hücre, ürün, pH ve ortam için kullanılır. Su açığı %50’yi aşarsa, kritik kısıt varsa veya Ym girilmemişse mutlak verim gösterilmez. %50 sınırı aşırı tahminleri engellemek için seçilmiş bir uygulama kuralıdır. Tam sulamada hesap girilen Ym değerine eşittir. [FAO-66, su ve verim ilişkisi, tablo 1](https://www.fao.org/4/i2800e/i2800e02.pdf)

**Suya duyarlılık** tablosu, diğer koşulları sabit tutarak toprak deposunu, ilk doluluğu ve ay içindeki yağış sayısını değiştirir. Tane mısırda FAO katsayısını (1,25) Ankara deneyindeki katsayıyla (0,96) karşılaştırır. Bu tek deney tüm ilin veya günümüzdeki çeşitlerin doğrulaması sayılamaz. [Yıldırım ve Kodal, 1998](https://journals.tubitak.gov.tr/agriculture/vol22/iss1/10/)

**Sera senaryosu** doğrudan yağışı keser ve sıcaklık farkını aktif aylara uygular. Başlangıç +2 °C ve %80 ışık geçirgenliğidir. İçeri ulaşan kısa dalga ışınım toplamı günlük MJ/m² olarak gösterilir. Işığın hasada bire bir aktarıldığı varsayılmaz. Sera için ayrı bir yerel Ym girin. Sera su talebi dış PET × Kc × (0,35 + 0,65 × geçirgenlik) ile yaklaşık hesaplanır; enerji dengesi çözülmez. Havalandırma, gece sıcaklığı, ısıtma, CO₂, çeşit ve sezon uzaması modellenmez. Kg/da farkı iki referansa ve su açığına bağlıdır. Ticari sera uygunluğu veya kârlılık puanlanmaz.

## Dinamik fenoloji ve kök gelişimi

1. Haritada geçerli bir nokta sabitleyin ve ürünü seçin.
2. **Su, kg/da ve hassas dönemde don → Sezon ve referans** sekmesine gidin.
3. **Dinamik GDD / kök / Kc (deneysel, tüm harita)** kutusunu işaretleyin ve **Ayarları uygula** düğmesine basın. Pencereyi kapattığınızda harita yeni ayarlarla hesaplanır.
4. Sezon raporundan aktif gün sayısı, GDD, termal tamamlanma, kök su girişi, su talebi ve bütçe farkını okuyun. Mod değiştiğinde yerel referans verimi ayrıdır; gerekiyorsa yeni referansı girip tekrar uygulayın.
5. Eski hesaplara dönmek için aynı kutuyu kaldırıp ayarları uygulayın.

GDD, günlük ortalama sıcaklığın taban sıcaklığını aşan kısmının toplamıdır: `GDD = Σ max(0, Tmean − Tbase)`. Katalog evre süreleri termal gelişim oranlarına çevrilir; kök derinliği ve Kc bu evrelere göre değişir. Kök genişledikçe yeni toprak bölgesinden başlangıç doluluğu oranında su bütçesine giriş olur. Hedef GDD erken tamamlanırsa sezon sona erer; katalog süresinde tamamlanmazsa termal puan tamamlanma oranıyla sınırlandırılır ve mutlak verim raporlanmaz.

Varsayılan grup tabanları kışlık tahılda 0 °C, yazlık yıllıklarda 10 °C, diğer yıllıklarda 5 °C; ilk kök derinliği maksimumun %20'sidir. Bu değerler ve GDD hedefleri ölçülmüş çeşit parametreleri değildir. `crops.local.json` dosyasındaki isteğe bağlı `gdd_base_c`, `gdd_target` ve `initial_root_fraction` alanları ile özelleştirilebilir. Dosyayı değiştirmeden önce uygulamayı kapatıp yedekleyin. Çok yıllık bitkiler ana motorda sabit takvimi kullanır. Vernalizasyon, fotoperiyot, yüksek sıcaklık üst eşiği ve dormansi çözülmez.

**Kök gelişimi / toprak** sekmesi, kullanıcı tanımlı FC, WP ve Ks ile ayrı bir hidrolik senaryo çalıştırır; bu sekmedeki girdiler ana haritayı değiştirmez. Ana motor SCS-CN yaklaşımını korur. [Ayrıntılı yöntem ve varsayımlar](docs/BILIMSEL_GELISTIRME.md).

## Akış, nem ve don

**35 mm ek yağış** sekmesinde açık tarla sezonuna tek olay eklenir. Üstten gelen katkı olmadan ve seçilen yayılma oranıyla iki ayrı su dengesi hesaplanır. Gelen m³, alıcı HydroSHEDS hücresinin yerel alanıyla mm’ye çevrilir. Olaylık sızma sınırından yerel sızma çıkarıldıktan sonra kalan kapasite üstten gelen suya ayrılabilir. Kök deposunu aşan su drene olur. Hacimsel nem farkı, depolama farkının kök bölgesi kalınlığına bölünmesiyle bulunur. Bu karşılaştırma il haritasını değiştirmez. Yukarı havzada yeniden sızma ve il dışından giriş, gelen hacim hesabında yoktur.

**3B parsel** açık tarla sezonunun ortasına tek yağış ekler. Yerel kayıplar ve çatı akışı eğim boyunca yönlendirilir. Azami sızma kapasitesi dolmamış hücreler gelen suyu alabilir. Hesap dışı alana ulaşan su ayrıca sayılır. 1 m² gösterim yaklaşık 30 m yükseklik verisinin enterpolasyonudur. Gölge hesabındaki %30 dağınık ışık payı bir varsayımdır. Işınım verisi eksikse bu katman bej görünür. Yerel verim referansı varsa sonuç yalnızca geçerli olduğu hücrede gösterilir.

### 3B parselde doğrusal olmayan ışık-verim tepkisi

Bir ürün seçip **3B parsel** ekranını açın; nesnelerin boyutlarını ve konumlarını düzenleyerek gölge senaryosunu yeniden hesaplatın. Işınım katmanındaki bağıl ışık oranını, hücre bilgisiyle birlikte inceleyin. Su talebi `ET0 × Kc × (0,35 + 0,65 × f)` ile yaklaşık ölçeklenir; burada f gölgesiz koşula göre 0–1 ışık oranıdır. Yerel gölgesiz referans verim ile FAO su tepkisi, normalize üstel ışık çarpanı `L(f) = (1 − exp(−α f)) / (1 − exp(−α))` üzerinden birleştirilir. α = 0 doğrusal limittir. L(0) = 0, L(1) = 1.

| Senaryo grubu | Varsayılan α |
| --- | ---: |
| Mısır, ayçiçeği, aspir, kavun, karpuz | 0,75 |
| Diğer ürünler | 1,50 |
| Marul ve ıspanak | 2,50 |

Yerel katalogda `light_saturation` (0–8) ile değer değiştirilebilir. Bunlar bitki grubu varsayımlarıdır; PAR, fotosentez veya hasat ölçümleriyle kalibre edilmiş değildir. Dinamik modda olgunluk sonrası olay için kök deposu hesaplanmaz; eksik termal tamamlanmada kg/da gösterilmez.

**Farklı kaydet** ile kaydedilen yeni parseller veri modunu saklar. Demo parsellerini demoda, Ankara parsellerini Ankara modunda açın. Eski kayıtlarda mod bilgisi bulunmadığı için konum ve girdileri kontrol edin. Bina dizini yoksa yine elle nesne ekleyebilirsiniz.

**Yıllık grafikler** aylık senaryo kök suyunu, net sulamayı ve ET’yi bölgesel tarihsel nemden ayrı gösterir. **Hassas dönemde don** sayfasında çeşidinizin çiçeklenme veya fide dönemini ve sıcaklık eşiğini seçin. Gösterilen oran 1991–2020 döneminde en az bir gün dış hava minimumu eşiğe inen veya altında kalan yılların payıdır. Don haritası ortak birincilerden en yüksek sıklığa sahip ürün takvimini kullanır. Bu yüzde hasar veya sera içi don olasılığı vermez. [FAO, don zararı ve kritik sıcaklıklar](https://www.fao.org/4/y7223e/y7223e0a.htm)

## Ek senaryolar ve CSV aktarımı

- **Monte Carlo** sekmesinde örnek sayısını ve girdi aralıklarını ayarlayın; yağış/PET korelasyonu -%100 ile +%100 arasındadır. **Simülasyonu çalıştır** ile başlatın, gerekirse **İptal** düğmesini kullanın. P05/P50/P95 senaryo yüzdelikleridir, istatistiksel güven aralığı veya hasat olasılığı değildir.
- **Günlük / saatlik hava** sekmesinde ekim yılını ve CSV dosyasını seçin. **Saha doğrulaması** gerçek il paketi gerektirir; geçerli tahminlerde koşullu hata, hariç örneklerde neden ve kapsama raporlanır. CSV biçimleri [bilimsel yöntem belgesinde](docs/BILIMSEL_GELISTIRME.md) açıklanmıştır.
- **Analiz CSV dışa aktar** düğmesi için haritada nokta sabitleyin, hesaplamanın tamamlanmasını bekleyin ve CSV dosyasını kaydedin. Ürün kimliği, koordinat, açık tarla/sera, sulama, puan, ET, varsa sezon verimi ve veri türü aktarılır. Boş verim sıfır değildir. Dinamik/sabit model tercihini raporla birlikte ayrıca kaydedin; mevcut CSV'de bu mod için ayrı sütun yoktur. Koordinatları paylaşmadan önce kontrol edin.

## Katalog ve kaynaklar

Katalogda `root_source` kök ve p için FAO-56 tablo 22 veya benzer ürün grubunu gösterir. Aronya, hünnap, lavanta, dut, incir, tritikale ve ayvada benzer grup kullanılır. `ky_source` alanı FAO-66 tablo 1 ile eşleştirilmeyen katsayıları senaryo olarak işaretler. Kışlık buğday için tablo 1’deki 1,05 seçilmiştir. Aynı raporun tablo 2’sinde 1,00 da yer alır. Kc, takvim ve ekolojik sınırlar çeşide ve yöreye göre sınanmalıdır. [FAO-56, Kc tabloları](https://www.fao.org/4/x0490e/x0490e0b.htm)

Katalogdaki 37 ürün arasında Ankara'da üretimi kayıtlı yulaf, tritikale, yeşil mercimek, aspir, kuru soğan, havuç, iceberg marul, ıspanak, kavun, karpuz, taze fasulye, vişne, kiraz, ayva, çekirdekli sofralık üzüm ve böğürtlen yer alır. Bu 16 ürünün karşılaştırma değeri, Ankara'nın 2024 üretimi (ton) × 10 / ilgili ürünün alanı (dekar) ile t/ha olarak hesaplandı. Katalogda sonuç iki ondalığa yuvarlanır. Örneğin havuç için 159.917 ton ve 28.820 dekar, 55,49 t/ha verir. Bu ortalama, kg/da hesabına girmez. Diğer 21 ürünün önceki katalog değerleri de yalnızca karşılaştırma içindir. Böğürtlenin referansı yalnızca 17 dekarlık üretime dayanır. [Ankara İl Tarım ve Orman Müdürlüğü, 2025 Yıl Sonu Çalışma Raporu, tablolar 7–9](https://ankara.tarimorman.gov.tr/Lists/SolMenu/Attachments/118/2025%20Y%C4%B1l%20Sonu%20%C3%87al%C4%B1%C5%9Fma%20Raporu.pdf)

- Yükseklik, eğim ve bakı yaklaşık 30 m hücrelerde örneklenir. Uydu görüntüsü yaklaşık 10 m piksel aralığına kadar açılır. Uygulama arazi dosyasını belleğe eşler ve uydu görüntüsünü görünen karolardan oluşturur.
- 0–30 cm üst toprak için pH ve organik karbon OpenLandMap verisidir. Azot ve katyon değişim kapasitesi SoilGrids'in 0–5, 5–15 ve 15–30 cm tahminlerinin kalınlıkla ağırlıklı ortalamasıdır. Bu girdiler tahmin haritalarından gelir. [OpenLandMap](https://essd.copernicus.org/articles/18/989/2026/) · [SoilGrids](https://maps.isric.org/soilgrids.html)
- İklim aylık normalleri CHELSA 1981–2010, yaklaşık 1 km. Don ve üç katmandaki nem ERA5-Land 1991–2020, Ankara’da yaklaşık 8,5 × 11 km. Yakınlaştırma bu verilerin ölçüm duyarlılığını artırmaz.
- 3B parseldeki bina ayak izleri Microsoft Global ML Building Footprints verisidir. Her hesapta parsel çevresindeki kayıtlar seçilir. Haritada bina bulunmaması sahada yapı bulunmadığını doğrulamaz. Yüksekliği bilinmeyen yapılar için varsayımı senaryoda değiştirebilirsiniz. Kaynak © Microsoft, CDLA Permissive 2.0. [Bina verisi](https://github.com/microsoft/GlobalMLBuildingFootprints)

İl sınırı, uydu görüntüsü, topografya ve bilimsel veri katmanlarının kaynakları `data/Kaynaklar.md` içinde listelenir. Uydu mozaiği CC BY-NC-SA 4.0 lisanslıdır. [EOX lisansı](https://cloudless.eox.at/license-non-commercial)
