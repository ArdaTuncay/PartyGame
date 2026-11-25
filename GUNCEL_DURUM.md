# GÜNCEL DURUM — KAOS

> **Her yeni sohbet buradan başlar; her oturumun sonunda güncellenir** (kural: `CLAUDE.md`).
> **Son güncelleme:** 2026-11-25, 4. oturumun sonu.

---

## 1. Tek bakışta

| Konu | Durum |
|---|---|
| Açık dal | **`faz-04-mini-oyun-cercevesi`** (en son dal; GitHub'da). Dal değiştirme: Unity'deki dosyalar değişir |
| Aşama | Faz 0 ✅ · Faz 1, 2, 3, 4: **indirme gerektirmeyen adımlar ✅** · Faz 5: başlanmadı |
| **Öncelik** | **Önce oynanış mantığı**; arayüz ve güzelleştirme oynanış oturduktan sonra (karar: [docs/kararlar/2026-11-25_oncelik_oynanis.md](docs/kararlar/2026-11-25_oncelik_oynanis.md)) |
| Çalışma şekli | **İndirme yapılmıyor** (proje sahibinin kararı, 2026-11-24; 2026-11-25'te tekrarlandı: onaysız indirme yok, çok internet harcayan işler önce raporlanır) |
| Testler | EditMode **193/193** ✅ · PlayMode **24/24** ✅ |
| Depo | Her şey commit'li ve GitHub'a gönderilmiş |
| Ayrıntılı günlük | [docs/plan/INDIRMESIZ_CALISMA.md](docs/plan/INDIRMESIZ_CALISMA.md): adım adım ne yapıldı, ne bekliyor |

---

## 2. Yeni sohbete başlarken (sırayla)

1. Bu dosyayı, sonra `CLAUDE.md`'deki listeyi (vizyon, yol haritası, aktif faz planı, kararlar, hatırlatmalar) ve
   `docs/plan/INDIRMESIZ_CALISMA.md`'yi oku.
2. `git branch --show-current` → `faz-04-mini-oyun-cercevesi` olmalı (ya da bu dosyada yazan son dal).
3. Unity açık ve MCP sunucusu çalışıyor mu? `ToolSearch` ile "UnityMCP" aranınca `mcp__UnityMCP__...` araçları çıkmalı.
   Çıkmıyorsa: `docs/plan/F00_KURULUM.md` Bölüm 0, "Yol harfi tuzağı". **Unity kapalıysa** testler komut satırından (Bölüm 6).
4. `mcpforunity://editor/state` içinde `is_paused` **false** olmalı (Bölüm 6, "Pause tuzağı").
5. Proje sahibine sor: **indirme durumu değişti mi?** (Fusion SDK, Cinemachine, Unity yaması). Değiştiyse Bölüm 4.1'den başla.
6. Başlangıç doğrulaması: EditMode ve PlayMode testlerini çalıştır (193 ve 24 geçmeli). PlayMode sonrası Bölüm 6'daki ayar kontrolü.

---

## 3. Bugün yapılanlar (2026-11-25, iki oturum)

| Faz / dal | Yapılanlar |
|---|---|
| 4 / `faz-04-mini-oyun-cercevesi` | **1. oturum (Unity kapalıydı, komut satırı testleri):** puanlama ve sıralama, tekrarsız mini oyun seçici, `MinigameDefinition` + Boş Arena tanımı, maç akışı `MatchFlow` + final düellosu, girdi soyutlaması + test botu `DumbBot` |
| | **2. oturum (Unity + MCP):** **Adım 6:** geçici akış ekranları (tanıtım, 3-2-1, oyun, tur sonucu, skor, düello duyurusu, final + düğmeler). **Adım 7:** lobi (tur sayısı 5/10/15 yalnızca oda sahibinde, "Hazırım", herkes hazır olunca maç başlar, finalden lobiye dönüş). Ağsız deneme sahnesi `MatchFlowDemo` |

**Unity'de görmek için (ağsız deneme):**
1. `Project` penceresi > `Assets/_Project/Scenes/MatchFlowDemo` çift tık → **Play**.
2. Lobi açılır: sen "Oyuncu 1 (oda sahibi)"sin. İstersen 5/10/15'ten birine tıkla, sonra **Hazırım**'a bas.
3. Maç başlar: tanıtım (5 sn) → 3-2-1 → "Oyun sürüyor..." (5 sn, sonra rastgele sıralama) → tur sonucu → skor tablosu → ... → final.
   Birinciler berabere biterse "Final Düellosu!" görünür. Finalde **Tekrar Oyna** ya da **Lobiye Dön**.
4. Bu ekranlar **geçici ve sade**; gerçek arayüz Faz 9'da.

---

## 4. Eksik kalanlar

### 4.1 İndirme bekleyenler (gelince bu sırayla)
1. **Photon Fusion 2 SDK** + Photon hesabı/App ID → Faz 1 Adım 2-3, 5, 7, 8, 10; Faz 2 karakter gövdesi; Faz 3 ağ kısmı;
   Faz 4 `MinigameBase`, `MatchManager` (`MatchFlow` + `LobbyState`'i ağa bağlar), Boş Arena sahnesi, botun karaktere bağlanması.
2. **Fusion Physics Addon ve/veya Simple KCC** → Faz 1 Adım 9 (ağ fizik yöntemi denemesi).
3. **Cinemachine 3** → Faz 2 Adım 7 (kamera); Faz 5 Target Group kamerası.
4. **Unity 6000.3 son yaması** (yaklaşık 10-15 GB) → `HATIRLATMALAR.md` #1.

### 4.2 Proje sahibinin kararını bekleyenler
1. Tutan oyuncu **2,5 sn sonra otomatik bıraksın mı?** (F03 Adım 6; şu an açık, istemezsen ayar 0 yapılır)
2. Tut-fırlat **uç durum kuralları** uygun mu? (F03 Bölüm 6.0: sersem olan tutulabilir, birini tutan tutulursa elindekini bırakır)
3. **Final düellosu kuralı** uygun mu? Birinciler berabereyse yalnızca onlar kısa bir ek tur oynar; düello puanı genel puana
   eklenmez; düelloda da beraberlikte berabere kalanlarla tekrar; kazanan 1., diğer berabere kalanlar ortak 2.
4. **Ekran süreleri**: tanıtım 5, geri sayım 3, tur sonucu 4, skor tablosu 4, düello duyurusu 3 sn
   (`ScriptableObjects/Match/DefaultMatchFlow`, Inspector'dan değiştirilebilir). Demoyu izleyince söyle.
5. **Lobide maç, herkes hazır olunca kendiliğinden başlıyor** (plandaki gibi). Ayrıca oda sahibine "Başlat" düğmesi ister misin?
6. Önceden açık: karakter teması ve oyunun adı (Faz 12'den önce).

### 4.3 Küçük bekleyen işler
- `HATIRLATMALAR.md` #5 (PC görüntü ayarında kırık efekt bağlantısı, Faz 11) ve #6 (Türkçe sabit font atlası, Faz 9/10).

---

## 5. Sıradaki iş: Faz 5 (İtiş Ringi) indirmesiz adımları

Dal **`faz-05-itis-ringi`**, `faz-04-mini-oyun-cercevesi`'nin üstüne açılacak. Plan: [docs/plan/F05_ITIS_RINGI.md](docs/plan/F05_ITIS_RINGI.md).

1. **Küçülme takvimi (saf C#):** halka aşamaları, düşmeden önce 1,5 sn titreme uyarısı, süre sınırı; ayar varlığı + EditMode testleri.
2. **Eleme kaydı (saf C#, ortak):** elenme sırası tick'iyle tutulur, aynı tick = aynı sıra, bitiş koşulu (≤1 canlı ya da süre doldu)
   → `RankingCalculator.FromEliminations`. Tüm mini oyunlar kullanacak (`Minigames/Common`).
3. **İtiş Ringi tanımı:** `MinigameDefinition` varlığı + TR/EN metinleri (ad, kural, kontroller).
4. **Sahne iskeleti (MCP):** `Scenes/Minigames/ItisRingi.unity`, yer tutucu 4 eşmerkezli halka, ölüm bölgesi tetikleyicisi, 4 doğma noktası.
   Kamera Cinemachine bekliyor → şimdilik sabit eğik kamera.
5. **Kolay bot mantığı (saf C#):** kenara yaklaşınca merkeze dön, yakındaki rakibe yürü; `ICharacterInputSource` olarak. Testli.
6. Fusion gelince: `ItisRingiMinigame : MinigameBase`, ağda halka düşüşü, elenme efekti.

Kural: her adım test edilir ve commit'lenir; günlük (`INDIRMESIZ_CALISMA.md`) ve bu dosya güncellenir.

---

## 6. Dikkat edilecekler (öğrenilenler)

- **MCP yol harfi:** kayıt hem `C:/...` hem `c:/...` yolunda olmalı (F00 Bölüm 0).
- **Pause tuzağı (2026-11-25):** Unity'nin üstteki **Pause** düğmesi basılı kalırsa PlayMode testleri "başlamadı, zaman aşımı" ile düşer.
  Kontrol: `mcpforunity://editor/state` → `play_mode.is_paused`. Düzeltme: `EditorApplication.isPaused = false` (ve takılan Play'den çık).
- **Unity kapalıyken test:** PowerShell'de
  `& "C:\Program Files\Unity\Hub\Editor\6000.3.8f1\Editor\Unity.exe" -batchmode -projectPath <proje> -runTests -testPlatform EditMode -testResults <dosya.xml> -logFile <dosya.log>`
  (`Start-Process -Wait` ile). İnternet kullanmaz, ~15 sn. Editör açıkken çalışmaz (proje kilitli).
- **MCP ile PlayMode testi:** sonrasında `EditorSettings.enterPlayModeOptions = None`, `enterPlayModeOptionsEnabled = false`,
  `AssetDatabase.SaveAssets()`; `ProjectSettings/EditorSettings.asset` git'te değişmiş görünmemeli (F01 Sık hatalar).
- **Arayüz ekran görüntüsü:** MCP'nin `screenshot`'ı kamerayla çekiyor ve "Screen Space - Overlay" Canvas'ı göstermiyor.
  Play modunda Canvas'ı geçici olarak `ScreenSpaceCamera` + `worldCamera = Camera.main` yap (Play'den çıkınca geri döner), sonra çek.
  Ekranları tek tek görmek için demo betiğini `enabled = false` yapıp `MatchFlowScreens.Show...` yöntemlerini örnek veriyle çağır.
  Play'de ekran görüntüsü alınca Console'a MCP'nin kendi aracından "PlayerLoop ... called recursively" hatası düşer (`ScreenshotUtility.cs`); oyunla ilgisi yok.
- **Çeviri tablosuna anahtar ekleme:** scratchpad'deki `add_loc_keys.py` gibi bir betikle üç dosyaya birlikte (`UI Shared Data`, `UI_tr`, `UI_en`):
  aynı `m_Id`, değerler çift tırnaklı, Türkçe harfler `\u015F` biçiminde, `{0}` ile başlayan değer mutlaka tırnaklı. Kalıcı test her anahtarın TR/EN dolu olduğunu denetler.
- **Koddan çeviri okumak:** `UiText.Get(anahtar, değerler)`; oyuncu adı `UiText.PlayerName(id)`.
- **Console temizlenmez** (create-ui skill kuralı; proje sahibinin kayıtları silinir).
- **`execute_code`** eski C# 6 derleyicisiyle çalışıyor (`out var`, tuple yok; `Object` yerine `UnityEngine.Object`); dosya silme engelli → `manage_asset delete`.
- **Ekran görüntüleri** `Temp/UIReview/` içine (depoya girmez).
- **TMP yedek fontu** yeni karakter görünce kendini günceller; git'te "değişti" görünebilir (HATIRLATMALAR #6).
- Git'teki **"LF will be replaced by CRLF"** uyarıları zararsızdır.

---

## 7. Oturum kapanışı (her seferinde)

1. Bu dosyayı güncelle: tarih, açık dal, aşama, test sayıları, yapılanlar, eksikler, sıradaki iş.
2. İndirmesiz çalışma sürdükçe `docs/plan/INDIRMESIZ_CALISMA.md`'yi de güncelle.
3. Commit (`plan:` öneki) ve push.
4. Proje sahibine kısa rapor: ne yapıldı, ne kaldı, onun yapması gereken bir şey var mı.
