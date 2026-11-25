# GÜNCEL DURUM — KAOS

> **Her yeni sohbet buradan başlar; her oturumun sonunda güncellenir** (kural: `CLAUDE.md`).
> **Son güncelleme:** 2026-11-25, 5. oturumun sonu.

---

## 1. Tek bakışta

| Konu | Durum |
|---|---|
| Açık dal | **`faz-06-coken-zemin`** (en son dal; GitHub'da). Dallar üst üste: faz-04 → faz-05 → faz-06 |
| Aşama | Faz 0 ✅ · Faz 1-4: indirmesiz adımlar ✅ · Faz 5 (İtiş Ringi) ve Faz 6 (Çöken Zemin): **oynanış mantığı, Kolay bot, sahne, ağsız önizleme ✅** · Faz 7: başlanmadı |
| **Öncelik** | **Önce oynanış mantığı**; arayüz ve güzelleştirme oynanış oturduktan sonra (karar: [docs/kararlar/2026-11-25_oncelik_oynanis.md](docs/kararlar/2026-11-25_oncelik_oynanis.md)) |
| Çalışma şekli | **İndirme yapılmıyor** (proje sahibinin kararı; onaysız indirme yok, çok internet harcayan işler önce raporlanır) |
| Testler | EditMode **272/272** ✅ · PlayMode **33/33** ✅ |
| Depo | Her şey commit'li ve GitHub'a gönderilmiş |
| Ayrıntılı günlük | [docs/plan/INDIRMESIZ_CALISMA.md](docs/plan/INDIRMESIZ_CALISMA.md): adım adım ne yapıldı, ne bekliyor |

---

## 2. Yeni sohbete başlarken (sırayla)

1. Bu dosyayı, sonra `CLAUDE.md`'deki listeyi (vizyon, yol haritası, aktif faz planı, kararlar, hatırlatmalar) ve
   `docs/plan/INDIRMESIZ_CALISMA.md`'yi oku.
2. `git branch --show-current` → `faz-06-coken-zemin` olmalı (ya da bu dosyada yazan son dal).
3. Unity açık ve MCP sunucusu çalışıyor mu? `ToolSearch` ile "UnityMCP" aranınca `mcp__UnityMCP__...` araçları çıkmalı.
   Çıkmıyorsa: `docs/plan/F00_KURULUM.md` Bölüm 0, "Yol harfi tuzağı". **Unity kapalıysa** testler komut satırından (Bölüm 6).
4. `mcpforunity://editor/state` içinde `is_paused` **false** olmalı (Bölüm 6, "Pause tuzağı").
5. Proje sahibine sor: **indirme durumu değişti mi?** (Fusion SDK, Cinemachine, Unity yaması). Değiştiyse Bölüm 4.1'den başla.
6. Başlangıç doğrulaması: EditMode ve PlayMode testlerini çalıştır (272 ve 33 geçmeli). PlayMode sonrası Bölüm 6'daki ayar kontrolü.

---

## 3. Bugün yapılanlar (2026-11-25)

| Oturum | Yapılanlar |
|---|---|
| 1-2 (Faz 4) | Puanlama/sıralama, tekrarsız seçici, `MatchFlow` + final düellosu, `DumbBot`, geçici akış ekranları, lobi (bkz. günlük) |
| 3 (karar) | **Öncelik kararı:** önce oynanış, arayüz ve cila sonra → `docs/kararlar/2026-11-25_oncelik_oynanis.md` |
| 3 (Faz 5, İtiş Ringi) | Ortak `EliminationTracker`; `RingShrinkSchedule` + `ItisRingiRules` (çap 16 → 5 m, 3 halka 20/35/50. sn, 1,5 sn titreme, 90 sn); `RingEasyBot`; halka platformu `RingPlatform`; sahne + ağsız önizleme |
| 3 (Faz 6, Çöken Zemin) | `TileGrid` + `CokenZeminRules` (2 kat 12×12, 1 sn çökme, 120 sn); `FloorEasyBot` (açık alana yönelir, süre hesaplı geçer, sıkışınca zıplar); `TileFloor`; sahne + ağsız önizleme |

**Unity'de görmek için (ağsız önizlemeler; gerçek karakter değil, kapsüller kayar, tut/fırlat yok):**
- `Assets/_Project/Scenes/Minigames/ItisRingi` → Play: halkalar 20/35/50. sn'de titreyip düşer, botlar ortada kalır.
  Hızlandırmak için Hierarchy'de `ItisRingiPreview (GEÇİCİ)` > Inspector > `Time Scale` (en fazla 4).
- `Assets/_Project/Scenes/Minigames/CokenZemin` → Play: botların bastığı karolar titreyip çöker, üstten düşen alt kata iner.
- Olaylar (düşme, elenme, tur sonucu) **Console**'a yazılır: `Window > General > Console`.
- Maç akışı denemesi: `Assets/_Project/Scenes/MatchFlowDemo` (Faz 4).

---

## 4. Eksik kalanlar

### 4.1 İndirme bekleyenler (gelince bu sırayla)
1. **Photon Fusion 2 SDK** + Photon hesabı/App ID → gerçek karakter, ağ, `MinigameBase`/`MatchManager`, mini oyun sınıfları
   (`ItisRingiMinigame`, `CokenZeminMinigame`), botların karaktere bağlanması. **Oynanışı gerçekten denemek için en önemli indirme budur.**
2. **Fusion Physics Addon ve/veya Simple KCC** → ağ fizik yöntemi denemesi.
3. **Cinemachine 3** → kamera (Faz 2), Target Group (Faz 5).
4. **Unity 6000.3 son yaması** (yaklaşık 10-15 GB) → `HATIRLATMALAR.md` #1.

### 4.2 Proje sahibinin kararını bekleyenler
1. **İtiş Ringi, süre dolunca:** şu an kalanlar ortak 1. (3'er puan). Önizlemede kimse itmeyince 4 bot da 5 m'lik dairede 90 sn'yi
   tamamladı. Seçenekler: (a) böyle kalsın, (b) süre dolunca ortadaki daire de küçülsün/düşsün (ani ölüm), (c) süre kısalsın.
2. **Çöken Zemin tur süresi:** 4 Kolay botla tur ~26 sn sürüyor (üst kat ~12 sn'de tükeniyor). Daha uzun olsun mu?
   Seçenekler: ızgarayı büyütmek (ör. 14×14), 3 kat, ya da olduğu gibi (gerçek oyuncular farklı oynar; karakter gelince bakarız).
   Çökme süresi 1 sn vizyonda kesin, değiştirilmedi.
3. Tutan oyuncu **2,5 sn sonra otomatik bıraksın mı?** (F03 Adım 6)
4. Tut-fırlat **uç durum kuralları** uygun mu? (F03 Bölüm 6.0)
5. **Final düellosu kuralı** uygun mu? (eşit birinciler ek tur oynar, düello puanı eklenmez, kazanan 1., diğerleri ortak 2.)
6. **Ekran süreleri** (tanıtım 5, geri sayım 3, tur sonucu 4, skor 4, düello duyurusu 3 sn) ve lobide "Başlat" düğmesi istenip istenmediği.
7. Önceden açık: karakter teması ve oyunun adı (Faz 12'den önce).

### 4.3 Küçük bekleyen işler
- `HATIRLATMALAR.md` #5 (PC görüntü ayarında kırık efekt bağlantısı, Faz 11) ve #6 (Türkçe sabit font atlası, Faz 9/10).
- Mini oyun sahnelerini Build listesine eklemek (Fusion ile sahne yükleme gelince).

---

## 5. Sıradaki iş: Faz 7 (Sıcak Bomba) oynanış mantığı

Dal **`faz-07-sicak-bomba`**, `faz-06-coken-zemin`'in üstüne açılacak. Plan: [docs/plan/F07_SICAK_BOMBA.md](docs/plan/F07_SICAK_BOMBA.md). Vizyon 7.1.

1. **Bomba kuralları (saf C#):** tur başında rastgele bir oyuncuda bomba; görünmeyen süre (10-20 sn) sonra patlar, tutan elenir;
   çarpışma ya da fırlatmayla aktarım (aktarımdan hemen sonra geri alma engeli); yeni bomba; son kalan kazanır. Ortak `EliminationTracker`.
2. **Kolay bot:** bombası varken en yakın rakibe koş/fırlat; bombası yokken bombalıdan kaç.
3. **Sahne iskeleti** (küçük engelli arena, yer tutucu) + **ağsız önizleme** (aynı yöntem).
4. Sonra (indirme gelince): Fusion karakteri → üç mini oyunun ağ sınıfları → gerçek oyun testi.

Kural: her adım test edilir ve commit'lenir; günlük (`INDIRMESIZ_CALISMA.md`) ve bu dosya güncellenir.

---

## 6. Dikkat edilecekler (öğrenilenler)

- **MCP yol harfi:** kayıt hem `C:/...` hem `c:/...` yolunda olmalı (F00 Bölüm 0).
- **Pause tuzağı:** Unity'nin üstteki **Pause** düğmesi basılı kalırsa PlayMode testleri "başlamadı, zaman aşımı" ile düşer.
  Kontrol: `mcpforunity://editor/state` → `play_mode.is_paused`. Düzeltme: `EditorApplication.isPaused = false`.
- **Sahne kurduktan sonra bağlantıları dosyadan doğrula** (2026-11-25): yeniden derlemeden hemen sonra yüklenen bir ScriptableObject
  sahneye boş (`{fileID: 0}`) kaydedilebildi. `grep "settings:" sahne.unity` ile kontrol et; boşsa yeniden ata ve kaydet.
- **Unity kapalıyken test:** `Unity.exe -batchmode -projectPath <proje> -runTests -testPlatform EditMode -testResults <xml> -logFile <log>`
  (`Start-Process -Wait`). İnternet kullanmaz, ~15 sn. Editör açıkken çalışmaz.
- **MCP ile PlayMode testi** sonrasında: `EditorSettings.enterPlayModeOptions = None`, `enterPlayModeOptionsEnabled = false`, `SaveAssets()`.
- **Oynanış ayarı için hızlı simülasyon:** `execute_code` içinde kurallar + bot + basit kinematik döngüsü (önizlemelerin döngüsünün kopyası)
  ile onlarca tur saniyeler içinde koşturulabilir (tur süresi, erken düşüş vb.). C# 6: `in` parametreli yöntemler (`JumpPressed`) çağrılamaz.
- **Arayüz ekran görüntüsü:** MCP `screenshot` kamerayla çeker, Overlay Canvas görünmez → Play'de Canvas'ı geçici `ScreenSpaceCamera` yap.
  Play'de ekran görüntüsü Console'a MCP kaynaklı "PlayerLoop ... called recursively" yazar; oyunla ilgisi yok.
- **Çeviri anahtarı ekleme:** scratchpad `add_loc_keys.py` benzeri betikle üç dosyaya birlikte; Türkçe harfler `\\u015F`, `{0}` ile başlayan değer tırnaklı.
- **Koddan çeviri:** `UiText.Get(anahtar, değerler)`; oyuncu adı `UiText.PlayerName(id)`.
- **Console temizlenmez**; **ekran görüntüleri** `Temp/UIReview/`; **`execute_code`** C# 6 (`UnityEngine.Object` yaz).
- **TMP yedek fontu** git'te "değişti" görünebilir (HATIRLATMALAR #6); **"LF will be replaced by CRLF"** zararsız.

---

## 7. Oturum kapanışı (her seferinde)

1. Bu dosyayı güncelle: tarih, açık dal, aşama, test sayıları, yapılanlar, eksikler, sıradaki iş.
2. İndirmesiz çalışma sürdükçe `docs/plan/INDIRMESIZ_CALISMA.md`'yi de güncelle.
3. Commit (`plan:` öneki) ve push.
4. Proje sahibine kısa rapor: ne yapıldı, ne kaldı, onun yapması gereken bir şey var mı.
