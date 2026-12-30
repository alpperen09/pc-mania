# PC Mania 1.0.0

Windows x64 ve .NET Framework 4.8 için taşınabilir bilgisayar kontrolü. PCMania.exe sensör kütüphanelerini içerir. Başka bir program açmanız gerekmez. Dağıtımda NOTICE.txt dosyasını da paylaşın.

## Açılış izinleri

Standart oturumda uygulama önce disk erişimini kontrol eder. ATA SMART erişimi reddedildiyse veya etkin bir PawnIO sürücüsüne rağmen CPU sıcaklığı okunamıyorsa Windows yönetici izni isteyebilir. Onay verilirse uygulama yönetici olarak yeniden açılır. İzin verilmezse standart yetkilerle devam eder. Pencere başlığı geçerli erişimi gösterir. İzin penceresini atlamak için PCMania.exe --standard kullanılabilir. Yönetici erişimi eksik sürücünün yerini tutmaz.

## Kullanım

1. İşlerinizi kaydedin. Dizüstünü prize takın, hava girişlerini açık bırakın ve arka plandaki ağır uygulamaları kapatın. Test bellek ve işlemci kullanımını artırır.
2. **Hızlı test** işlemci, grafik, bellek ve disk hızlarını ölçer, sistem kayıtlarını ve disk durumunu okur. **Satın alma testi** ayrıca RAM, GPU belleği, 3B çizim ve kararlılık testlerini çalıştırır.
3. **Birleşik yük süresi** satırından 1, 3 veya 5 dakika seçin. Bu süre yalnızca CPU ve GPU'nun birlikte çalıştığı aşamayı kapsar. 3B penceresinden Esc ile çıkabilirsiniz. **Testi durdur** devam eden testi iptal eder.
4. Önce rapordaki hataları ve yapılamayan kontrolleri inceleyin. İlandaki modellerle eşleşmeyi kontrol edin. Birden çok GPU varsa OpenGL sürücüsünün seçtiği model test edilir.
5. **Raporu kaydet** ile TXT raporu alın. **Karşılaştır** ekranı dört puanı da içeren 1.0.0 raporlarını ve eski v1–v5 raporlarını açar. A +3, o satırda A'nın üç puan önde olduğunu gösterir. **Görseli kaydet** ile tabloyu PNG olarak paylaşabilirsiniz.

## Arayüz

Bileşen kartlarını açarak tam model adını, ölçüm yöntemini ve referans hızı inceleyin. Kart görselleri temsili çizimlerdir. Kadran çalışırken aşamayı, sonuçta puanı gösterir. **Özete git** sonuçların ayrıntılarına, **Yukarı dön** test alanına götürür. Açılan bilgi panellerini Esc ile kapatabilirsiniz. Windows animasyonları kapalıysa arayüz geçişleri anında uygulanır.

## Sıcaklık ve hız kısıtlaması

Birleşik yükte LibreHardwareMonitorLib 0.9.6 üzerinden CPU ve GPU sensörleri örneklenir. AMD, Intel ve NVIDIA için model eşleşmesi ve sürücü desteği gerekir. Windows ekran sürücüsü verileri de sorgulanır. Hotspot, ekran kartı belleği sıcaklığı ve fan devri yalnızca bildirildiğinde gösterilir. Birden çok fan için en yüksek devir kullanılır. Çizgi, erişilemeyen ölçümü belirtir.

CPU sıcaklığı eksikse bazı sistemlerde [PawnIO](https://pawnio.eu/) sürücüsü ve yönetici yetkisi gerekebilir. PC Mania sürücü kurmaz. Başkasına ait bir bilgisayarda sahibinin izni olmadan sistem değişikliği yapmayın.

NVIDIA NVML ısıl yavaşlama bayrakları, desteklenen CPU sensörlerinde termal sınıra kalan mesafe ve sunulan ısıl kısıtlama sensörleri izlenir. Doğrudan uyarı veya NVML yavaşlama sıcaklığı algılanırsa birleşik yük durur. Örnekler arasında kısa olaylar kaçabilir. Tüm donanımlarda otomatik sıcaklık koruması garanti edilmez.

İlk ve son üç hız örneği (yaklaşık dokuzar saniye) karşılaştırılır. En az %15 düşüş veya %80 altında ortalama GPU kullanımı kontrol önerisi oluşturur. Hız düşüşü tek başına ısıl kısıtlama kanıtı değildir. Her hız grafiğinin ölçeği kendi zirvesine göredir.

## Bellek, grafik ve depolama

- RAM testi boş fiziksel bellek ile kullanılabilir taahhüt sınırının düşük olanına bakar. En fazla %75 ve 32 GiB kullanır. 2 GiB ve üzeri boş alanda en az 1,5 GiB pay bırakır. 512 MiB altında atlanır. Beş desen kullanır. 0x55, 0xAA, konuma bağlı veri, ters değer ve kayan bit yazılır, ardından geri okunur.
- OpenGL 4.3 ile GPU üzerinde 32 MiB tamponlar ayrılır. Bildirilen boş grafik belleğinin %70'ine kadar, en fazla 511 tampon kullanılır. Boş miktar bilinmiyorsa hedef 256 MiB'dir. Beş desen GPU üzerinde yazılıp ters tampon sırasıyla karşılaştırılır. Eski sürücülerde 256 MiB doku geri okuması denenir. Windows ve sürücü sayfaları taşıyabilir. Tüm fiziksel RAM veya VRAM'in taranması garanti edilmez.
- 3B şehir sahnesi 960 × 540 çözünürlükte piksel başına dört örnek, hareketli kamera ve yansımalarla altı saniye çizilir. Ortalama FPS, en yavaş %1 karelerin ortalama süresinin tersi ve ortalama kare süresi raporlanır. Sürücü, kare sınırı ve VSync sonucu etkiler. FPS bu sahneye özgüdür.
- Geçici klasörün bulunduğu diskte 128 MiB dosya oluşturulur. Sıralı yazma ve okuma doğrulanır. Ek olarak 4 KiB rastgele okuma ve yazma QD1 ölçülür. Her yön en çok 8.192 işlem veya yaklaşık 1,2 saniye sürer. Dosya kapanırken silinir. En az 512 MiB boş alan gerekir.
- NVMe SMART günlüğünden sıcaklık, kritik uyarı bitleri, aşınma, yedek alan, çalışma süresi, yazma, okuma, medya hataları ve beklenmeyen kapanmalar okunur. ATA SMART ham değerleri üreticiye göre farklı yorumlanabilir. Windows izinleri, USB köprüleri ve denetleyiciler erişimi sınırlayabilir. Eksik bilgi sıfır sayılmaz.
- Windows WHEA uyarı ve hataları, Display 4101 olayları, fiziksel disk durumu ve desteklenen pillerde tam şarj kapasitesi kontrol edilir. **Piksel kontrolü** manuel çalışır. Renkleri sol tık, boşluk veya oklarla değiştirin. Esc veya sağ tıkla çıkın.

## Puanlar

Dört temel hız ölçümü eşit ağırlıklıdır. Puan, 100 × hız / (hız + referans) formülüyle hesaplanır. Ek testler ve sensörler ayrı raporlanır. Aynı sürüm ve benzer koşullarda karşılaştırın. En düşük puan, kullandığınız yazılımda kesin darboğaz bulunduğunu göstermez. Yüksek puan arızasızlık garantisi vermez.

## Geliştirme

Windows PowerShell ile .\build.ps1 dosyasını çalıştırın. sensorlib dizinindeki .NET Framework DLL'leri exe içine gömülür. Kaynak ve lisanslar NOTICE.txt içindedir. .\checks.ps1 otomatik kontrolleri çalıştırır. PCMania.exe --verify tam testi başlatır ve çalışma dizinine verify.txt, preview.png ve destekleniyorsa scene.png yazar. --verify --quick kısa ölçümleri çalıştırır.
