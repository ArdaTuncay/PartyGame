# 00 — YOL HARİTASI (KAOS)

> Bu dosya tüm fazların listesi, sırası, bağımlılıkları ve "bitti" tanımlarıdır.
> Her oturumda `OYUN_VIZYONU.md` ile birlikte okunur.
> Hazırlanma tarihi: 2026-11-21 · Güncelleme: 2026-11-27 (Fusion kuruldu, oda kur/katıl çalışıyor) · Durum: **Faz 1'in ağ adımları sürüyor**
> Kararlar: [docs/kararlar/2026-11-23_faz0_oncesi_kararlar.md](../kararlar/2026-11-23_faz0_oncesi_kararlar.md) · Bekleyen işler: [HATIRLATMALAR.md](HATIRLATMALAR.md)
> **2026-11-28: Yayına kadar ana plan → [01_ANA_PLAN.md](01_ANA_PLAN.md)** (aşamalar A-H, kilometre taşları M1-M8, yeni fazlar F14-F23, yüzde hesabı). Bu dosyadaki tablo F00-F13 içindir.
> **Nerede kaldık? Sırada ne var?** → [DEVAM_PLANI.md](DEVAM_PLANI.md) (2026-11-27'den beri tek kaynak; `GUNCEL_DURUM.md` donduruldu).
> **Öncelik (2026-11-25 kararı):** önce oynanış mantığı; arayüz ve güzelleştirme oynanış oturduktan sonra → [docs/kararlar/2026-11-25_oncelik_oynanis.md](../kararlar/2026-11-25_oncelik_oynanis.md)
> **2026-11-24'ten beri indirmesiz çalışılıyor:** ne yapıldı / ne bekliyor → [INDIRMESIZ_CALISMA.md](INDIRMESIZ_CALISMA.md) (en güncel hâli en son faz dalında)

---

## 1. Durum panosu

| Faz | Plan dosyası | Dal | Etiket | Durum |
|---|---|---|---|---|
| 0 | [F00_KURULUM.md](F00_KURULUM.md) | `faz-00-kurulum` | `v0.0-faz00` | ✅ Tamamlandı (2026-11-24, PR #1) |
| 1 | [F01_PHOTON_FUSION.md](F01_PHOTON_FUSION.md) | `faz-01-photon-fusion` → ağ adımları `faz-01b-fusion` | `v0.1-faz01` | 🔨 Fusion kurulu, oda kur/katıl çalışıyor (2 oyuncu); sırada ağ girdisi ve ağ karakteri |
| 2 | [F02_KARAKTER_HISSI.md](F02_KARAKTER_HISSI.md) | `faz-02-karakter-hissi` | `v0.2-faz02` | 🔨 İndirmesiz ön adımlar (Fusion ve Cinemachine kurulu; ağ karakteri bekleniyor) |
| 3 | [F03_TUT_FIRLAT.md](F03_TUT_FIRLAT.md) | `faz-03-tut-firlat` | `v0.3-faz03` | 🔨 İndirmesiz ön adımlar (Fusion kurulu; ağ karakteri bekleniyor) |
| 4 | [F04_MINI_OYUN_CERCEVESI.md](F04_MINI_OYUN_CERCEVESI.md) | `faz-04-mini-oyun-cercevesi` | `v0.4-faz04` | 🔨 İndirmesiz ön adımlar bitti (Fusion kurulu; ağ karakteri bekleniyor) |
| 5 | [F05_ITIS_RINGI.md](F05_ITIS_RINGI.md) | `faz-05-itis-ringi` | `v0.5-faz05` | 🔨 Oynanış mantığı + Kolay bot + önizleme bitti (Fusion kurulu; ağ karakteri bekleniyor) |
| 6 | [F06_COKEN_ZEMIN.md](F06_COKEN_ZEMIN.md) | `faz-06-coken-zemin` | `v0.6-faz06` | 🔨 Oynanış mantığı + Kolay bot + önizleme bitti (Fusion kurulu; ağ karakteri bekleniyor) |
| 7 | [F07_SICAK_BOMBA.md](F07_SICAK_BOMBA.md) | `faz-07-sicak-bomba` | `v0.7-faz07` | 🔨 Oynanış mantığı + Kolay bot + önizleme bitti (Fusion kurulu; ağ karakteri bekleniyor) |
| 8 | [F08_BOTLAR.md](F08_BOTLAR.md) | `faz-08-botlar` | `v0.8-faz08` | 🔨 Zorluk seviyeleri, otomatik bot maçları, lobide bot doldurma bitti (NavMesh pişirme ve ağ bağlantısı kaldı) |
| 9 | [F09_ARAYUZ.md](F09_ARAYUZ.md) | `faz-09-arayuz` | `v0.9-faz09` | ⬜ |
| 10 | [F10_YERELLESTIRME_AYARLAR.md](F10_YERELLESTIRME_AYARLAR.md) | `faz-10-yerellestirme` | `v0.10-faz10` | ⬜ |
| 11 | [F11_GORSEL_SES_CILA.md](F11_GORSEL_SES_CILA.md) | `faz-11-cila` | `v0.11-faz11` | ⬜ |
| 12 | [F12_MODULER_KARAKTER.md](F12_MODULER_KARAKTER.md) | `faz-12-moduler-karakter` | `v0.12-faz12` | ⬜ |
| 13 | [F13_TEST_OPTIMIZASYON_STEAM.md](F13_TEST_OPTIMIZASYON_STEAM.md) | `faz-13-test-steam` | `v1.0-rc1` | ⬜ |

**MVP = Faz 0-10 bitince** (3 mini oyun, online, botlu, TR/EN, oynanabilir menüler).
Faz 11-13 "yayına hazır" sürüm içindir.

> Dosya adları `F` + faz numarası şeklindedir (`F00`, `F01`...). Böylece `00_YOL_HARITASI.md`
> ile karışmaz ve dosya numarası faz numarasıyla birebir aynıdır.

---

## 2. Faz listesi, bağımlılıklar ve "bitti" tanımları

Vizyon sırasına (Bölüm 16) göre **Öneri A, B, C onaylandı ve uygulandı** (2026-11-23, Bölüm 3).

| Faz | İçerik | Bağımlı olduğu fazlar | "Bitti" tanımı |
|---|---|---|---|
| 0 | Araçlar, Unity 6.3 LTS URP projesi (depo kökünde), paketler, **Localization TR/EN iskeleti**, klasör yapısı, ilk push, MCP for Unity bağlantısı | — | Proje Unity'de hatasız açılıyor, `Library/` commitlenmemiş, GitHub'da Unity dosyaları görünüyor, MCP ile bir küp oluşturulup silinebiliyor |
| 1 | Photon Fusion 2: oda kur/katıl (6 haneli kod), geliştirici menüsü, ağda koşan kapsül (oyuncu başına girdi), ağ fizik yöntemi kararı | 0 | 2-4 pencerede (Multiplayer Play Mode) aynı odaya kodla girilip herkes birbirini akıcı görüyor; host ayrılınca herkes menüye dönüyor |
| 2 | Karakter hissi: zıplama, kaygan fizik, eğik kamera, görsel esneme (ağ üzerinde) | 1 | Kapsül WASD/gamepad ile akıcı koşuyor, zıplıyor; kamera 50-60° eğik açıyla takip ediyor; 120 ms gecikmede his korunuyor |
| 3 | Tut, fırlat, sersemleme (ağ üzerinde) | 2 | 2 oyunculu ağ testinde biri diğerini tutup fırlatabiliyor, kurtulma ve sersemleme her iki ekranda aynı |
| 4 | Mini oyun çerçevesi, maç durum makinesi, puanlama, **beraberlikte final düellosu**, girdi soyutlaması, **basit test botu** | 3 | Boş bir "test mini oyunu" ile Lobi→Tanıtım→Oyun→Sonuç→Skor→(Düello)→Final döngüsü ağda, 1 insan + 3 basit botla tamamlanıyor, puanlar doğru |
| 5 | İtiş Ringi | 4 | Küçülen ringde 2-4 oyuncu oynuyor, düşen eleniyor, sıralama/puan doğru |
| 6 | Çöken Zemin | 4 (5 önerilir) | Karolar basınca titreyip 1 sn sonra çöküyor, ağda herkes aynı karoyu görüyor |
| 7 | Sıcak Bomba | 4, 3 | Bomba rastgele başlıyor, çarpma/fırlatmayla aktarılıyor, gizli süre sonunda patlıyor, son kalan kazanıyor |
| 8 | Botlar ve zorluk seviyeleri | 5, 6, 7 | Her 3 mini oyunda Kolay/Orta/Zor botlar mantıklı oynuyor; 1 insan + 3 bot maç tamamlanıyor |
| 9 | Arayüz: ana menü, lobi, tanıtım, sonuç, skor, final, izleyici | 4 | Tüm ekranlar klavye-fare ve gamepad ile kullanılabiliyor; menüden maç sonuna kadar UI eksiksiz |
| 10 | Yerelleştirme tamamlama (TR/EN), dil seçimi ve ayarlar menüsü | 9 | Ayarlardan dil değişince tüm metinler anında değişiyor; ses/grafik/tuş ayarları kaydediliyor |
| 11 | Görsel cila, oyun hissi, sesler | 5-9 | Toon görünüm, efektler, ekran sarsıntısı, sesler; performans hedefi korunuyor |
| 12 | Modüler karakter ve kozmetik altyapısı | 1, 9 | Lobide başlık/kıyafet slotları değiştirilebiliyor, ağda herkes aynı kostümü görüyor |
| 13 | Test, optimizasyon, Steam'e hazırlık | hepsi | Hata listesi temiz, 60 FPS hedefi, Steam build'i alınabiliyor |

### Bağımlılık şeması

```
F0 ─► F1 ─► F2 ─► F3 ─► F4 ─┬─► F5 ─┐
                            ├─► F6 ─┼─► F8 ─┐
                            └─► F7 ─┘       │
                            F4 ─► F9 ─► F10 ┴─► F11 ─► F12 ─► F13
```

---

## 3. Faz sırası eleştirisi ve öneriler (✅ A, B, C ONAYLANDI — 2026-11-23)

Vizyon sırası genel olarak sağlam: ağ erken geliyor, çerçeve mini oyunlardan önce kuruluyor.
Ama dört noktada riski azaltan değişiklik öneriyorum. **Hiçbiri onayın olmadan uygulanmayacak.**

### Öneri A — Faz 1 ve Faz 2'nin yerini değiştir (ağ önce, his sonra)
- **Şu an:** Faz 1'de çevrimdışı karakter yazılıyor, Faz 2'de ağa taşınıyor.
- **Sorun:** Vizyon Bölüm 12 "tek oyunculu yazıp sonradan ağ ekleme" yasaklıyor. Fusion'da
  hareket kodu `Update()` yerine `FixedUpdateNetwork()` içinde, girdi de `INetworkInput` yapısıyla
  yazılır. Faz 1'de normal Unity tarzı yazılan hareket Faz 2'de büyük ölçüde baştan yazılır.
- **Öneri:** Yeni Faz 1 = "Fusion kurulumu + ağda kapsül hareketi (basit oda kur/katıl)".
  Yeni Faz 2 = "Karakter hissi: zıplama, kaygan fizik, dinamik kamera (ağ üzerinde)".
  Fusion'ın **Single** modu sayesinde tek başına test yine mümkün.
- **Bedel:** İlk görülebilir sonuç biraz gecikir; Photon hesabı Faz 1'de gerekir.

### Öneri B — Yerelleştirme paketini en baştan kur (Faz 0), Faz 10 "tamamlama" olsun
- Vizyon Bölüm 2 ve 12: "en baştan çeviri sistemiyle", "kodun içine metin yazılmaz".
- Faz 10'a kadar beklersek Faz 2-9'da yazılan tüm metinleri sonradan taşımak gerekir.
- **Öneri:** Localization paketi ve TR/EN tabloları Faz 0'da kurulsun; her faz yeni metnini
  tabloya eklesin. Faz 10 = eksik çeviriler + dil seçimi + ayarlar menüsü.

### Öneri C — Basit bot iskeleti Faz 4'e
- Vizyon Bölüm 9: "Botlar geliştirme sırasında tek başına test yapmak için de kullanılır."
- Faz 5-7'yi tek başına test etmek için 3 rakip lazım. Bot ancak Faz 8'de gelirse her mini oyunu
  test etmek için 2-4 pencere açmak zorunda kalırız.
- **Öneri:** Faz 4'te girdi soyutlaması ile birlikte "rastgele dolaşan aptal bot" kurulsun.
  Faz 5-7'de her mini oyuna **Kolay** bot davranışı eklensin. Faz 8 = Orta/Zor + NavMesh + ayar.

### Öneri D — Minimum "geliştirici arayüzü" Faz 2'de
- Oda kodu girmek için Faz 2'de bir arayüz şart. Faz 9'a kadar süslü olmayan, ama çeviri
  tablosunu kullanan basit bir "geliştirici menüsü" (oda kur / kodla katıl) Faz 2'de yapılsın.
  Faz 9 bunu gerçek ana menü ve lobiyle değiştirir. (Bu zaten Faz 2 planında var; onay sadece bilgi içindir.)

### Önerilen sıra (A+B+C+D onaylanırsa)

| Faz | İçerik |
|---|---|
| 0 | Kurulum + **Localization paketi ve TR/EN tablo iskeleti** + MPPM |
| 1 | **Fusion 2 kurulumu + ağda kapsül hareketi + geliştirici oda menüsü** |
| 2 | **Karakter hissi: zıplama, kaygan fizik, dinamik kamera (ağda)** |
| 3 | Tut-fırlat-sersemleme (ağda) |
| 4 | Çerçeve + durum makinesi + puanlama + girdi soyutlaması + **aptal bot** |
| 5-7 | İtiş Ringi, Çöken Zemin, Sıcak Bomba (+ her birinin **Kolay** botu) |
| 8 | Bot Orta/Zor + NavMesh + bağlantı kopunca bot devralma |
| 9 | Gerçek arayüz |
| 10 | Çeviri tamamlama + dil seçimi + ayarlar |
| 11-13 | Aynı |

> ✅ Uygulandı: F01/F02 plan dosyaları yer değiştirdi (`F01_PHOTON_FUSION.md`, `F02_KARAKTER_HISSI.md`),
> Bölüm 1-2 tabloları güncellendi. Kayıt: `docs/kararlar/2026-11-23_faz0_oncesi_kararlar.md`.

---

## 4. Teknik doğrulama sonuçları (2026-11-21)

| Konu | Bulgu | Kesinlik |
|---|---|---|
| **Unity 6 LTS sürümü** | Güncel LTS **Unity 6.3 LTS (6000.3.x)**, Aralık 2025'te çıktı, Aralık 2027'ye kadar destekli. Unity 6.0 LTS desteği Ekim 2026'da bitti. 6.7 LTS henüz çıkmadı ("yakında"). 6.6 LTS değil, "Supported" sürüm. Bilgisayarında **6000.3.8f1** kurulu. | ✅ Kesin (unity.com) |
| **Hangi yama?** | 6000.3 serisinin Unity Hub'daki en güncel yaması önerilir (eski yamalarda düzeltilmiş hatalar olabilir). Tam yama numarası Faz 0'da Unity Hub'dan okunacak. | ⚠️ Faz 0'da kontrol |
| **Photon Fusion 2 sürümü** | Resmi indirme sayfasında en yeni kararlı sürüm **2.1.4 (Build 2500, 26 Ekim 2026)** görünüyor; ancak sayfalar arasında tutarsızlık var (bir sayfa 2.1.3 diyor). | ⚠️ Faz 2'de indirme anında doğrulanacak |
| **Fusion – Unity uyumu** | Desteklenen sürümler: 2021.3.45, 2022.3.45, **6.0.x, 6.3.x**. 6.6/6.7 listede yok. → **6.3 LTS ile uyumlu.** | ✅ (Photon SDK sayfası) |
| **Fusion kurulum yöntemi** | Asset Store/UPM değil, Photon sitesinden indirilen **.unitypackage**. Zorunlu ayar: **Asset Serialization = Force Text**. Fusion 2 App ID gerekir (Photon Dashboard). | ✅ |
| **Fusion ağ modu** | Photon "konu seçimi" sayfası: çok fizik kullanan, az oyunculu (2-4) oyunlar için **Client Host (Host Mode)** uygun. Shared Mode'da her oyuncu kendi nesnesinin yetkilisi olduğundan tut-fırlat gibi oyuncular arası etkileşim yetki devri gerektirir. → **Host Mode** vizyonla uyumlu. | ✅ (gerekçe Faz 2'de) |
| **Fizik ağ yöntemi** | Fusion'da fizik varsayılan olarak host'ta çalışır; tahmin edilen (predicted) oyuncu ile fizik nesnesinin aynı zamanda çarpışması için **Physics Addon** + `NetworkRigidbody3D` + `RunnerSimulatePhysics3D` gerekir. Photon "her duruma uyan basit çözüm yok" diyor. | ⚠️ Faz 2-3'te küçük deneme (spike) ile karar |
| **Photon ücreti** | Geliştirme için **ücretsiz 20 CCU** (aynı anda 20 bağlı kullanıcı). Yayın için ücretsiz 100 CCU seçeneği var. → Geliştirme ücretsiz. | ✅ (photonengine.com/fusion/pricing) |
| **MPPM vs ParrelSync** | Multiplayer Play Mode 2.0.x, **Unity 6.3+** gerektirir, tek editörden **toplam 4 oyuncu** (1 + 3 sanal oyuncu) çalıştırır, Unity'nin resmi paketi. Photon'un Fusion 2 örnek dokümanı MPPM'i açıkça destekliyor. İkisi aynı projede birlikte kullanılamaz. → **MPPM seçildi**, ParrelSync yedek plan. | ✅ / ⚠️ Fusion ile ilk test Faz 2'de |
| **MCP for Unity – Unity 6** | README: "Unity 2021.3 LTS → 6.x", Python 3.10+, **uv** gerekli. En yeni sürüm etiketi v10.3.0 (Ekim 2026, beta kanalı); `main` kanalı v10.0.x. Varsayılan bağlantı HTTP `http://localhost:8080/mcp`. | ✅ (6000.3 açıkça adıyla yazılmamış, "6.x" kapsıyor) |
| **Unity CLI** | Unity plugin'indeki `new-unity-project` skill'i projeyi **Unity CLI** (`unity` komutu) ile kurar. Bilgisayarında kurulu değil. Kurulumu Faz 0'da. | ✅ |

### Kaynaklar
- [Unity 6 Releases & Support](https://unity.com/releases/unity-6/support), [Unity 6.3 LTS duyurusu](https://unity.com/blog/unity-6-3-lts-is-now-available)
- [Fusion 2 SDK & Download](https://doc.photonengine.com/fusion/current/getting-started/sdk-download), [Choose a Topology](https://doc.photonengine.com/fusion/v2/fusion-choose), [Host Mode Physics](https://doc.photonengine.com/fusion/v2/tutorials/host-mode-basics/4-physics), [Fusion fiyatları](https://www.photonengine.com/fusion/pricing), [App ID](https://doc.photonengine.com/fusion/v2/getting-started/appid-instructions)
- [Multiplayer Play Mode 2.0](https://docs.unity3d.com/Packages/com.unity.multiplayer.playmode@2.0/manual/index.html)
- [MCP for Unity](https://github.com/CoplayDev/unity-mcp), [MCP for Unity dokümanı](https://coplaydev.github.io/unity-mcp/)
- [Unity Agent Plugin](https://github.com/Unity-Technologies/unity-agent-plugin)

---

## 5. Unity plugin skill'leri: vizyon tablosu ↔ gerçekte kurulanlar

Plugin: `unity@unity-agent-plugin` sürüm **0.1.10-beta**. Claude Code'da tek bir skill
(`using-unity`) olarak görünür; içinde **33 alt skill** vardır. Bazı adlar vizyon belgesindekinden farklı:

| Vizyon 12.2'deki ad | Plugin'deki gerçek ad | Faz | Not |
|---|---|---|---|
| `new-unity-project` | `new-unity-project` | 0 | ✅ Aynı. Bulut bağlantısı (`--no-cloud`) ve UGS kimliği kapatılarak kullanılacak (Photon kullanıyoruz) |
| `unity-package-management` | `unity-package-management` | 0+ | ✅ |
| `unity-cli` | `unity-cli` | 0+ | ✅ |
| `physics-3d-collision` | **`fix-3d-physics-collisions`** | 1-3, 5-7 | 🔁 Ad değişmiş; çarpışma/tetik/raycast sorunları için |
| `initialize-ai-navigation` | `initialize-ai-navigation` | 8 | ✅ |
| `ui-ugui` / `ui-uitk` | **`create-ui`** (ikisini birleştiriyor) | 2, 9 | 🔁 Tek skill |
| `localization` | **`localize-unity-project`** | 0, 10 | 🔁 Ad değişmiş |
| `urp-postprocessing` | `urp-postprocessing` | 11 | ✅ |
| `validate-urp-render-graph-renderer-feature` | aynı | 11 | ✅ |
| `audio-setup-mixers` | **`route-audio-to-mixer-groups`** | 11 | 🔁 En yakın karşılık |
| `optimize-audio` | `optimize-audio` | 11, 13 | ✅ |
| `optimize-text-mesh-pro` | `optimize-text-mesh-pro` | 9-13 | ✅ |
| `implement-in-app-purchases` | `implement-in-app-purchases` | İleride | ⚠️ Unity IAP mobil mağaza odaklı; Steam mikro ödemesini kapsamıyor olabilir |
| `setup-multiplayer-services` (kullanılmayacak) | **`build-multiplayer-game`** | — | ❌ Unity'nin kendi ağ çözümü; **kullanılmayacak** (Photon) |
| Vivox / LevelPlay / 2D | `setup-vivox-voice-chat`, `levelplay-unity-integration`, `create-2d-physics`, `configure-2d-pixel-perfect`, sprite/tile skill'leri | — | ❌ Kullanılmayacak |
| — | **`build-live-game`** (UGS canlı servisler) | — | ❌ Önerim: kullanılmasın (UGS'ye bağımlılık getirir) |

**Vizyonda olmayan skill'ler (2026-11-23 kararı: yalnızca `craft-game-floors` onaylandı):**

| Skill | Ne işe yarar | Önerilen faz |
|---|---|---|
| `craft-game-floors` ✅ | Oyun hissi, ışık, "juice", ses, menü kabuğu için kontrol listesi | 2 (his), 11 (cila) |
| `unity-pipeline` ❌ | Editörü komut satırından derleme, test, Play modu, ekran görüntüsü | Kullanılmayacak |
| `generate-editor-search-query` | Editörde asset/nesne arama | Gerektiğinde |
| `migrate-birp-to-urp` | Built-in shader'lı Asset Store paketlerini URP'ye çevirme | 11 |

> Not: `unity-cli` skill'i "komut çalıştırabiliyorsan MCP yerine Unity CLI kullan" diyor.
> Vizyon ise MCP for Unity'yi seçti. 2026-11-23 kararıyla Pipeline paketi kurulmuyor: **proje oluşturma →
> kurulu `Unity.exe` (komut satırı)**; **paketler → `Packages/manifest.json`**; **sahne, nesne, bileşen,
> Play modu, konsol → MCP for Unity**.

---

## 6. Genel çalışma döngüsü (her faz için)

1. `main` güncel mi kontrol et → `git checkout main && git pull`.
2. Faz dalını aç → `git checkout -b faz-NN-kisa-ad`.
3. Plan dosyasındaki adımları sırayla uygula; her adım sonunda test et ve commitle.
4. Oturum sonunda dalı pushla → `git push -u origin faz-NN-kisa-ad`.
5. Faz bitince "bitti" tanımını birlikte kontrol et → `main`'e birleştir (GitHub'da Pull Request
   açıp "Merge" demek, yeni başlayan için en görsel yöntemdir) → etiket at → `git push --tags`.
6. Yol haritasındaki durum panosunu güncelle (`plan:` commit'i).

---

## 7. Proje sahibinin karar vermesi gerekenler (özet)

✅ Hepsi 2026-11-23'te cevaplandı. Ayrıntı: `docs/kararlar/2026-11-23_faz0_oncesi_kararlar.md`.

1. Faz sırası: **A, B, C onaylandı.**
2. Unity sürümü: **6000.3.8f1 kalır**; yükseltme `HATIRLATMALAR.md`'de bekliyor. **Onaysız indirme yok.**
3. Host çıkarsa: **maç biter**, herkes menüye döner.
4. Beraberlik (14.3): **final düellosu**.
5. Aynı ekranda yerel oyun (14.4): **MVP sonrası gelecek**; girdi baştan oyuncu başına kurulur.
6. Steam (14.6): **Faz 13'te**.
7. Ek skill: **`craft-game-floors` evet, `unity-pipeline` hayır.**
8. Referans görseller: **`docs/referans/` altına eklendi.**
9. Hâlâ açık: karakter teması (14.1) ve oyunun adı (14.2) — Faz 12'den önce.
