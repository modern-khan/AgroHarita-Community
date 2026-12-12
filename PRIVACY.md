# Gizlilik / Privacy

AgroHarita Windows masaüstü beta uygulamasının temel analizleri yerelde, çevrimdışı çalışır. Uygulama tarafından kullanıcı hesabı, telemetri veya otomatik veri yüklemesi amaçlanmaz. Veriye erişim rehberindeki bağlantılar tıklandığında tarayıcı açılır. Veri hazırlama betikleri (buildings.py ve open_area.py) ayrı çalıştırılır ve sağlayıcıya ağ isteği gönderebilir. GitHub da kendi hizmet koşullarına tabidir.

Koordinatlar, bina yerleşimi, pH ve saha ölçümleri kişiye/işletmeye bağlanabilir. .agroparsel, CSV ve crops.local.json gibi yerel dosyaları paylaşmadan önce denetleyin. Kullanıcı bu dosyaların yedeklenmesi ve silinmesinden sorumludur. Hata bildirimine gerçek parsel koordinatı, özel dosya yolu, erişim anahtarı veya kişisel ölçüm eklemeyin. Örnek için sentetik demoyu kullanın.

Core desktop analysis is local and offline; no user account or intentional telemetry. Separate data-preparation tools may contact providers. Parcel, CSV and catalogue files may contain sensitive information; redact before sharing. This notice describes the current intended implementation, not a certified privacy audit.
