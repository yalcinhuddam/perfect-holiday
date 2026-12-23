# My Perfect Holiday

Unity 6000.4.0f1 • Yedi koy ve Turkuaz Ada transferi

`Assets/Holiday/SunnyBeach.unity` sahnesini açıp Play'e bas. Sahil ve karakterler Play sırasında kurulur. **Tools → My Perfect Holiday → Play Sunny Beach** aynı sahneyi başlatır. Game görünümünde 9:16 önerilir.

- WASD, ok tuşları veya sürükleme ile hareket et. ESC veya II oyunu duraklatır. Oyun sessiz başlar. Duraklatma menüsünde **Sesi aç** seçeneğini kullanırsan tercihin kaydedilir.
- İlk misafiri gişede kabul et. Gişe gelirini ve şezlongun yanındaki bahşişi topla. Temizlik simgelerindeki üç işi istediğin sırayla tamamla.
- Satın alma noktalarında dur. İlk ödeme 0,42 saniye sonra başlar. Alanı terk edersen yatırdığın tutar korunur.
- Gölgelik 30, meyve barı 50, görevli 80, WC 90 para. Depodan rulo alıp boş kabinlere taşı. Bir rulo üç kullanımlıktır. Bekleyen misafir rulo gelince içeri girer ve kullanım sonunda 20 para bırakır.
- Yükseltme bedelini tamamladıktan sonra kartı önizle ve tasarımı seç. İki standart tasarım aynı geliri ve yıldızı verir. Görevliyi ikinci seviyeye çıkararak gişeciyi açabilirsin.
- İlk seviye eşiği 30 yıldızdır. İlk koyun üç alanı ve WC toplam 33 yıldız verir. 600 para ve 5 jetonluk ödülü al. Taş yolun sonundaki geçişe 350 yatır ve Palm Beach’e geç. Bu ödülü eski sürümde aldıysan doğrudan kapıya git. İkinci koyun ilk alanı 380 para. Gişe ve rulo deposu Sunny Beach’te kalır.
- 50 yıldız ödülünü aldıktan sonra Palm Beach’in sonundaki Mercan Koyu geçidine 1.030 para ve 4 rulo bırak. Ruloları birkaç seferde taşıyabilirsin. Ödeme tamamlanınca eksik ruloları depodan alabilir veya elmas ya da ödüllü video kullanabilirsin.
- Mercan locasını 960 paraya açınca Lagün barı (950) ve Eylül (990) açılır. Barın ardından Günbatımı sedirini (940), Eylül’ün ardından WC’yi (980) kurabilirsin. Yedinci işletmede Ege’nin üç dakikalık çift hız ve çift WC geliri teklifini görürsün. Teklife menüdeki **Ekibim** sayfasından da ulaşabilirsin.
- Mercan açıldıktan sonra her koyda altı tam temizlikte bir torba oluşur. Yerde kalan her torba o koyun bahşişini %20 azaltır. İlk torbayı sarı ok gösterir. Ellerin boşken yanında iki saniye hareketsiz bekle. Torbayı Sunny Beach gişesinin solundaki makineye götür. İlk torba beş saniyede, sonraki üçlü gruplar beş dakikada işlenir. Ödül hazır olunca makinenin yanındaki paranın üzerinde sarı ok görünür. İlk ödül olan 756 para ve 1 elması alınca üç adımlı öğretici bir kez açılır.
- Jeton sayacı 50 yıldızda açılır. Şeker sayacı elinde şeker varsa görünür. İnci Koyu’nun ilk işletmesini açtıktan sonra şekerin bitse de sayaç kalır. 7. seviyeden itibaren festival sürerken üst çubukta enerji ve bilet de görünür. Turkuaz Ada’da sadece para bakiyesi adaya özeldir.
- **Harita → Pasif gelir** ekranında saatlik kazancı görebilir ve jetonla kampanya alabilirsin. 5.000 dolarlık kasayı 30 elmas veya ödüllü videoyla boşalt. En az 30 dakika çevrimdışı kaldığında ayrıca en fazla iki saat için saatlik kazancın yarısı oranında dönüş ödülü alırsın.
- **Tools → My Perfect Holiday → Reset Sunny Beach** Play kapalıyken yedi koyun ve Turkuaz Ada’nın ortak Holiday kaydını siler.

## Mercan Koyu’ndan seyahat

Üçüncü bölgeyi açınca kuzeydeki transfer durağı görünür. Ekranın üstündeki bagaj sayacına dokununca kamera sıradaki hedefi gösterir. İlk dört eşyayı ilgili bölgenin girişinden, şemsiyeyi ise durağın önündeki bilet noktasından al. Önce seviye ödülünü alıp ilgili ödemeyi bitir. Ellerin doluysa elindeki malzemeyi bırak. Bagajı servise götürünce çatıya yüklenir. Para, rulo, eldeki bagaj ve yüklenen eşyalar kaydedilir.

| Açılan alan | Yıldız | Para | Rulo | Eşya |
|---|---:|---:|---:|---|
| İnci Koyu | 85 | 1.760 | 4 | Plaj çantası |
| Mavi Koy | 115 | 2.620 | 7 | Soğutucu |
| Yelken Koyu | 145 | 3.550 | 11 | Flamingo simidi |
| Güneş Koyu | 180 | 4.660 | 15 | Valiz |
| Seyahat bileti | 240 | 5.990 | 0 | Şemsiye |

Sağ ve sol kıyıların girişi Mercan’daki enine taş yol üzerindedir. Beşinci teslimden sonra kapıdan servise bin. Turkuaz Ada’nın gezilebilir karşılama alanı 200 para ile başlar. Jeton, elmas ve şeker iki konumda ortaktır. Haritadan Mercan’a dönüp aynı servise tekrar ücretsiz binebilirsin. Ada için ayrı bir işletme zinciri henüz yok.

## Kapsam ve test

Sahne ve oyun kodu `Assets/Holiday` içinde. Karakterler, animasyonlar, sesler, arayüz görselleri, ekonomi ve kilit verileri `Assets/HotelPlay` içinden gelir. Unity editöründeki video düğmeleri 15 saniyelik yerel testtir. Son bagajda reklam koşulları uygunsa editörde 5 saniyelik geçiş önizlemesi görünür. Canlı reklam ve gerçek satın alma bu sürümün kapsamında yoktur.

Unity Play Mode kontrolü için proje editörde kapalıyken Unity'yi `-batchmode -projectPath <proje yolu> -executeMethod HolidayEditor.Check` ile çalıştır. Test kalıcı kaydı kullanmaz. İlk iki alımı normal bakiyeyle, ileri alımları test bütçesiyle doğrular. Gelir, geçiş ve yeni işletme testleri sırasıyla `INCOME PASS`, `ZONE PASS` ve `CORAL PASS` yazdırır. Seyahat kontrolleri `ROUTE PASS` ve `TRANSFER PASS` yazdırır. Tam kontrolün çıkış kodu 0 olmalıdır.
