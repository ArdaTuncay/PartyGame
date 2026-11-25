# GÜNCEL DURUM — KAOS

> **Her yeni sohbet buradan başlar; her oturumun sonunda güncellenir** (kural: `CLAUDE.md`).
> **Son güncelleme:** 2026-11-25, 3. oturumun sonu.

---

## 1. Tek bakışta

| Konu | Durum |
|---|---|
| Açık dal | **`faz-04-mini-oyun-cercevesi`** (en son dal; GitHub'da). Dal değiştirme: Unity'deki dosyalar değişir |
| Aşama | Faz 0 ✅ · Faz 1, 2, 3: **indirme gerektirmeyen adımlar ✅** · Faz 4: **ağsız mantık adımları ✅**, geçici ekranlar sırada |
| Çalışma şekli | **İndirme yapılmıyor** (proje sahibinin kararı, 2026-11-24; 2026-11-25'te tekrarlandı: onaysız indirme yok, çok internet harcayan işler önce raporlanır) |
| Testler | EditMode **175/175** ✅ · PlayMode **11/11** ✅ |
| Depo | Her şey commit'li ve GitHub'a gönderilmiş (yalnızca TMP yedek fontu "değişti" görünebilir, HATIRLATMALAR #6) |
| Ayrıntılı günlük | [docs/plan/INDIRMESIZ_CALISMA.md](docs/plan/INDIRMESIZ_CALISMA.md): adım adım ne yapıldı, ne bekliyor |

---

## 2. Yeni sohbete başlarken (sırayla)

1. Bu dosyayı, sonra `CLAUDE.md`'deki listeyi (vizyon, yol haritası, aktif faz planı, kararlar, hatırlatmalar) ve
   `docs/plan/INDIRMESIZ_CALISMA.md`'yi oku.
2. `git branch --show-current` → `faz-04-mini-oyun-cercevesi` olmalı (ya da bu dosyada yazan son dal).
3. Unity açık ve MCP sunucusu çalışıyor mu? `ToolSearch` ile "UnityMCP" aranınca `mcp__UnityMCP__...` araçları çıkmalı.
   Çıkmıyorsa: `docs/plan/F00_KURULUM.md` Bölüm 0, "Yol harfi tuzağı".
   **Unity kapalıysa** testler komut satırından çalıştırılabilir (Bölüm 6, "Unity kapalıyken test").
4. Proje sahibine sor: **indirme durumu değişti mi?** (Fusion SDK, Cinemachine, Unity yaması). Değiştiyse Bölüm 4.1'den başla.
5. Başlangıç doğrulaması: EditMode ve PlayMode testlerini çalıştır (175 ve 11 geçmeli). PlayMode sonrası Bölüm 6'daki ayar kontrolü.

---

## 3. Bu oturumda yapılanlar (2026-11-25)

Unity editörü kapalıydı (MCP bağlanmadı); tüm testler Unity'nin komut satırı moduyla çalıştırıldı. İndirme yapılmadı.

| Faz / dal | Yapılanlar |
|---|---|
| 4 / `faz-04-mini-oyun-cercevesi` | **Adım 2:** sıralama ve puan (`RankingCalculator`, `PointsTable`; aynı anda elenen aynı sıra, sonraki sıra atlanır) · **Adım 3:** tekrarsız mini oyun seçici (`MinigameSelector`) · **Adım 4 (ağsız):** `MinigameDefinition` + `EmptyArena.asset` + "Boş Arena" TR/EN metinleri · **Adım 5 (mantık):** `MatchFlow` maç akışı, `MatchScoreboard`, `DefaultMatchFlow.asset` (5 / 3 / 4 / 4 / 3 sn), **final düellosu** · **Adım 8 (mantık):** `ICharacterInputSource` + `DumbBot` |

**Final düellosunun çalışma şekli (kontrol etmen için):** son turdan sonra birinciler berabereyse kısa bir
"Final düellosu!" duyurusu, sonra yalnızca onlar bir mini oyun oynar. Düello puanı genel puana eklenmez, yalnızca
birinciyi belirler. Düelloda da beraberlik olursa (ör. aynı anda düştüler) berabere kalanlarla tekrar oynanır.
Kazanan 1. olur; diğer berabere kalanlar ortak 2.

**Unity'de görmek için:**
- `Project` penceresi > `Assets/_Project/ScriptableObjects/Minigames/EmptyArena` ve `.../Match/DefaultMatchFlow`'a tıkla → `Inspector`'da ayarlar görünür.
- **Testler:** `Window > General > Test Runner` → `EditMode` → `Run All` → 175 test yeşil.

---

## 4. Eksik kalanlar

### 4.1 İndirme bekleyenler (gelince bu sırayla)
1. **Photon Fusion 2 SDK** + Photon hesabı/App ID → Faz 1 Adım 2-3, 5, 7, 8, 10; Faz 2 karakter gövdesi; Faz 3 ağ kısmı;
   Faz 4 `MinigameBase`, `MatchManager`, Boş Arena sahnesi, botun karaktere bağlanması.
2. **Fusion Physics Addon ve/veya Simple KCC** → Faz 1 Adım 9 (ağ fizik yöntemi denemesi).
3. **Cinemachine 3** → Faz 2 Adım 7 (kamera).
4. **Unity 6000.3 son yaması** (yaklaşık 10-15 GB) → `HATIRLATMALAR.md` #1.

### 4.2 Proje sahibinin kararını bekleyenler
1. Tutan oyuncu **2,5 sn sonra otomatik bıraksın mı?** (F03 Adım 6; şu an açık, istemezsen ayar 0 yapılır)
2. Tut-fırlat **uç durum kuralları** uygun mu? (F03 Bölüm 6.0: sersem olan tutulabilir, birini tutan tutulursa elindekini bırakır)
3. **Final düellosu kuralı** uygun mu? (Bölüm 3'teki açıklama)
4. **Ekran süreleri**: tanıtım 5, geri sayım 3, tur sonucu 4, skor tablosu 4, düello duyurusu 3 sn. (Akışı izleyince birlikte ayarlanır.)
5. Önceden açık: karakter teması ve oyunun adı (Faz 12'den önce).

### 4.3 Küçük bekleyen işler
- `HATIRLATMALAR.md` #5 (PC görüntü ayarında kırık efekt bağlantısı, Faz 11) ve #6 (Türkçe sabit font atlası, Faz 9/10).

---

## 5. Sıradaki iş: Faz 4 geçici ekranlar (Unity açık, MCP bağlı olmalı)

1. **Adım 6:** geçici akış ekranları (`create-ui` skill'i): tanıtım (ad + kural + kontrol), 3-2-1, tur sonucu (sıra + puan),
   skor tablosu, final (1-2-3), düello duyurusu. Ekranlar `MatchFlow`'u dinler (`StateChanged`); metinler UI tablosundan.
   Ağ olmadan denemek için: geçici bir "akış deneme" sahnesi, `MatchFlow` + 4 oyuncu + rastgele sonuç (Boş Arena gibi).
2. **Adım 7:** lobi ekranında tur sayısı seçimi (5/10/15) ve "Hazır" düğmesi (arayüz; ağ kısmı Fusion ile).
3. Fusion gelince: `MinigameBase`, `MatchManager` (`MatchFlow`'u [Networked] alanlara yazar), Boş Arena sahnesi, bot bağlama.

Kural: her adım test edilir ve commit'lenir; günlük (`INDIRMESIZ_CALISMA.md`) ve bu dosya güncellenir.

---

## 6. Dikkat edilecekler (öğrenilenler)

- **MCP yol harfi:** kayıt hem `C:/...` hem `c:/...` yolunda olmalı (F00 Bölüm 0).
- **Unity kapalıyken test (2026-11-25):** PowerShell'de
  `& "C:\Program Files\Unity\Hub\Editor\6000.3.8f1\Editor\Unity.exe" -batchmode -projectPath <proje> -runTests -testPlatform EditMode -testResults <dosya.xml> -logFile <dosya.log>`
  (`Start-Process -Wait` ile). İnternet kullanmaz, ~15 sn. Yeni `.cs` dosyalarının `.meta`'sını da bu çalıştırma üretir.
  Editör açıkken çalışmaz (proje kilitli).
- **MCP ile PlayMode testi:** test aracı Domain Reload ayarını geçici değiştirip diske yazıyor. Her PlayMode testinden sonra
  `EditorSettings.enterPlayModeOptions = None`, sonra `enterPlayModeOptionsEnabled = false`, sonra `AssetDatabase.SaveAssets()`;
  `ProjectSettings/EditorSettings.asset` içinde `m_EnterPlayModeOptions: 0` olmalı (F01 Sık hatalar). Komut satırı testinde bu sorun görülmedi.
- **Çeviri tablosuna elle anahtar eklerken** (`UI Shared Data.asset`, `UI_tr.asset`, `UI_en.asset`): aynı `m_Id` üç dosyada;
  Türkçe harfler `"\u015F"` biçiminde. Kalıcı test her anahtarın TR/EN dolu olduğunu denetler.
- **Console temizlenmez** (create-ui skill kuralı; proje sahibinin kayıtları silinir).
- **`execute_code`** eski C# 6 derleyicisiyle çalışıyor (`out var`, tuple yok); dosya silme engelli → `manage_asset delete`.
- **Ekran görüntüleri** `Temp/UIReview/` içine (depoya girmez).
- **TMP yedek fontu** yeni karakter görünce kendini günceller; git'te "değişti" görünebilir (HATIRLATMALAR #6).
- Git'teki **"LF will be replaced by CRLF"** uyarıları zararsızdır.

---

## 7. Oturum kapanışı (her seferinde)

1. Bu dosyayı güncelle: tarih, açık dal, aşama, test sayıları, yapılanlar, eksikler, sıradaki iş.
2. İndirmesiz çalışma sürdükçe `docs/plan/INDIRMESIZ_CALISMA.md`'yi de güncelle.
3. Commit (`plan:` öneki) ve push.
4. Proje sahibine kısa rapor: ne yapıldı, ne kaldı, onun yapması gereken bir şey var mı.
