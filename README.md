# My Perfect Holiday

Unity 6000.4.0f1 • Sunny Beach ve Palm Beach

`Assets/Holiday/SunnyBeach.unity` sahnesini açıp Play'e bas. Sahil ve karakterler Play sırasında kurulur. **Tools → My Perfect Holiday → Play Sunny Beach** aynı sahneyi başlatır. Game görünümünde 9:16 önerilir.

- WASD, ok tuşları veya sürükleme ile hareket et. ESC veya II oyunu duraklatır. Oyun sessiz başlar. Duraklatma menüsünde **Sesi aç** seçeneğini kullanırsan tercihin kaydedilir.
- İlk misafiri gişede kabul et. Gişe gelirini ve şezlongun yanındaki bahşişi topla. Turuncu işaretlerdeki üç işi istediğin sırayla tamamla.
- Satın alma noktalarında dur. İlk ödeme 0,42 saniye sonra başlar. Alanı terk edersen yatırdığın tutar korunur.
- Gölgelik 30, meyve barı 50, görevli 80, WC 90 para. Depodan rulo alıp boş kabinlere taşı. Bir rulo üç kullanımlıktır. Bekleyen misafir rulo gelince içeri girer ve kullanım sonunda 20 para bırakır.
- Yükseltme bedelini tamamladıktan sonra kartı önizle ve tasarımı seç. İki standart tasarım aynı geliri ve yıldızı verir. Görevliyi ikinci seviyeye çıkararak gişeciyi açabilirsin.
- İlk seviye eşiği 30 yıldızdır. İlk koyun üç alanı ve WC toplam 33 yıldız verir. 600 para ve 5 jetonluk ödülü al. Sağdaki geçişe 350 yatır ve köprüden Palm Beach’e geç. Bu ödülü eski sürümde aldıysan doğrudan kapıya git. İkinci koyun ilk alanı 380 para. Gişe ve rulo deposu Sunny Beach’te kalır.
- **Tools → My Perfect Holiday → Reset Sunny Beach** Play kapalıyken iki koyun ortak Holiday kaydını siler.

## Kapsam ve test

Sahne ve oyun kodu `Assets/Holiday` içinde. Karakterler, animasyonlar, sesler, arayüz görselleri, ekonomi ve kilit verileri `Assets/HotelPlay` içinden gelir. Unity editöründeki video düğmeleri 15 saniyelik yerel testtir. Canlı reklam, gerçek satın alma ve üçüncü bölge bu sürümün kapsamında yoktur.

Unity Play Mode kontrolü için proje editörde kapalıyken Unity'yi `-batchmode -projectPath <proje yolu> -executeMethod HolidayEditor.Check` ile çalıştır. Test kalıcı kaydı kullanmaz. İlk iki alımı normal bakiyeyle, ileri alımları test bütçesiyle doğrular. Başarılı kontrolün sonunda `HOLIDAY PASS` görünür.
