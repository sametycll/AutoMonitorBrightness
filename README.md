# Auto Monitor Brightness / Otomatik Parlaklık

[Türkçe](#türkçe) | [English](#english)

## Türkçe

Harici monitörlerin parlaklığını saate göre otomatik ayarlayan küçük bir Windows uygulaması.

Sabah oda karanlıkken ekranları kısar, gün ışığı gelince parlaklığı artırır. Monitörün arkasındaki tuşlarla uğraşmanız gerekmez.

![Otomatik Parlaklık ayarlar penceresi](ekran-goruntusu.png)

### Özellikler

- Belirlediğiniz saatte karanlık seviyeden aydınlık seviyeye geçer (varsayılan 10:00)
- İsteğe bağlı olarak akşam ekranları tekrar karartır
- Birden fazla monitörü destekler, her biri için ayrı seviye seçilebilir
- Seviye seçerken sonucu anında ekranda gösterir
- Elle yaptığınız parlaklık değişikliğini bir sonraki geçişe kadar korur
- Türkçe ve İngilizce arayüz
- Sistem tepsisinde çalışır, istenirse Windows ile birlikte başlar
- Tek dosyadır, kurulum gerektirmez

### Gereksinimler

- Windows 10 veya 11
- DDC/CI destekleyen harici monitör

DDC/CI bazı monitörlerde kapalı gelir, monitörün kendi menüsünden açılabilir. Dizüstü bilgisayarların dahili ekranları desteklenmez.

### Kullanım

1. `AutoMonitorBrightness.exe` dosyasını [Releases](https://github.com/sametycll/AutoMonitorBrightness/releases/latest) bölümünden indirin veya [kaynaktan derleyin](#kaynaktan-derleme). Belgeler gibi yazma izniniz olan bir klasöre koyun ve çalıştırın.
2. Açılan pencerede her monitör için iki seviyeyi belirleyin:
   - **Karanlık:** Geçiş saatine kadar (ve açıksa akşam) kullanılan parlaklık
   - **Aydınlık:** Geçiş saatinden sonra kullanılan parlaklık
3. İsterseniz **Windows açılınca otomatik başlat** kutusunu işaretleyin.
4. **Kaydet**'e basın.

Arayüz dili ilk açılışta Windows'un diline göre seçilir, ayarlar penceresindeki **Dil** listesinden değiştirilebilir.

Uygulama ilk açıldığında varsayılan seviyeleri (karanlık %30, aydınlık %80) hemen uygular.

Uygulama imzalı olmadığı için Windows SmartScreen uyarı gösterebilir.

#### Tepsi menüsü

Saatin yanındaki güneş simgesine sağ tıklayın:

| Seçenek | İşlevi |
|---|---|
| Şimdi karart | Karanlık seviyeyi hemen uygular |
| Şimdi aydınlat | Aydınlık seviyeyi hemen uygular |
| Saate göre otomatik ayarla | Otomatik geçişi açar veya kapatır |
| Ayarlar... | Ayarlar penceresini açar (simgeye çift tıklamak da açar) |
| Çıkış | Uygulamayı kapatır |

### Ayarlar nerede tutulur?

Ayarlar, exe ile aynı klasördeki `AutoMonitorBrightness.ini` dosyasına kaydedilir. Varsayılan ayarlara dönmek için uygulamayı kapatıp bu dosyayı silin.

### Kaldırma

1. Ayarlardan **Windows açılınca otomatik başlat** işaretini kaldırıp kaydedin.
2. Tepsi menüsünden **Çıkış**'ı seçin.
3. Exe ve ini dosyalarını silin.

### Kaynaktan derleme

Ek bir araç kurmanız gerekmez, Windows ile gelen .NET Framework derleyicisi yeterlidir. Proje klasöründe PowerShell açıp çalıştırın:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /codepage:65001 /target:winexe /optimize /r:System.Management.dll /out:AutoMonitorBrightness.exe AutoMonitorBrightness.cs
```

### Nasıl çalışır?

Uygulama, monitörlerle Windows'un `dxva2.dll` kütüphanesi üzerinden DDC/CI protokolüyle haberleşir. Ekrana filtre uygulamaz, monitörün kendi parlaklık ayarını değiştirir. Yanıt vermeyen bir monitör olursa kısa aralıklarla yeniden dener.

## English

A small Windows app that automatically adjusts the brightness of external monitors based on the time of day.

It dims your screens in the morning while the room is dark and brightens them once daylight arrives. No more reaching for the buttons behind the monitor.

![Auto Monitor Brightness settings window](screenshot-en.png)

### Features

- Switches from a dim level to a bright level at the time you choose (10:00 by default)
- Can optionally dim the screens again in the evening
- Supports multiple monitors, each with its own levels
- Previews the level on the monitor while you adjust it
- Keeps manual brightness changes until the next scheduled switch
- Turkish and English interface
- Runs in the system tray and can start with Windows
- Single file, no installation required

### Requirements

- Windows 10 or 11
- An external monitor that supports DDC/CI

DDC/CI is turned off by default on some monitors and can be enabled from the monitor's own menu. Built-in laptop screens are not supported.

### Usage

1. Download `AutoMonitorBrightness.exe` from [Releases](https://github.com/sametycll/AutoMonitorBrightness/releases/latest) or [build it from source](#building-from-source). Put it in a folder you can write to, such as Documents, and run it.
2. Set two levels for each monitor in the window that opens:
   - **Dim:** used until the switch time (and in the evening, if enabled)
   - **Bright:** used after the switch time
3. Optionally check **Start automatically with Windows**.
4. Click **Save**.

The interface language follows your Windows language on first launch: Turkish on Turkish systems, English on all others. You can change it from the **Language** list in the settings window.

On first launch the app immediately applies the default levels (dim 30%, bright 80%).

Windows SmartScreen may show a warning because the app is not signed.

#### Tray menu

Right-click the sun icon next to the clock:

| Option | What it does |
|---|---|
| Dim now | Applies the dim level immediately |
| Brighten now | Applies the bright level immediately |
| Adjust automatically by time | Turns scheduled switching on or off |
| Settings... | Opens the settings window (double-clicking the icon also works) |
| Exit | Closes the app |

### Where are the settings stored?

In `AutoMonitorBrightness.ini`, in the same folder as the exe. To restore the defaults, exit the app and delete this file.

### Uninstalling

1. Uncheck **Start automatically with Windows** in the settings and save.
2. Choose **Exit** from the tray menu.
3. Delete the exe and ini files.

### Building from source

No extra tools are needed; the .NET Framework compiler included with Windows is enough. Open PowerShell in the project folder and run:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /codepage:65001 /target:winexe /optimize /r:System.Management.dll /out:AutoMonitorBrightness.exe AutoMonitorBrightness.cs
```

### How does it work?

The app talks to monitors over the DDC/CI protocol using the Windows `dxva2.dll` library. It changes the monitor's own brightness setting rather than applying a screen filter. If a monitor does not respond, the app retries at short intervals.
