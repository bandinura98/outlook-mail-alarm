# 🔥 Outlook Mail Alarmı

Yeni mail gelince **bütün ekranı alevler kaplar**, bir bildirim melodisi çalar ve Türkçe bir ses
**"Mail geldi! Açılmamış mailiniz var."** der.

![Mail geldi ekranı](docs/screenshot.jpg)

Program bilgisayardaki **klasik Outlook**'u dinler, arka planda sağ alttaki simge alanında sessizce bekler.

---

## 📦 Kurulum

1. [Releases](https://github.com/bandinura98/outlook-mail-alarm/releases/latest) sayfasından **`OutlookAlarm-win-x64.zip`** dosyasını indir ve bir klasöre çıkar.
2. Bilgisayarda [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0) yoksa kur.
3. Klasik Outlook kurulu ve hesabın açık olsun.

## 🚀 Nasıl kullanılır?

1. Çıkardığın klasördeki **`OutlookAlarm.exe`** dosyasını aç. Görev çubuğuna sabitlediysen oradan da açabilirsin.
2. Küçük bir pencere açılır. Burada **okunmamış mail sayısı** ve
   "✅ Klasik Outlook dinleniyor" yazısı görünür.
   - Outlook kapalıysa program onu **kendisi simge durumunda açar**, ilk bağlantı 1-2 dakika sürebilir.
3. Pencerenin **X** düğmesine bas. Program kapanmaz, **sağ alttaki simge alanına** düşer ve dinlemeye devam eder.
4. Yeni mail gelince en geç 3 saniye içinde:
   - 🔥 Bütün monitörlerde alevler yükselir, ekran kızıl kızıl yanar.
   - 🎵 Bildirim melodisi çalar.
   - 🗣️ "Mail geldi! Açılmamış mailiniz var." anonsu yapılır.
   - Alarm **10 saniye** sonra kendiliğinden kapanır. Bir tuşa basarsan ya da tıklarsan daha erken kapanır.

## 📌 Sağ alttaki simge

| Ne yapıyorsun | Ne olur |
|---|---|
| Simgeye **sol tık** | Program penceresi açılır |
| Simgeye **sağ tık** | Menü açılır |
| 📬 Outlook'u göster | Program penceresini açar |
| 🔥 Alarmı test et | Alarmı hemen gösterir (deneme için) |
| Windows açılınca başlat | İşaretlersen bilgisayar açılınca program kendiliğinden simge alanında başlar |
| Çıkış | Programı **tamamen** kapatır |

Simge turuncu bir zarftır, üstündeki kırmızı rozet okunmamış mail sayısını gösterir.
Simge **griyse** program Outlook'a henüz bağlanamamıştır.

## 🖥️ Pencere düğmeleri

- **📬 Outlook'u aç**: Klasik Outlook'u açar.
- **🔥 Alarmı test et**: Alarmı dener.
- **Arka plana al**: Pencereyi simge alanına gönderir.

---

## ⚠️ Bilinmesi gerekenler

- **Klasik Outlook gerekir.** Yeni Outlook ve web Outlook (outlook.office.com) desteklenmez:
  - Yeni Outlook, başka programların bağlanmasına izin vermiyor.
  - Şirket ağı yeni adres olan `outlook.cloud.microsoft`'u engellediği için web Outlook da açılmıyor.
- Klasik Outlook simge durumunda durabilir, açık olması yeterli. Kapatırsan program onu yeniden açar.
- Yeni mail, okunmamış sayısının artmasından anlaşılır. Aynı 3 saniye içinde bir mail okunup bir yenisi gelirse
  sayı değişmeyeceği için alarm çıkmayabilir. Bu nadir olur.
- Sadece **varsayılan hesabın Gelen Kutusu** dinlenir.
- Türkçe anons için Windows'un Türkçe sesi (**Microsoft Tolga**) kullanılır.

## ❓ Sorun giderme

| Sorun | Çözüm |
|---|---|
| "⚠ Outlook'a bağlanılamadı" yazıyor | Outlook açılıyor olabilir, 1-2 dakika bekle. Geçmezse **📬 Outlook'u aç**'a bas. |
| Outlook yeni sürümle açılıyor | Klasik Outlook'ta sağ üstteki **"Yeni Outlook"** düğmesini kapat. |
| Program ikinci kez açılmıyor | Program zaten çalışıyor. İkinci kez açınca yeni kopya başlamaz, açık olan pencere öne gelir. Sağ alttaki simgeye bak. |
| Ses gelmiyor | Bilgisayarın sesini ve hoparlörü kontrol et. Sonra **🔥 Alarmı test et** ile dene. |

---

## 🛠️ Geliştirici notları

- Kaynak kod: `OutlookAlarm\` klasörü (WPF, .NET 9)
- Derlemek için:

  ```powershell
  cd D:\outlook-mail-alarm\OutlookAlarm
  dotnet publish -c Release -r win-x64 --self-contained false -o ..\Uygulama
  ```

  Derlemeden önce çalışan programı kapat (simge → Çıkış), yoksa dosyalar kilitli olur.

| Dosya | Ne yapar |
|---|---|
| `OutlookWatcher.cs` | Klasik Outlook'a bağlanıp okunmamış sayısını okur |
| `MainWindow.xaml(.cs)` | Durum penceresi, 3 saniyede bir kontrol, simge alanına gizleme |
| `TrayIcon.cs` | Sağ alttaki simge, menü, "Windows açılınca başlat" |
| `FireOverlay.cs` | Tüm ekranlarda alev katmanı ve yazılar |
| `AlarmSound.cs` | Bildirim melodisi ve Türkçe sesli anons |
