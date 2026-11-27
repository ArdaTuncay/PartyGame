# Devam planı (2026-11-27)

> Bu dosya "şu an neredeyiz, sırada ne var" sorusunun tek cevabıdır. Her iş biriminden sonra ilgili satır güncellenir.
> Ayrıntılı adım tanımları faz planlarındadır (`F01`...`F13`); burada yalnızca durum ve sıra tutulur.
> `GUNCEL_DURUM.md` ve `INDIRMESIZ_CALISMA.md` donduruldu; 2026-11-27'ye kadarki ayrıntılı geçmiş oradadır.

**İşaretler:** ✅ bitti · 🔶 kısmen (ağsız mantık hazır, ağ/karakter tarafı eksik) · ⬜ başlanmadı · 👤 proje sahibinin işi

---

## 1. Bugünkü durum (özet)

- **Kurulu:** Unity 6000.3.29f1 (+ Windows IL2CPP modülü), Photon Fusion 2.1.4 + Physics Addon 2.1.3 + Simple KCC 2.1.1, Cinemachine 3.1.8, Splines, AI Navigation 2.0.17,
  MCP for Unity, Multiplayer Play Mode (Player 2 açık). App ID ve bölge (`eu`) gizli dosyada, git'e girmiyor.
- **Çalışan:** kodla oda kurma ve katılma (gerçek Photon sunucusu, 2 oyuncu MPPM ile denendi), yanlış kodda "oda bulunamadı".
- **Ağsız hazır olanlar (Faz 1-8):** girdi okuyucu, hareket/zıplama hesabı, tut-fırlat kuralları, maç akışı ve puanlama,
  3 mini oyunun kuralları, Kolay/Orta/Zor botlar, otomatik bot maçları, geçici ekranlar, İtiş Ringi ve Çöken Zemin yerel deneme sahneleri.
- **Testler:** EditMode 350/350.
- **Dal:** `faz-01b-fusion` (`faz-08-botlar`'ın üstünde). Faz dalları zincir halinde: `faz-01` → … → `faz-08` → `faz-01b-fusion`.
  Bu yüzden Fusion işi eski `faz-01` dalına değil, zincirin ucuna eklendi.
- **Push:** `f77f460`'tan sonraki commit'ler henüz GitHub'da değil (👤 onay bekliyor).

**Asıl eksik olan tek büyük parça:** gerçek **ağ karakteri**. Faz 2-8'deki 🔶 işlerin neredeyse hepsi "karakter ağda yürüyünce"
bağlanacak. Bu yüzden sıradaki iş Faz 1'in kalan adımlarıdır.

---

## 2. Fazlar ve kalan işler

| Faz | Durum | Kalan işler (sırayla) |
|---|---|---|
| 0 Kurulum | ✅ | — |
| 1 Photon Fusion | 🔶 | Adım 7 ağ girdisi (`NetworkInputData`, `OnInput`) · Adım 8 ağ karakteri + `PlayerSpawner` (doğma noktaları, renkler) · Adım 9 ağ fizik denemesi (Physics Addon vs KCC) → karar kaydı · Tick hızı 60 · Adım 10 2-4 oyuncu senkron + 120 ms gecikme testi · "Ayrıl" düğmesi · Adım 11 fazı kapat (PR, `v0.1-faz01`) |
| 2 Karakter hissi | 🔶 | Ağ gövdesi + yer algılayıcı (SphereCast) · Cinemachine eğik kamera (paket kurulu) · `CharacterVisual`'ı gerçek karaktere takma · test parkurunda 10 dk oynayıp ayar · 120 ms testi |
| 3 Tut-fırlat | 🔶 | `GrabbableProp` ağ nesnesi · gecikme telafili oyuncu tutma · fırlatma uçuşu + sersemleme yıldızları · güç halkası görseli · uç durumların ağ sırası · gecikme testi |
| 4 Mini oyun çerçevesi | 🔶 | `MinigameBase` (NetworkBehaviour) + `EmptyArena` sahnesi · `MatchManager` ağ sarmalayıcısı · sahneler arası karakter taşıma kararı · lobi isteklerinin host'a gitmesi · bot girdisini host'ta karaktere bağlama · kopunca bot devralma |
| 5 İtiş Ringi | 🔶 | `ItisRingiMinigame` · Build listesine ekleme · elenme/izleyici · Cinemachine Target Group · gerçek karakterle oyun testi + denge (karar #2) · önizlemeyi silme |
| 6 Çöken Zemin | 🔶 | Karo durumunun ağda tek dizi olarak eşlenmesi · `CokenZeminMinigame` · tut-fırlat taktiği denemesi · oyun testi + tur süresi (karar #3) · önizlemeyi silme |
| 7 Sıcak Bomba | 🔶 | Bomba ağ nesnesi (gizli süre yalnızca host'ta) · `SicakBombaMinigame` · oyun testi · önizlemeyi silme |
| 8 Botlar | 🔶 | NavMesh pişirme (paket kurulu) ve Sıcak Bomba'da engel etrafından dolaşma · kopunca bot devralma (ağ) · gerçek karakterle bot ayarı |
| 9 Arayüz | ⬜ | Ana menü, lobi, tanıtım, sonuç, skor, final, izleyici ekranları (geçici ekranların yerine) |
| 10 Yerelleştirme + ayarlar | ⬜ | Dil seçimi, ses/grafik/tuş ayarları, Türkçe karakterli sabit font atlası (HATIRLATMALAR #6) |
| 11 Görsel/ses cila | ⬜ | Toon görünüm, efektler, ekran sarsıntısı, sesler, `PC_RPAsset` Volume Profile düzeltmesi (HATIRLATMALAR #5) |
| 12 Modüler karakter | ⬜ | Kostüm slotları, ağda eşlenmesi · önce tema ve isim kararı (👤) |
| 13 Test/optimizasyon/Steam | ⬜ | Hata listesi, 60 FPS, Steam build |

**MVP = Faz 0-10.** Faz 11-13 yayına hazır sürüm içindir.

---

## 3. Sıradaki adımlar (bu sırayla)

1. ✅ **Ağ girdisi (F01 Adım 7)** — `c775f5d`: `PlayerInputReader` → `NetworkInputData` (Move, Jump, Grab).
2. ✅ **Ağ karakteri (F01 Adım 8)** — `c775f5d`: `PlayerCharacter` (CharacterController + Fusion NetworkCharacterController, yer algılama
   CharacterController'dan), `PlayerSpawner`, oda kurunca Sandbox açılır, kopunca menüye dönülür. Tek kişilik testte koşma/zıplama/geri doğma çalıştı.
   Not: Unity penceresi odakta değilken klavye oyuna gitmez; MCP testlerinde girdi doğrudan ağ girdisine verildi.
   - ✅ 2 oyunculu ağ testi (2026-11-27): Player 2 kodla katıldı, iki yönde akıcı hareket, kapsüller çarpışıyor, tuşlara anında tepki.
   - ✅ Renk/doğma sırası düzeltildi (`PlayerSlot`: Fusion oyuncu numarası 1'den başlıyor).
3. **⏭️ SIRADAKİ — Ağ fizik denemesi (F01 Adım 9):** Simple KCC 2.1.1 kuruldu. Şu anki yöntem (Unity CharacterController +
   NetworkCharacterController) ile Simple KCC'yi karşılaştır; itme/fırlatma için Physics Addon (NetworkRigidbody3D) ile bomba/kutu dene.
   Eski metin: küçük deneme sahnesinde iki yöntem, 1 saat sınırı → `docs/kararlar/` kaydı. Gerekirse 👤'e sorulur.
4. **Senkron testi (F01 Adım 10):** MPPM ile 2-4 oyuncu, 120 ms gecikme simülasyonu. 👤 Player 2 penceresinden oynar.
5. **Faz 1'i kapat:** "Ayrıl" düğmesi, plan güncellemesi, PR → `main`, etiket `v0.1-faz01`. (👤 push/PR onayı)
6. **Kamera ve his (F02):** Cinemachine eğik kamera, görsel esneme, parkurda ayar. 👤 "10 dk oyna" geri bildirimi.
7. **Tut-fırlat ağda (F03).**
8. **Mini oyun çerçevesi ağda (F04)** → ardından üç mini oyunun ağ sürümleri (F05-F07) ve botların karaktere bağlanması (F08).
9. **MVP ekranları (F09-F10).**

Her adımın sonunda: derleme temiz, testler geçiyor, MCP ile Play testi, 👤'e commit onayı.

---

## 4. Proje sahibinden beklenenler (👤)

| # | Ne | Ne zaman |
|---|---|---|
| 1 | Bu oturumdaki commit'lerin ve dalların push onayı | İstediğin zaman |
| 2 | Klasörü bir üst seviyeye taşıma (`Desktop\Projects\TasimaBetigi.ps1`, VS Code ve Unity kapalıyken) | İstediğin zaman; ertelendi |
| 3 | İtiş Ringi yerel deneme sahnesi (`Scenes/Minigames/LocalPlay_ItisRingi`) için oynanış geri bildirimi | Ağ karakteri gelmeden de olur |
| 4 | Senkron testlerinde Player 2 penceresinden katılıp oynamak | Sıradaki adım 4 |
| 5 | Bir arkadaşla internet üzerinden bağlantı testi (basit Windows build) | Faz 1 kapanmadan önce |
| 6 | Karakter teması ve oyunun adı | Faz 12'den önce |

---

## 5. Bilinen tuzaklar (kısa)

- **MPPM + Fusion:** sanal oyuncuda "Failed to load NetworkProjectConfigAsset" → F01 "Sık hatalar" tablosundaki çözüm.
- MCP yalnızca ana editöre bağlanır; Player 2'yi 👤 elle kullanır ve ana editör Play modunda olmalıdır.
- Player 2, ana editörde açık olan sahneyi kopyalar ama MCP'nin sonradan yaptığı sahne değişikliklerini kaçırabilir. Test öncesi ana editörde
  DevLobby açık olmalı; Player 2 yanlış sahnedeyse kapatılıp açılır (MPPM penceresinde işaret kaldır/koy).
- Ağ kodu `Kaos.Network` derlemesinde (`Scripts/Network/Fusion/`); Fusion'ın weave listesinde olmalı (`NetworkProjectConfig.fusion` → `AssembliesToWeave`).
- `PhotonAppSettings.asset` git'e girmez; yeni bilgisayarda Fusion Hub'a App ID yeniden girilir, Fixed Region `eu` yapılır.
