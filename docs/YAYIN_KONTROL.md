# AgroHarita Community · v0.9.0-beta.2 (yayın adayı)

Beta.1 yayınlandı; dosyaları korunur. Beta.2 için derleme, açık Ankara regresyonu, temiz Windows VM, eşleşen ZIP/hash ve sahip onayı yeniden gerekir. Beta.2'nin testleri bu entegrasyon hazırlanırken henüz çalıştırılmadı.

## Kapsam ve dosyalar

Araştırma betası uygulama, katalog, Ankara açık verisi ve sentetik örnek içerir. [Dağıtım kaydı](../NOTICE.md) eski il paketini kapsam dışında bırakır. Bağımsız hasat doğrulaması tamamlanmadı.

- [x] Community kaynak ağacı önceki geliştirme geçmişinden ayrıldı.
- [x] Lisans AGPL-3.0-only olarak kaydedildi. Yazılım ve kaynak arşivi birlikte hazırlanıyor.
- [x] On arşivin SHA-256 değerleri sabitlendi. İdari sınır ayrı bir ODbL veritabanıdır. Eski geoBoundaries geometrisi, EOX, HydroSHEDS, OpenLandMap ve özel parseller dahil edilmedi.
- [ ] Kamuya açmadan önce ikon, görseller, katalog ve katkıların hak durumunu doğrulayın. Dış katkılarda [katkı politikasını](CLA_POLICY.md) izleyin.
- [ ] Hedef sürümün [Windows x64](https://github.com/modern-khan/AgroHarita-Community/actions/workflows/windows.yml) çalışmasında üç işin de geçtiğini ve taslağın doğru commit’i gösterdiğini doğrulayın.
- [ ] Windows 10/11 istemcilerinde farklı ekran ölçeklerini, salt okunur klasörü ve dosya seçicisindeki iptal işlemini elle deneyin.
- [ ] Yayımlanacak dosyaları ve geçmiş çıktıları hassas veriler için inceleyin. Sürümü yayımlamak ve görünürlüğü değiştirmek için depo sahibinin kararını bekleyin.

## Tek derlemeden dağıtım

Temiz bir Git çalışma klasöründe PowerShell ile `.\tools\package.ps1` çalıştırın. `dist` içinde `AgroHaritaAnkara-Windows-x64.zip`, `AgroHarita-Source.zip` ve `SHA256SUMS.txt` üretilir. [İndirme ve bütünlük kontrolü](INDIRME.md).

1. `test` derleme, regresyon, paket içeriği, kaynak arşivi, Python ve geçmiş taraması kontrollerini yürütür.
2. `clean-install` yeni bir Windows sanal makinesinde kaynak ağacını klonlamadan iki sağlama toplamını doğrular. Türkçe karakterli geçici bir dizinde `Baslat.bat` seçim ekranını, `AcikVeri.bat` ve `Demo.bat` ana penceresini ve `Ankara.bat` ile sentetik verinin il olarak reddedilmesini kontrol eder.
3. `draft-release` ana daldaki başarılı gönderimlerde aynı dosyaları tekrar derlemeden taslağa yükler. Yayımlanmış sürümün üzerine yazmaz. Elle başlatmada yalnız `draft_release` işaretlenirse taslak yenilenir. İş akışı kendi başına sürüm yayımlamaz.

## Gerçek Ankara verileriyle yerel sınama

Kişisel bilgisayarda mevcut il paketiyle `.\test.bat "..\AgroHaritaAnkara\data"` çalıştırın. [Kaynak doğrulaması](VERI.md) için özgün rasterler de gerekir. Yerel analiz, veri dağıtımı ve saha doğrulamasını ayrı değerlendirin. Arşiv aracı yalnız dağıtım hakları ayrıca incelenmiş paketlere yöneliktir. Bu Ankara paketi için `--rights-reviewed` beyanını kullanmayın.

## Beta.2 ek kontrolleri
- [ ] Ana motor GDD/kök/Kc, sera ET, ışık tepkisi, korelasyon/iptal, kapsama ve paket güvenliği testleri geçer.
- [ ] Ankara 25 ilçe, 20.000 hücre, dinamik mod nokta testleri ve dört başlatıcı temiz VM'de geçer.
- [ ] Beta.2 taslağının hedefi ve üç dosya doğrulanır; beta.1 değişmez. Ticari kaynak veya özel Git geçmişi dahil edilmez.
