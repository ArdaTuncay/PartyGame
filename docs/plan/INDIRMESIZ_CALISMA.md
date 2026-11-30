# İndirmesiz Çalışma Günlüğü

> **Başlangıç:** 2026-11-24. Proje sahibinin isteği: "İndirmeden tamamlanabilecek adımlara başla, sonraki fazlara da
> geçebilirsin; neleri yapıp yapmadığını bir md dosyasında not al."
> **Kural:** Bu dönemde hiçbir şey indirilmez ve kurulmaz (CLAUDE.md). İndirme gerektiren her iş aşağıda
> "⏸️ İndirme bekliyor" olarak, neyin indirileceğiyle birlikte yazılır.
> Bu dosya her adımdan sonra güncellenir; en güncel hâli **en son açılan faz dalındadır** (aşağıdaki "Dallar" tablosu).
> Kısa özet ve sıradaki iş: kök klasördeki [GUNCEL_DURUM.md](../../GUNCEL_DURUM.md).
> **2026-11-24 oturum sonu:** Faz 1-3'ün indirmesiz adımları bitti.
> **2026-11-25 oturum sonu:** Faz 4'ün ağsız mantık adımları (2, 3, 4, 5, 8) bitti; sırada geçici ekranlar (Adım 6-7, Unity açıkken MCP ile).
> **2026-11-25, 2. oturum:** Faz 4 Adım 6-7'nin ağsız kısımları bitti (geçici ekranlar, lobi). Faz 4'te indirmesiz iş kalmadı.
> **2026-11-25, 3. oturum:** öncelik kararı (önce oynanış). Faz 5 (İtiş Ringi) ve Faz 6 (Çöken Zemin) oynanış mantığı, Kolay botlar, sahneler ve ağsız önizlemeler bitti.
> **2026-11-25, 4. oturum:** Faz 7 (Sıcak Bomba) oynanış mantığı, Kolay bot, arena ve ağsız önizleme bitti. Üç MVP mini oyununun kuralları hazır.
> **2026-11-25, 5. oturum:** Faz 8 indirmesiz kısmı: zorluk seviyeleri, Orta/Zor taktikleri, otomatik bot maçları, üç mini oyunlu tam maç simülasyonu.

**İşaretler:** ✅ yapıldı ve test edildi · ⏸️ indirme bekliyor · ⏭️ bilerek ertelendi (nedeni yazılı) · ⬜ henüz başlanmadı

---

## 1. Dallar

Fazlar birbirine bağlı olduğu için her faz dalı bir öncekinin üstüne açılır ("üst üste dallar").
Hiçbiri, kendi fazı bitip test edilmeden `main`'e birleştirilmez.

| Faz | Dal | Neyin üstüne açıldı | `main`'e birleşebilir mi? |
|---|---|---|---|
| 1 | `faz-01-photon-fusion` | `main` (`v0.0-faz00`) | ❌ Hayır: Fusion SDK adımları bekliyor |
| 2 | `faz-02-karakter-hissi` | `faz-01-photon-fusion` | ❌ Hayır: Faz 1 + Fusion + Cinemachine bekliyor |
| 3 | `faz-03-tut-firlat` | `faz-02-karakter-hissi` | ❌ Hayır: Faz 2 + Fusion bekliyor |
| 4 | `faz-04-mini-oyun-cercevesi` | `faz-03-tut-firlat` | ❌ Hayır: Faz 3 + Fusion bekliyor |
| 5 | `faz-05-itis-ringi` | `faz-04-mini-oyun-cercevesi` | ❌ Hayır: Faz 4 + Fusion bekliyor |
| 6 | `faz-06-coken-zemin` | `faz-05-itis-ringi` | ❌ Hayır: Faz 5 + Fusion bekliyor |
| 7 | `faz-07-sicak-bomba` | `faz-06-coken-zemin` | ❌ Hayır: Faz 6 + Fusion bekliyor |
| 8 | `faz-08-botlar` | `faz-07-sicak-bomba` | ❌ Hayır: Faz 7 + Fusion + AI Navigation bekliyor |

**İndirme gelince birleştirme sırası:** Faz 1 tamamlanır → `main`'e birleşir → sonraki faz dalına `main` birleştirilir
(`git merge main`) → o faz tamamlanır → `main`'e birleşir → ... Ayrıntı her faz bölümünde.

---

## 2. İndirme gelince yapılacaklar (öncelik sırasıyla)

| # | Ne indirilecek | Neden | Hangi adımı açar |
|---|---|---|---|
| 1 | **Photon Fusion 2 SDK** (`.unitypackage`, Photon sitesinden; sürüm ve boyut indirme anında doğrulanır) | Ağ altyapısı | Faz 1 Adım 2, 3, 5, 7, 8, 10 |
| 2 | Photon hesabı + App ID (dosya indirmez, web sitesi) | Fusion'ın bağlanması için | Faz 1 Adım 3 |
| 3 | Fusion **Physics Addon** ve/veya **Simple KCC** eklentisi (küçük paketler) | Ağ fizik yöntemi denemesi | Faz 1 Adım 9 |
| 4 | **Cinemachine 3** (`com.unity.cinemachine`, Unity paket kaydından; birkaç MB) | Eğik açılı takip kamerası, sonra Target Group | Faz 2 Adım 7 |
| 5 | Unity 6000.3 son yaması (yaklaşık 10-15 GB) | Güvenlik ve hata düzeltmeleri (`HATIRLATMALAR.md` #1) | Fazlar arası bakım |

---

## 3. Faz 1: Photon Fusion 2 (dal: `faz-01-photon-fusion`)

Adım tanımları: [F01_PHOTON_FUSION.md](F01_PHOTON_FUSION.md) Bölüm 6.0 (ön adımlar Ö1-Ö8) ve 6 (Adım 1-11).

| Adım | Durum | Not |
|---|---|---|
| 1 Dal | ✅ | `faz-01-photon-fusion`, `main`'den (2026-11-24) |
| Ö1 Kod derlemeleri (asmdef) | ✅ | `Kaos.Runtime` (+ testlerin iç üyelere erişimi). Test derlemeleri, boş derleme Console'a uyarı yazdığı için ilk testlerle (Ö2, Ö3) eklendi |
| Ö2 Girdi eylemleri | ✅ | `ScriptableObjects/Input/KaosControls.inputactions` (Gameplay: Move/Jump/Grab + UI). Şablonun ortak `InputSystem_Actions`'ı kaldırıldı. EditMode 14/14 |
| Ö3 Girdi okuyucu | ✅ | `InputFrame`, `InputFrameBuilder`, `ButtonLatch`, `PlayerInputReader`. EditMode 25/25, PlayMode 4/4 (iki oyuncu yalnızca kendi cihazını okuyor). Yan bulgu: MCP PlayMode testi Domain Reload ayarını diske geçici yazıyor → düzeltildi, F01 sık hatalar tablosunda |
| Ö4 Hareket ayarları ve hesabı | ✅ | `CharacterMovementSettings` + `DefaultMovement.asset` (7 / 40 / 25 / 0,6 / 720°), saf C# `CharacterMotor`. EditMode 37/37 |
| Ö5 Oda kodu | ✅ | `RoomCode` (6 hane, baştaki sıfırlar korunur, boşluklu yazım kabul). EditMode 53/53 |
| Ö6 Katmanlar | ✅ | Ground (8), Player (9), Grabbable (10); kod adla erişir (`GameLayers`). Sandbox zemini Ground |
| Ö7 Menü metinleri | ✅ | `UI` tablosuna 14 `devlobby.*` anahtarı (TR/EN). Kalıcı test: her anahtarın her dilde karşılığı dolu |
| Ö8 Geliştirici menüsü (ağsız) | ✅ | `Scenes/DevLobby.unity` (Build listesinde 1. sahne) + `DevLobbyMenu`. TR/EN, gamepad odağı sarı. EditMode 59/59, PlayMode 9/9. Ekran görüntüleri: `Temp/UIReview/` (depoya girmez). Görsel cila bilerek yok (Öneri D: geçici menü, Faz 9'da değişir) |
| 2 Fusion SDK içe aktarma | ⏸️ | İndirme: Fusion 2 SDK |
| 3 App ID | ⏸️ | Photon hesabı gerekir |
| 4 Multiplayer Play Mode sanal oyuncular | ⏭️ | Paket kurulu; test edecek ağ olmadığı için Fusion gelince açılır |
| 5 NetworkRunner + bağlantı yöneticisi | ⏸️ | Fusion API'si gerekir |
| 6 Geliştirici menüsü | 🔶 Kısmen | Ekran ✅ (Ö8). "Ayrıl" düğmesi ve ağ bağlantısı ⏸️ Adım 5 ile (bağlantı yöneticisi `HostRequested`/`JoinRequested` olaylarını dinleyecek, sonucu `ShowRoomCode`/`ShowError` ile bildirecek) |
| 7 Ağ girdisi (`INetworkInput`) | ⏸️ | Fusion gerekir |
| 8 Karakter ağ nesnesi | ⏸️ | Fusion gerekir |
| 9 Ağ fizik denemesi | ⏸️ | Fusion + Physics Addon / KCC |
| 10 Senkron testi | ⏸️ | Fusion gerekir |
| 11 Fazı kapat | ⏸️ | Yukarıdakiler bitince |

---

## 4. Faz 2: Karakter hissi (dal: `faz-02-karakter-hissi`)

Adım tanımları: [F02_KARAKTER_HISSI.md](F02_KARAKTER_HISSI.md) Bölüm 6.0 (ön adımlar) ve 6.

| Adım | Durum | Not |
|---|---|---|
| 1 Dal | ✅ | `faz-01-photon-fusion`'ın üstüne (2026-11-24) |
| 2-4 Girdi, ayarlar, okuyucu | ✅ | Faz 1 Ö2-Ö4'te yapıldı |
| 5 Karakter gövdesi ve hareket | ⏸️ | Hesap hazır (`CharacterMotor`); Unity/ağ gövdesi Fusion ile yazılacak |
| 6 Zıplama ve yer kontrolü | 🔶 Kısmen | Ö1: zıplama hesabı ✅ (EditMode 70/70). Yer algılayıcı (SphereCast, Ground katmanı) gövdeyle birlikte ⏸️ |
| 7 Kamera | ⏸️ | İndirme: Cinemachine 3 |
| 8 Test parkuru | 🔶 Kısmen | Ö3: parkur ✅. "10 dakika oyna" ve ayar iyileştirmesi karakter gelince |
| 9 Görsel geri bildirim | ✅ | Ö2: `CharacterVisual` (EditMode 77/77, PlayMode 11/11). Gerçek karaktere takılması gövdeyle birlikte |
| 10 Fazı kapat | ⏸️ | Yukarıdakiler bitince |

---

## 5. Faz 3: Tut, fırlat, sersemleme (dal: `faz-03-tut-firlat`)

Adım tanımları: [F03_TUT_FIRLAT.md](F03_TUT_FIRLAT.md) Bölüm 6.0 ve 6.

| Adım | Durum | Not |
|---|---|---|
| 1 Dal ve ayar varlığı | ✅ | `faz-02`'nin üstüne; `DefaultGrabThrow.asset` |
| Ö2-Ö3 Hesaplar ve durum kuralları | ✅ | `ThrowMath`, `GrabTargeting`, `GrabRules`, `CharacterActionState`. EditMode 114/114 |
| 2 Tutulabilir kutu (`GrabbableProp`) | ⏸️ | NetworkObject + NetworkRigidbody3D gerekir (Fusion) |
| 3 Güç doldurma | 🔶 Kısmen | Hesap ✅; dolan halka görseli karakterle birlikte |
| 4 Oyuncu tutma (ağ) | ⏸️ | Lag compensated arama (Fusion); seçim kuralı hazır |
| 5 Fırlatma ve sersemleme | 🔶 Kısmen | Kurallar ve hız hesabı ✅; uçuş ve yıldız efekti gövdeyle |
| 6 Kurtulma | 🔶 Kısmen | 8 basış ve 2,5 sn otomatik bırakma kuralı ✅. **2,5 sn için onayın bekleniyor** |
| 7 Uç durumlar | 🔶 Kısmen | Kurallar seçildi (F03 Bölüm 6.0); ağ sırası ve bağlantı kopması Fusion ile |
| 8 Gecikme testi | ⏸️ | Fusion + MPPM |
| 9 Fazı kapat | ⏸️ | |

---

## 6. Faz 4: Mini oyun çerçevesi (dal: `faz-04-mini-oyun-cercevesi`)

Adım tanımları: [F04_MINI_OYUN_CERCEVESI.md](F04_MINI_OYUN_CERCEVESI.md) Bölüm 6.
**Test yöntemi notu (2026-11-25):** Unity kapalıyken testler Unity'nin komut satırı moduyla (`Unity.exe -batchmode -runTests`)
çalıştırıldı; internet kullanmaz, yaklaşık 15 sn sürer. Unity editörü açıkken bu yöntem çalışmaz (proje kilitli) → o zaman MCP ya da Test Runner.

| Adım | Durum | Not |
|---|---|---|
| 1 Dal ve klasörler | ✅ | `faz-03`'ün üstüne (2026-11-25). `Scripts/Core/Match/`, `Scripts/Minigames/Common/`, `Scripts/Bots/`, `ScriptableObjects/Minigames/`, `ScriptableObjects/Match/` |
| 2 Sıralama ve puan | ✅ | `PointsTable` (3/2/1/0), `RankingCalculator` (gruplardan ya da eleme tick'lerinden; aynı tick = aynı sıra, sonraki sıra atlanır). EditMode 133/133 |
| 3 Tekrarsız seçici | ✅ | `MinigameSelector` (tohumlu torba; tur sınırında arka arkaya aynısı gelmez). EditMode 142/142 |
| 4 Tanım ve ortak sözleşme | 🔶 Kısmen | `MinigameDefinition` + `EmptyArena.asset` + TR/EN metinleri (UI tablosu, `minigame.empty_arena.*`). EditMode 151/151. `MinigameBase` (NetworkBehaviour) ve `EmptyArena` sahnesi ⏸️ Fusion. Karakterlerin sahneler arası taşınma kararı da Fusion ile |
| 5 Maç durum makinesi | 🔶 Kısmen | Mantık ✅: `MatchFlow` (Lobi → Tanıtım 5 sn → 3-2-1 → Oyun → Tur Sonucu 4 sn → Skor 4 sn → ... → Final), `MatchScoreboard`, `MatchFlowSettings` + `DefaultMatchFlow.asset`. **Final düellosu:** birinciler berabereyse yalnızca onlar oynar, düello puanı genel puana eklenmez, düelloda yine beraberlik olursa berabere kalanlarla tekrar edilir; kazanan 1., diğer berabere kalanlar ortak 2. EditMode 167/167. Ağ sarmalayıcısı `MatchManager` ⏸️ Fusion |
| 6 Geçici ekranlar | ✅ | uGUI (DevLobby ile aynı), `create-ui` skill'i. `MatchFlowScreens` (tanıtım, 3-2-1, oyun, tur sonucu, skor, düello duyurusu, final + Tekrar Oyna/Lobiye Dön), `MatchFlowPresenter` (akış → ekran), ağsız deneme `MatchFlowDemo` + sahne `Scenes/MatchFlowDemo.unity`. 12 yeni TR/EN metni (`match.*`). Dil değişince açık ekran yeniden yazılır; finalde gamepad için ilk düğme seçili. Görsel cila bilerek yok (Faz 9). Ekran görüntüleri `Temp/UIReview/`. EditMode 183/183, PlayMode 20/20 |
| 7 Lobi ayarları | 🔶 Kısmen | Ağsız kısım ✅: `LobbyState` (oda sahibi 5/10/15 seçer, 2-4 oyuncunun hepsi hazırsa başlar, lobiye dönünce hazırlar sıfırlanır), `LobbyScreen` (8 TR/EN metni, `lobby.*`), demo lobiyle başlar. EditMode 193/193, PlayMode 24/24. İsteklerin ağdan host'a gitmesi ⏸️ Fusion |
| 8 Girdi soyutlaması ve bot | 🔶 Kısmen | `ICharacterInputSource` (insan: `PlayerInputReader`, bot: `DumbBot`). Bot tohumlu, rastgele dolaşır, ara sıra durur/zıplar, alan dışına çıkınca merkeze döner. EditMode 175/175, PlayMode 11/11. Host'ta bot girdisini karaktere bağlama ⏸️ Fusion |
| 9 Bağlantı kopması | ⏸️ | Puan korunması `MatchScoreboard`'da hazır (oyuncu listesi maç başında sabit); bot devralma Fusion ile |
| 10 Fazı kapat | ⏸️ | |

---

## 7. Faz 5: İtiş Ringi (dal: `faz-05-itis-ringi`)

Adım tanımları: [F05_ITIS_RINGI.md](F05_ITIS_RINGI.md) Bölüm 5. **Öncelik:** önce oynanış (karar `docs/kararlar/2026-11-25_oncelik_oynanis.md`).

| Adım | Durum | Not |
|---|---|---|
| Ortak eleme kaydı | ✅ | `Minigames/Common/EliminationTracker`: tick'li eleme, aynı tick = aynı sıra, bitiş (≤1 kişi ya da süre). Çöken Zemin ve Sıcak Bomba da kullanacak |
| 1 Sahne | 🔶 Kısmen | `Scenes/Minigames/ItisRingi.unity`: kodla üretilen halka platformu (`RingMeshBuilder`, `RingPlatform`), 4 doğma noktası, sabit 55° kamera, yer tutucu malzemeler (`Art/Materials/Placeholder`). Cinemachine Target Group ⏸️ indirme. Build listesine ekleme Fusion ile |
| 2 Kurallar | 🔶 Kısmen | Mantık ✅: `ItisRingiSettings` + `DefaultItisRingi.asset` (çap 16 → 5 m, 3 halka, 20/35/50. sn, 1,5 sn titreme, elenme y < -5), `RingShrinkSchedule`, `ItisRingiRules` (süre 90 sn, bitince kalanlar ortak 1.), `ItisRingi.asset` + TR/EN metinleri. Platform süreye göre titrer/düşer, düşen halkanın çarpışması kapanır (PlayMode testli). `ItisRingiMinigame : MinigameBase` ⏸️ Fusion |
| 3 Elenme ve izleyici | ⏸️ | Elenme kuralı hazır; komik çıkış ve "Elendin — X. sıra" sonra (önce oynanış kararı + Fusion) |
| 4 Kolay bot | 🔶 Kısmen | `Bots/RingEasyBot` + `BotSnapshot`: merkeze yakın kalır, titreyen halkadan kaçar, yakındaki rakibi kovalar/tutar, dışarı doğru fırlatır, tutulunca kurtulmak için basar. 60 sn simülasyonda kendiliğinden düşmüyor. Karaktere bağlama ⏸️ Fusion |
| Ağsız önizleme | ✅ (geçici) | `DevTools/ItisRingiPreview`: 4 kapsül + Kolay bot, halka düşüşü; tut/fırlat yok. Fusion karakteri gelince silinecek |
| 5 Oyun testi | ⏸️ | Gerçek karakter (Fusion) gerekir |

**Önizleme bulgusu (2026-11-25):** kimse itmezse 4 bot da 5 m'lik ortadaki dairede 90 sn'yi tamamlıyor ve hepsi ortak 1. (3'er puan).
Gerçek oyunda tut-fırlat bunu azaltır; yine de "süre dolunca ne olur?" kararı proje sahibine soruldu (GUNCEL_DURUM 4.2).

Testler: EditMode 244/244, PlayMode 29/29.

---

## 8. Faz 6: Çöken Zemin (dal: `faz-06-coken-zemin`)

Adım tanımları: [F06_COKEN_ZEMIN.md](F06_COKEN_ZEMIN.md) Bölüm 6.

| Adım | Durum | Not |
|---|---|---|
| 1 Izgara ve sahne | ✅ (yer tutucu) | `Scenes/Minigames/CokenZemin.unity`: `TileFloor` 2 kat × 12×12 küp karo (karo 1,5 m, katlar y = 0 / 6), 4 doğma noktası üst katta karo merkezlerinde, sabit 55° kamera |
| 2 Durum ve çökme | 🔶 Kısmen | Mantık ✅: `TileGrid` (karo durumu Sağlam/Titriyor/Çöktü + titreme tick'i, ızgara matematiğiyle basılan karo, 1 sn sonra çöker, geri gelmez; ağda tek `NetworkArray<byte>` olacak). Görünüm tick'ten (herkes aynı görür), çöken karonun çarpışması kapanır (PlayMode testli). Ağ ⏸️ Fusion |
| 3 Katlar ve elenme | 🔶 Kısmen | `CokenZeminRules` (+ `CokenZeminSettings`, `DefaultCokenZemin.asset`, `CokenZemin.asset` + TR/EN): üstten düşen alta iner (fizik), en alttan düşen y < -5'te elenir, süre 120 sn (bitince kalanlar ortak 1.). PlayMode: üst kattaki top karo çökünce alt kata iniyor |
| 4 Tut-fırlat taktiği | ⏸️ | Kural hazır: fırlatılan oyuncu yere değdiği karoya basmış sayılır (`grounded`). Deneme gerçek karakterle (Fusion) |
| 5 Kolay bot | 🔶 Kısmen | `Bots/FloorEasyBot`: sürekli hareket, açık alanlara yönelir, kenarda beklemez, titreyen karodan ancak süresi yetiyorsa geçer, sıkışınca çukurun üstünden zıplar, tutulunca kurtulmaya çalışır. Karaktere bağlama ⏸️ Fusion |
| Ağsız önizleme | ✅ (geçici) | `DevTools/CokenZeminPreview`: 4 kapsül + Kolay bot, zıplama ve havada yön verme, kat inişi, elenme; Console'a yazar |
| 6 Oyun testi | ⏸️ | Gerçek karakter gerekir |

**Simülasyon bulguları (2026-11-25, 4 Kolay bot, 20 tur):** tur ortalama **26 sn** (23-32), üst kattan ortalama düşüş 12 sn,
ortalama elenme 24,5 sn; 120 sn süre sınırına hiç yaklaşılmıyor. Bot iyileştirmeleriyle ilk 4 sn'de üst kattan düşen bot 6/80'den 1/80'e indi.
Turu uzatma seçenekleri proje sahibine soruldu (GUNCEL_DURUM 4.2). Çökme süresi (1 sn) vizyonda kesin, değiştirilmedi.

Testler: EditMode 272/272, PlayMode 33/33.

---

## 9. Faz 7: Sıcak Bomba (dal: `faz-07-sicak-bomba`)

Adım tanımları: [F07_SICAK_BOMBA.md](F07_SICAK_BOMBA.md) Bölüm 7. Tasarım soruları (Bölüm 5) için **planın önerileri varsayılan** yapıldı,
hepsi `DefaultSicakBomba.asset`'ten değiştirilebilir; proje sahibinin onayı bekleniyor (GUNCEL_DURUM 4.2).

| Adım | Durum | Not |
|---|---|---|
| 1 Arena | ✅ (yer tutucu) | `Scenes/Minigames/SicakBomba.unity`: 14×14 m zemin, duvarlar, 4 sütun engel, 4 doğma noktası, sabit 55° kamera |
| 2-5 Bomba kuralları | 🔶 Kısmen | Mantık ✅: `SicakBombaRules` (+ `SicakBombaSettings`, `SicakBomba.asset` + TR/EN, süre sınırı yok): rastgele başlangıç, gizli 10-20 sn (yalnızca host'ta; dışarı 0-3 tehlike seviyesi), çarparak aktarma + 0,5 sn geri verme koruması, fırlatma, yerden kapma (fırlatan 0,5 sn geri kapamaz), 3 sn yerde kalırsa en yakına, patlamada tutan elenir (**yerdeyken patlarsa son fırlatan**), 2 sn sonra yeni bomba, son kalan 1. Ağ nesnesi ⏸️ Fusion |
| 6 Ses/yanıp sönme | 🔶 | Önizlemede tehlike seviyesine göre kırmızı yanıp sönme (yer tutucu). Ses: önce oynanış kararı gereği sonra |
| 7 Kolay bot | 🔶 Kısmen | `Bots/BombEasyBot` + `BombView`: bombalıyken en yakına koşar/ara sıra fırlatır (nişan hatalı), bombasızken kaçar, duvara sıkışmaz |
| Ağsız önizleme | ✅ (geçici) | `DevTools/SicakBombaPreview`: 4 kapsül + Kolay bot, sütunlardan itilme, fırlatma uçuşu; PlayMode'da 8× hızla tam tur testi |
| 8 Oyun testi | ⏸️ | Gerçek karakter gerekir |

**Simülasyon (2026-11-25, 4 Kolay bot, 20 tur):** tur ortalama **49 sn** (40-58), tur başına ~27 çarparak aktarma, ~7 fırlatma (~5'i kapıldı).

Testler: EditMode 293/293, PlayMode 35/35.

---

## 10. Faz 8: Botlar (dal: `faz-08-botlar`)

Adım tanımları: [F08_BOTLAR.md](F08_BOTLAR.md) Bölüm 6.

| Adım | Durum | Not |
|---|---|---|
| 1 Paket + NavMesh | ⏸️ | İndirme: AI Navigation paketi (`com.unity.ai.navigation`), kurulu değil |
| 2 Zorluk altyapısı | ✅ | `Bots/BotDifficulty` (tepki 0,6/0,3/0,12 sn, nişan 30°/12°/4°, hata payı, saldırganlık, koşma hızı, kurtulma hızı, fırlatma gücü) + `ScriptableObjects/Bots/BotEasy/Medium/Hard.asset`. Botlar yeniden adlandı: `RingBot`, `FloorBot`, `BombBot` (zorluk alır). Önizlemelerde Inspector'dan `Bot Level` seçilir |
| 3 İtiş Ringi Orta/Zor | ✅ (ağsız) | Rakibe merkez tarafından yaklaşma; nişan süresi tepkiyle kısalır; güç "kenardan aşırtacak kadar" |
| 4 Sıcak Bomba Orta/Zor | ✅ (ağsız) | Duvar dibindeki rakibi hedefleme, tehlike arttıkça daha çok fırlatma, köşeye kaçmama. NavMesh ile engel etrafından dolaşma ⏸️ |
| 5 Çöken Zemin Orta/Zor | ✅ (ağsız) | Rakibi en yakın çukura/titreyen karoya fırlatma (yalnızca yakında çukur varken), tutumlu yürüme, Zor: rakiplerin tükettiği bölgeden uzak durma; hedef yalnızca bozulunca değişir (zikzak düzeltmesi) |
| 6 Lobide bot doldurma + zorluk | ⬜ | Mantık (LobbyState) indirmesiz yapılabilir; ağ kısmı Fusion |
| 7 Kopunca bot devralma | ⏸️ | Puan koruma hazır (`MatchScoreboard`); devralma Fusion ile |
| 8 Otomatik bot maçları | ✅ | `DevTools/BotMatchSimulator` (gerçek kurallar + gerçek tut-fırlat kuralları + basit kinematik, zıplama tamponu dahil) ve `DevTools/FullMatchSimulator` (MatchFlow + 3 mini oyun + botlar). Testler: her oyun her seviyede takılmadan biter; karışık maçlarda Zor > Kolay, Orta > Kolay, üç oyun toplamında Zor > Orta; 10 turluk maç her seviyede tamamlanır |

**Simülasyon bulguları (2026-11-25):**
- Zorluk sıralaması (karışık maç, 20-80 tur): İtiş Ringi Kolay 23 – Zor 97, Kolay 43 – Orta 77, Orta 51 – Zor 69; Çöken Zemin Kolay 177 – Zor 308,
  Kolay 183 – Orta 306, Orta 446 – Zor 517; Sıcak Bomba Kolay 34 – Zor 86, Kolay 34 – Orta 86, Orta 43 – Zor 77.
- Tam maç: 10 tur ≈ **7,4 dk** (ekranlar dahil); 1 Zor + 3 Kolay → Zor 40/40 maç kazandı; 1 Orta + 3 Kolay → Orta 37/40.
- **İtiş Ringi dengesi:** tur ~16 sn; her fırlatma bir eleme (tur başına 3 fırlatma = 3 eleme); halkalar 20. sn'de düşmeye başladığı için küçülme
  neredeyse hiç devreye girmiyor. **Tut-fırlat dengesi:** tutulan hızlı basarsa ~0,6 sn'de kurtuluyor; tutan ancak hızlı atarsa başarılı.
  İki konu proje sahibine soruldu (GUNCEL_DURUM 4.2). Not: simülasyon basit kinematik; gerçek karakterle yeniden ölçülecek.

Testler: EditMode 321/321, PlayMode 35/35.

**2026-11-26:** proje sahibinin kararları alındı (`docs/kararlar/2026-11-25_oynanis_kararlari.md`). İtiş Ringi'ne **ani ölüm** eklendi
(`ItisRingiSettings.suddenDeath`, varsayılan açık; orta daire süre dolunca 1,5 sn titreyip düşer; 30 sn güvenlik sınırı; `RingPlatform`
ortadaki daireyi de düşürür). **Hata düzeltmesi:** son iki oyuncu aynı tick'te düşünce ikincisi yok sayılıyordu (birincisi bildirilince
tur bitiyordu) → `EliminationTracker.AcceptsElimination`: tur bu tick'te bittiyse aynı tick'teki elemeler de kabul edilir (İtiş Ringi, Çöken Zemin).
Testler: EditMode 325/325, PlayMode 36/36.
