<p align="center">
  <img src="assets/logo-256.png" width="120" alt="NETMAP logosu" />
</p>

<h1 align="center">NETMAP</h1>
<p align="center"><b>Network Discovery &amp; Analysis</b><br/>
Bağlı olduğunuz Wi-Fi ağındaki cihazları bulan, ücretsiz, reklamsız ve Türkçe ağ keşif uygulaması.</p>

<p align="center">
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%2F11%20%7C%20Android%207%2B-3B82F6" />
  <img alt=".NET" src="https://img.shields.io/badge/.NET-10%20LTS-512BD4" />
  <img alt="UI" src="https://img.shields.io/badge/UI-Avalonia%2012-22D3EE" />
  <img alt="Tests" src="https://img.shields.io/badge/testler-90%20ba%C5%9Far%C4%B1l%C4%B1-22C55E" />
  <img alt="License" src="https://img.shields.io/badge/lisans-tüm%20hakları%20saklıdır-lightgrey" />
</p>

<p align="center">
  <img src="docs/screenshots/02-panel.png" width="72%" alt="NETMAP ana ekran" />
  <img src="docs/screenshots/10-mobil-harita.png" width="22%" alt="NETMAP telefon görünümü" />
</p>

---

## Özellikler

| | |
|---|---|
| 📡 **Ağ bilgileri** | Wi-Fi adı (SSID), yerel IP, alt ağ maskesi, ağ geçidi, DNS, ağ aralığı, sinyal, Wi-Fi güvenlik türü |
| 🔍 **Gerçek cihaz keşfi** | ICMP ping, TCP yoklama, ARP tablosu, Windows SendARP, mDNS/Bonjour, SSDP/UPnP, NetBIOS, ters DNS |
| 🏷️ **Cihaz tanıma** | Bilgisayar, telefon, tablet, TV, yazıcı, router, sunucu, kamera, IoT; puanlama tabanlı sınıflandırıcı |
| 🏭 **Üretici tespiti** | Gömülü IEEE OUI veritabanı (~55.000 kayıt, internet gerektirmez) |
| 🗺️ **Ağ haritası** | Router merkezde, cihazlar halkalarda; dokununca detay. Animasyonsuz, hafif çizim |
| 🛠️ **Teşhis araçları** | Ping, DNS sorgusu, traceroute, yerel ağla sınırlı port kontrolü |
| 🛡️ **Güvenlik paneli** | Wi-Fi şifreleme, UPnP, Telnet/FTP/RDP/VNC/SMB gibi riskli servisler; Düşük/Orta/Yüksek risk |
| 🔒 **Gizlilik** | Hesap yok, reklam yok, telemetri yok, tarama geçmişi tutulmaz |

### Dürüst bilgi ilkesi
- Bulunamayan bilgi uydurulmaz → **"Tespit edilemedi"**.
- Her bilgi bir kesinlik etiketi taşır: **Doğrulandı · Yüksek olasılık · Tahmin**.
- Cihaz türünün **neden** o tür sayıldığı detay ekranında yazar.
- Açık port tek başına "güvenlik açığı" sayılmaz; kanıt olmadan tehdit gösterilmez.
- Platformun izin vermediği özellik (ör. Android'de MAC) çalışıyormuş gibi gösterilmez; neden açıklanır.

---

## İndir

[Releases](../../releases) sayfasından:

| Dosya | Açıklama |
|---|---|
| `NETMAP-1.0.0-Setup.exe` | Windows kurulum sihirbazı (yönetici yetkisi gerekmez) |
| `NETMAP-1.0.0-Windows-Portable.zip` | Kurulumsuz tek EXE (.NET kurulumu gerekmez) |
| `NETMAP-1.0.0.apk` | Android 7.0+ (arm64, arm, x86_64) |

> Uygulama kod imzalama sertifikasıyla imzalı olmadığından Windows SmartScreen uyarı verebilir: **Ek bilgi → Yine de çalıştır**.

---

## Ekranlar

| Panel | Ağ haritası | Cihaz detayı |
|---|---|---|
| ![](docs/screenshots/02-panel.png) | ![](docs/screenshots/03-harita.png) | ![](docs/screenshots/11-cihaz-detay.png) |
| **Port kontrolü** | **Güvenlik** | **Telefon düzeni** |
| ![](docs/screenshots/04-port-kontrolu.png) | ![](docs/screenshots/06-guvenlik.png) | ![](docs/screenshots/09-mobil-panel.png) |

<sub>Ekran görüntüleri, uygulamanın gerçek bir test ağında yaptığı taramalardan alınmıştır.</sub>

---

## Mimari

```mermaid
flowchart TB
    subgraph UI["NetMap.App — Avalonia + MVVM (ortak arayüz)"]
        V[Views] --> VM[ViewModels]
        VM --> S[AppState · DI]
    end
    subgraph CORE["NetMap.Core — arayüzden bağımsız motor"]
        SC[NetworkScanner] --> P[Ping / TCP yoklama]
        SC --> D[mDNS · SSDP · NetBIOS · Ters DNS]
        SC --> C[DeviceClassifier · OuiDatabase]
        T[Diagnostics: Ping · DNS · Traceroute · PortChecker]
        SEC[SecurityAnalyzer]
        I[(Platform arayüzleri)]
    end
    subgraph WIN["NetMap.Desktop — Windows"]
        W1[WLAN API: SSID, güvenlik]
        W2[GetIpNetTable: ARP]
        W3[SendARP]
    end
    subgraph AND["NetMap.Android"]
        A1[ConnectivityManager / LinkProperties]
        A2[WifiManager + konum izni]
        A3[MulticastLock]
    end
    UI --> CORE
    WIN -. uygular .-> I
    AND -. uygular .-> I
```

**Tarama akışı:** ağ bilgisi → güvenli tarama aralığı (en fazla 1022 host) → eşzamanlı ping / SendARP / TCP yoklama (sınırlı paralellik) ‖ mDNS + SSDP dinleme → ARP tablosu → NetBIOS + ters DNS → üretici + sınıflandırma. Tüm adımlar asenkron, iptal edilebilir ve zaman aşımlıdır.

### Proje yapısı

```
src/
  NetMap.Core/        Models · Network · Discovery · Diagnostics · Security · Platform · Utilities
  NetMap.App/         Views · ViewModels · Controls (NetworkMapControl) · Services · Assets
  NetMap.Desktop/     Windows giriş noktası + Platform (WLAN, ARP, SendARP)
  NetMap.Android/     Android giriş noktası + Platform (bağlantı, izin, multicast)
tests/NetMap.Core.Tests/   90 birim + entegrasyon testi
installer/netmap.nsi       Windows kurulum betiği (NSIS)
build/build-all.sh         Tek komutla tüm paketler
```

---

## Bilinen platform kısıtları

**Windows**
- Windows 11 24H2+ Wi-Fi adını (SSID) yalnızca **konum izni** açıksa verir: *Ayarlar → Gizlilik ve güvenlik → Konum → Masaüstü uygulamalarının konuma erişmesine izin ver*. Tarama bu izin olmadan da çalışır.
- Ping'i engelleyen cihazlar SendARP ile bulunur.

**Android**
- Android 10+ diğer cihazların **MAC adresini** uygulamalara vermez (ARP tablosu kapalı). Bu yüzden MAC/üretici çoğu cihazda "Tespit edilemedi" görünür; NetBIOS yanıtı veren cihazlarda MAC yine alınabilir.
- SSID için konum izni **ve** konum servisinin açık olması gerekir. NETMAP konum verisi kullanmaz.
- Root veya özel sistem izni istenmez; arka planda tarama yapılmaz.

**Genel**
- Yalnızca IPv4 yerel ağlar taranır. /22'den büyük ağlarda yalnızca cihazın bulunduğu /22 bloğu taranır.
- Cihaz türü ve işletim sistemi, cihazların paylaştığı ipuçlarına dayalı tahmindir ve öyle etiketlenir.

---

## Derleme

Gerekenler: **.NET 10 SDK**. Android için ek olarak `dotnet workload install android`, Android SDK (API 36) ve JDK 17+.

```bash
# Testler
dotnet test tests/NetMap.Core.Tests

# Masaüstü uygulamasını çalıştır
dotnet run --project src/NetMap.Desktop

# Windows tek dosya EXE
dotnet publish src/NetMap.Desktop -c Release -r win-x64 -o publish

# Android APK
dotnet publish src/NetMap.Android -c Release -f net10.0-android

# Hepsi (testler + EXE + Setup + APK) — Linux, NSIS gerekir
./build/build-all.sh
```

## Testler

`tests/NetMap.Core.Tests` — **90 test**: alt ağ hesapları, MAC/OUI, DNS/mDNS paket ayrıştırma (isim sıkıştırma dahil), SSDP, NetBIOS, ARP ayrıştırma, sınıflandırıcı, güvenlik analizi, port listesi ve hedef yetki kuralı, gerçek soketlerle port kontrolü/TCP yoklama/ping, sahte servislerle uçtan uca tarama, **tarama iptali**, **Wi-Fi yokken açılış**, **ARP kısıtı**, **büyük ağ sınırlaması**.

## Gizlilik

Hesap, reklam, analitik veya telemetri yoktur. Tarama sonuçları yalnızca bellekte tutulur ve uygulama kapanınca silinir. Hiçbir veri geliştiriciye gönderilmez. Günlük kayıtlarında IP ve MAC adresleri maskelenir.

## Lisans

[Tüm hakları saklıdır](LICENSE) © 2026 Furkan · Üçüncü taraf bileşenler: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)

---

## 🔒 Kaynak kod ve lisans

Bu depo projenin **vitrin sürümüdür**. Arayüz katmanı, belgeler, ekran görüntüleri ve proje iskeleti paylaşılmıştır;
uygulamanın **çekirdek kodu** (iş mantığı, servisler, veri katmanı, algoritmalar ve testler) kapalı kaynaktır ve bu depoda yer almaz.

**© 2026 Furkan Baykal — Tüm hakları saklıdır.** İzinsiz kopyalama, dağıtım ve kullanım yasaktır ([LICENSE](LICENSE)).
Kodun tamamına erişim, kullanım izni veya iş birliği için [GitHub profilim](https://github.com/furkantr1923) üzerinden iletişime geçebilirsiniz.
