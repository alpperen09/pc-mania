# PC Mania

Bilgisayar alırken işlemciyi, ekran kartını, belleği ve diski tek seferde test et. Her parçanın puanını gör, yük altında hızın nasıl değiştiğini izle ve iki bilgisayarın sonuçlarını yan yana karşılaştır.

![PC Mania ana ekranı. Örnek bir bilgisayarın dört bileşeni ve test seçenekleri.](docs/ana-ekran.png)

## Kurulum ve kullanım

Windows x64 ve .NET Framework 4.8 gerekir.

1. [GitHub Releases](https://github.com/alpperen09/pc-mania/releases/latest) sayfasından Windows ZIP paketini indir. Arşivi bir klasöre çıkar ve `PCMania.exe` dosyasını aç. Uygulamayı USB bellekten de çalıştırabilirsin.
2. Windows yönetici izni isterse ve bilgisayarda yetkin varsa **Evet**’i seç. **Hayır**’ı seçersen testler standart erişimle devam eder. Bazı sıcaklık ve disk verileri okunamayabilir.
3. Açık çalışmalarını kaydet, ağır uygulamaları kapat ve dizüstü bilgisayar kullanıyorsan şarj adaptörünü tak.
4. **Hızlı test** ile yaklaşık 12 saniyede dört bileşenin hızını ölç. Daha kapsamlı kontrol için **Birleşik yük süresi** satırından 1, 3 veya 5 dakika seç ve **Satın alma testi**’ni başlat.
5. Test bitince **Özete git**’e tıkla. Önce uyarıları ve yapılamayan kontrolleri incele. **Raporu kaydet** ile sonucu TXT dosyası olarak sakla.

**Seçtiğin süre** sadece işlemci ile ekran kartının birlikte çalıştığı aşama için geçerli. Bellek kontrolleri, 3B sahne ve diğer ölçümler toplam süreye eklenir. **Testi durdur** ile istediğin zaman çıkabilirsin.

## Satın alma testi neleri kontrol ediyor?

| Bileşen | Ölçüm ve kontroller |
| --- | --- |
| İşlemci | Çok çekirdekli hesaplama hızı, sonuç doğrulaması ve yük altında hız değişimi |
| Ekran kartı | OpenGL performansı, 3B şehir sahnesinde FPS, grafik belleği ve görüntü doğrulaması |
| Bellek | Kapasite, modül sayısı, kopyalama hızı ve beş farklı veri deseniyle hata kontrolü |
| Depolama | Geçici klasörün bulunduğu sürücüde sıralı ve 4 KiB rastgele okuma ve yazma, desteklenen disklerde SMART verileri |
| Sistem | Sıcaklıklar, fan devri, ısıl kısıtlama sinyalleri, pil kapasitesi ve test sırasında kaydedilen Windows donanım hataları |

**CPU sıcaklığı görünmüyorsa** uygulamayı yönetici olarak açmayı dene. Bazı sistemlerde [PawnIO](https://pawnio.eu/) sürücüsü de gerekebilir. PC Mania sürücü kurmaz. Sensör desteği donanıma ve sürücüye göre değişir.

**Ekranı kontrol etmek için** üst menüden **Piksel kontrolü**’ne tıkla. Altı renk arasında sol tık, boşluk veya ok tuşlarıyla geçiş yap. Sabit kalan noktaları gözle kontrol et. Tam ekrandan çıkmak için Esc’ye bas.

## Sonuçları karşılaştırma

Her iki bilgisayarda aynı test süresini ve benzer güç ayarlarını kullan. Raporları farklı adlarla kaydet. **Karşılaştır** ekranında A ve B için birer rapor aç veya **Son test**’i seç. **Görseli kaydet** ile tabloyu PNG olarak paylaşabilirsin.

**A +3**, o satırda A bilgisayarının üç puan önde olduğunu gösterir. Genel puan dört hız puanının ortalamasıdır. Örneğin yüksek puanlı bir SSD’nin SMART kaydında medya hataları bulunabilir. Bu yüzden her iki raporun **Özet** bölümünü de incele.

En düşük puan, her uygulamada aynı parçanın darboğaz oluşturacağı anlamına gelmez. Bellek testleri fiziksel RAM ve VRAM’in tamamını taramayabilir. [Ölçüm yöntemleri ve sınırlar](docs/kullanim.md)

## Gelecek sürümler

Aşağıdaki özellikler plan aşamasında. Sürüm sırası ve kapsamı değişebilir.

### 1.1.0 · Akıllı ekspertiz

- Performans puanı ile donanım sağlığını ayrı değerlendir. Bulguları risk seviyesine göre sırala ve her uyarı için gerekçe ve kontrol önerisi göster.
- Son 30 gündeki mavi ekranları, WHEA donanım hatalarını ve beklenmeyen kapanmaları incele. Geçmiş olayları test sırasında oluşanlardan ayır.
- Boştaki, yük altındaki ve test sonrasındaki sıcaklıkları karşılaştır. Soğuma süresini ve performans düşüşlerini aynı grafikte göster.

### 1.2.0 · İlan ve model doğrulama

- İlandaki işlemci, ekran kartı, RAM ve depolama bilgilerini algılanan donanımla karşılaştır. Eksik veya farklı parçaları işaretle.
- Aynı modelin benzer koşullarda ölçülmüş referans sonuçlarıyla beklenen performans aralığını göster.

### 1.3.0 · Test geçmişi ve raporlar

- Test geçmişini bilgisayarda sakla ve önceki ölçümlerle karşılaştır.
- Uyarıları, ölçümleri ve önerileri tek sayfalık PDF ekspertiz raporunda paylaş.
- Özel test modunda çalıştırılacak parçaları ve test sürelerini seç.

### 1.4.0 · Dizüstü bilgisayarlar ve çoklu disk

- Dizüstü modunda pil döngüsü, adaptör bağlantısı ve güç profilini kontrol et.
- Her disk için ayrı hız testi çalıştır ve sonuçları disk bazında göster.

### 2.0.0 · Performans analizi ve topluluk

- Performans değişimlerini daha ayrıntılı incele. İsteğe bağlı anonim sonuç paylaşımıyla benzer sistemleri karşılaştır.
- İngilizce arayüz ve açık tema seçenekleri ekle.

## Kaynak koddan derleme

Windows PowerShell’de proje kökünden aşağıdaki komutu çalıştır. `PCMania.exe` aynı klasöre yazılır.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Otomatik kontrolleri çalıştırmak için `checks.ps1` dosyasını kullan. Sensör kütüphaneleri derleme sırasında EXE’ye gömülür. [Kütüphaneler ve lisanslar](NOTICE.txt)
