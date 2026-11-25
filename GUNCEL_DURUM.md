# GÜNCEL DURUM — KAOS

> **Her yeni sohbet buradan başlar; her oturumun sonunda güncellenir** (kural: `CLAUDE.md`).
> **Son güncelleme:** 2026-11-25, 7. oturumun sonu.

---

## 1. Tek bakışta

| Konu | Durum |
|---|---|
| Açık dal | **`faz-08-botlar`** (en son dal; GitHub'da). Dallar üst üste: faz-04 → faz-05 → faz-06 → faz-07 → faz-08 |
| Aşama | Faz 0 ✅ · Faz 1-4: indirmesiz adımlar ✅ · Faz 5 (İtiş Ringi), 6 (Çöken Zemin), 7 (Sıcak Bomba): **oynanış mantığı, Kolay bot, sahne, ağsız önizleme ✅** · Faz 8: **zorluk seviyeleri, Orta/Zor taktikleri, otomatik bot maçları, tam maç simülasyonu ✅** |
| **Öncelik** | **Önce oynanış mantığı**; arayüz ve güzelleştirme oynanış oturduktan sonra (karar: [docs/kararlar/2026-11-25_oncelik_oynanis.md](docs/kararlar/2026-11-25_oncelik_oynanis.md)) |
| Çalışma şekli | **İndirme yapılmıyor** (proje sahibinin kararı; onaysız indirme yok, çok internet harcayan işler önce raporlanır) |
| Testler | EditMode **321/321** ✅ · PlayMode **35/35** ✅ |
| Depo | Her şey commit'li ve GitHub'a gönderilmiş |
| Ayrıntılı günlük | [docs/plan/INDIRMESIZ_CALISMA.md](docs/plan/INDIRMESIZ_CALISMA.md): adım adım ne yapıldı, ne bekliyor |

---

## 2. Yeni sohbete başlarken (sırayla)

1. Bu dosyayı, sonra `CLAUDE.md`'deki listeyi (vizyon, yol haritası, aktif faz planı, kararlar, hatırlatmalar) ve
   `docs/plan/INDIRMESIZ_CALISMA.md`'yi oku.
2. `git branch --show-current` → `faz-08-botlar` olmalı (ya da bu dosyada yazan son dal).
3. Unity açık ve MCP sunucusu çalışıyor mu? `ToolSearch` ile "UnityMCP" aranınca `mcp__UnityMCP__...` araçları çıkmalı.
   Çıkmıyorsa: `docs/plan/F00_KURULUM.md` Bölüm 0, "Yol harfi tuzağı". **Unity kapalıysa** testler komut satırından (Bölüm 6).
4. `mcpforunity://editor/state` içinde `is_paused` **false** olmalı (Bölüm 6, "Pause tuzağı").
5. Proje sahibine sor: **indirme durumu değişti mi?** (Fusion SDK, Cinemachine, Unity yaması). Değiştiyse Bölüm 4.1'den başla.
6. Başlangıç doğrulaması: EditMode ve PlayMode testlerini çalıştır (321 ve 35 geçmeli). PlayMode sonrası Bölüm 6'daki ayar kontrolü.

---

## 3. Bugün yapılanlar (2026-11-25)

| Oturum | Yapılanlar |
|---|---|
| 1-2 (Faz 4) | Puanlama/sıralama, tekrarsız seçici, `MatchFlow` + final düellosu, `DumbBot`, geçici akış ekranları, lobi (bkz. günlük) |
| 3 (karar) | **Öncelik kararı:** önce oynanış, arayüz ve cila sonra → `docs/kararlar/2026-11-25_oncelik_oynanis.md` |
| 3 (Faz 5, İtiş Ringi) | Ortak `EliminationTracker`; `RingShrinkSchedule` + `ItisRingiRules` (çap 16 → 5 m, 3 halka 20/35/50. sn, 1,5 sn titreme, 90 sn); `RingEasyBot`; halka platformu `RingPlatform`; sahne + ağsız önizleme |
| 5 (Faz 8, Botlar) | `BotDifficulty` + Kolay/Orta/Zor varlıkları; `RingBot`/`FloorBot`/`BombBot` zorluğa bağlı + Orta/Zor taktikleri; `BotMatchSimulator` (gerçek tut-fırlat kurallarıyla otomatik bot maçları), `FullMatchSimulator` (MatchFlow + 3 mini oyun, 10 tur). Zorluk sıralaması testle sabit |
| 4 (Faz 7, Sıcak Bomba) | `SicakBombaRules` (gizli 10-20 sn, çarparak/fırlatarak aktarma, 0,5 sn geri verme koruması, yerde 3 sn → en yakına, 2 sn sonra yeni bomba); `BombEasyBot`; engelli arena + ağsız önizleme (bomba kırmızı yanıp söner) |
| 3 (Faz 6, Çöken Zemin) | `TileGrid` + `CokenZeminRules` (2 kat 12×12, 1 sn çökme, 120 sn); `FloorEasyBot` (açık alana yönelir, süre hesaplı geçer, sıkışınca zıplar); `TileFloor`; sahne + ağsız önizleme |

**Unity'de görmek için (ağsız önizlemeler; gerçek karakter değil, kapsüller kayar, tut/fırlat yok):**
- `Assets/_Project/Scenes/Minigames/ItisRingi` → Play: halkalar 20/35/50. sn'de titreyip düşer, botlar ortada kalır.
  Hızlandırmak için Hierarchy'de `ItisRingiPreview (GEÇİCİ)` > Inspector > `Time Scale` (en fazla 4).
- `Assets/_Project/Scenes/Minigames/CokenZemin` → Play: botların bastığı karolar titreyip çöker, üstten düşen alt kata iner.
- `Assets/_Project/Scenes/Minigames/SicakBomba` → Play: bomba taşıyanın başının üstünde, patlamaya yaklaştıkça hızlı yanıp söner; fırlatma/kapma/patlama Console'da.
- Üç önizlemede de Hierarchy'de `...Preview (GEÇİCİ)` nesnesini seç → Inspector'da **Bot Level** (Easy/Medium/Hard) seçip Play'e bas.
- Olaylar (düşme, elenme, tur sonucu) **Console**'a yazılır: `Window > General > Console`.
- Maç akışı denemesi: `Assets/_Project/Scenes/MatchFlowDemo` (Faz 4).

---

## 4. Eksik kalanlar

### 4.1 İndirme bekleyenler (gelince bu sırayla)
1. **Photon Fusion 2 SDK** + Photon hesabı/App ID → gerçek karakter, ağ, `MinigameBase`/`MatchManager`, mini oyun sınıfları
   (`ItisRingiMinigame`, `CokenZeminMinigame`, `SicakBombaMinigame`), botların karaktere bağlanması. **Oynanışı gerçekten denemek için en önemli indirme budur.**
2. **Fusion Physics Addon ve/veya Simple KCC** → ağ fizik yöntemi denemesi.
3. **Cinemachine 3** → kamera (Faz 2), Target Group (Faz 5).
4. **AI Navigation** paketi (`com.unity.ai.navigation`) → Faz 8 NavMesh (engelli arenada yol bulma). Kurulu değil.
5. **Unity 6000.3 son yaması** (yaklaşık 10-15 GB) → `HATIRLATMALAR.md` #1.

### 4.2 Proje sahibinin kararını bekleyenler
1. **İtiş Ringi, süre dolunca:** şu an kalanlar ortak 1. (3'er puan). Önizlemede kimse itmeyince 4 bot da 5 m'lik dairede 90 sn'yi
   tamamladı. Seçenekler: (a) böyle kalsın, (b) süre dolunca ortadaki daire de küçülsün/düşsün (ani ölüm), (c) süre kısalsın.
2. **Çöken Zemin tur süresi:** 4 Kolay botla tur ~26 sn sürüyor (üst kat ~12 sn'de tükeniyor). Daha uzun olsun mu?
   Seçenekler: ızgarayı büyütmek (ör. 14×14), 3 kat, ya da olduğu gibi (gerçek oyuncular farklı oynar; karakter gelince bakarız).
   Çökme süresi 1 sn vizyonda kesin, değiştirilmedi.
3. **İtiş Ringi dengesi (bot simülasyonu):** tur ~16 sn; her fırlatma bir eleme, halkalar 20. sn'de düşmeye başladığı için küçülme neredeyse
   devreye girmiyor. Seçenekler: fırlatmayı zayıflatmak (min/max hız 8/18 m/sn), platformu büyütmek, halkaları erken düşürmek, ya da
   gerçek karakterle görene kadar beklemek. **Tut-fırlat:** tutulan hızlı basarsa ~0,6 sn'de kurtuluyor (8 basış); uygun mu?
4. **Sıcak Bomba tasarım soruları** (plan önerileri şimdilik uygulandı, ayar dosyasından değişir): bombayı yeni alan 0,5 sn geri veremez;
   fırlatılan bomba yerden kapılır, 3 sn kimse almazsa en yakına geçer; taşıyan %10 hızlı koşar. **Eklenen kural:** bomba yerdeyken
   (fırlatılmışken) patlarsa son fırlatan elenir. Simülasyonda tur ~49 sn, uygun görünüyor.
5. Tutan oyuncu **2,5 sn sonra otomatik bıraksın mı?** (F03 Adım 6)
6. Tut-fırlat **uç durum kuralları** uygun mu? (F03 Bölüm 6.0)
7. **Final düellosu kuralı** uygun mu? (eşit birinciler ek tur oynar, düello puanı eklenmez, kazanan 1., diğerleri ortak 2.)
8. **Ekran süreleri** (tanıtım 5, geri sayım 3, tur sonucu 4, skor 4, düello duyurusu 3 sn) ve lobide "Başlat" düğmesi istenip istenmediği.
9. Önceden açık: karakter teması ve oyunun adı (Faz 12'den önce).

### 4.3 Küçük bekleyen işler
- `HATIRLATMALAR.md` #5 (PC görüntü ayarında kırık efekt bağlantısı, Faz 11) ve #6 (Türkçe sabit font atlası, Faz 9/10).
- Mini oyun sahnelerini Build listesine eklemek (Fusion ile sahne yükleme gelince).

---

## 5. Sıradaki iş (indirmesiz, önce oynanış)

Üç mini oyunun kuralları, botları (3 zorluk) ve tam maç akışı ağsız olarak hazır ve simülasyonla sınandı. İndirmesiz kalan oynanış işleri:

1. **Faz 8 Adım 6 (mantık):** lobide boş koltukları botla doldurma ve oda sahibinin bot zorluğu seçmesi (`LobbyState`'e bot oyuncular;
   botlar hep hazır). Geçici lobi ekranına yalnızca gereken düğmeler. `MatchFlowDemo` / `FullMatchSimulator` ile denenir.
2. **Denge kararlarından gelecek ayarlar** (Bölüm 4.2: İtiş Ringi fırlatma/küçülme, Çöken Zemin tur süresi, Sıcak Bomba kuralları):
   karar gelince ayar dosyaları değiştirilir ve simülasyonla yeniden ölçülür.
3. Sonrası indirme ister: **Photon Fusion 2** (gerçek karakter + ağ; oynanışı gerçekten denemenin tek yolu), **AI Navigation** (NavMesh), **Cinemachine 3**.

Kural: her adım test edilir ve commit'lenir; günlük (`INDIRMESIZ_CALISMA.md`) ve bu dosya güncellenir.

---

## 6. Dikkat edilecekler (öğrenilenler)

- **MCP yol harfi:** kayıt hem `C:/...` hem `c:/...` yolunda olmalı (F00 Bölüm 0).
- **Pause tuzağı:** Unity'nin üstteki **Pause** düğmesi basılı kalırsa PlayMode testleri "başlamadı, zaman aşımı" ile düşer.
  Kontrol: `mcpforunity://editor/state` → `play_mode.is_paused`. Düzeltme: `EditorApplication.isPaused = false`.
- **Sahne kurduktan sonra bağlantıları dosyadan doğrula** (2026-11-25, iki kez yaşandı): yeni bir betik derlendikten hemen sonraki
  `execute_code` çağrısında `LoadAssetAtPath` ScriptableObject'i "null" döndürebiliyor ve sahneye boş (`{fileID: 0}`) kaydediliyor.
  Çözüm: varlıkları ayrı bir çağrıda yükle/ata; sonra `grep "settings:" sahne.unity` ile kontrol et.
- **Unity kapalıyken test:** `Unity.exe -batchmode -projectPath <proje> -runTests -testPlatform EditMode -testResults <xml> -logFile <log>`
  (`Start-Process -Wait`). İnternet kullanmaz, ~15 sn. Editör açıkken çalışmaz.
- **MCP ile PlayMode testi** sonrasında: `EditorSettings.enterPlayModeOptions = None`, `enterPlayModeOptionsEnabled = false`, `SaveAssets()`.
- **Bot/denge ölçümü:** `DevTools/BotMatchSimulator.RunRing/RunFloor/RunBomb` ve `DevTools/FullMatchSimulator.Run` `execute_code`'dan
  çağrılabilir (yüzlerce tur saniyeler içinde). Örnekler: `docs/plan/INDIRMESIZ_CALISMA.md` Bölüm 10 bulguları.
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
