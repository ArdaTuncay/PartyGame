# GÜNCEL DURUM — KAOS

> **Her yeni sohbet buradan başlar; her oturumun sonunda güncellenir** (kural: `CLAUDE.md`).
> **Son güncelleme:** 2026-11-24, 2. oturumun sonu.

---

## 1. Tek bakışta

| Konu | Durum |
|---|---|
| Açık dal | **`faz-03-tut-firlat`** (en son dal; GitHub'da). Dal değiştirme: Unity'deki dosyalar değişir |
| Aşama | Faz 0 ✅ · Faz 1, 2, 3: **indirme gerektirmeyen adımlar ✅** · Faz 4: **başlanmadı** (plan okundu) |
| Çalışma şekli | **İndirme yapılmıyor** (proje sahibinin kararı, 2026-11-24). İndirme gerektirmeyen adımlar yapılıyor |
| Testler | EditMode **114/114** ✅ · PlayMode **11/11** ✅ |
| Depo | Çalışma alanı temiz; her şey commit'li ve GitHub'a gönderilmiş |
| Ayrıntılı günlük | [docs/plan/INDIRMESIZ_CALISMA.md](docs/plan/INDIRMESIZ_CALISMA.md): adım adım ne yapıldı, ne bekliyor |

---

## 2. Yeni sohbete başlarken (sırayla)

1. Bu dosyayı, sonra `CLAUDE.md`'deki listeyi (vizyon, yol haritası, aktif faz planı, kararlar, hatırlatmalar) ve
   `docs/plan/INDIRMESIZ_CALISMA.md`'yi oku.
2. `git branch --show-current` → `faz-03-tut-firlat` olmalı (ya da bu dosyada yazan son dal).
3. Unity açık ve MCP sunucusu çalışıyor mu? `ToolSearch` ile "UnityMCP" aranınca `mcp__UnityMCP__...` araçları çıkmalı.
   Çıkmıyorsa: `docs/plan/F00_KURULUM.md` Bölüm 0, "Yol harfi tuzağı".
4. Proje sahibine sor: **indirme durumu değişti mi?** (Fusion SDK, Cinemachine, Unity yaması). Değiştiyse Bölüm 4.1'den başla.
5. Başlangıç doğrulaması: EditMode ve PlayMode testlerini çalıştır (114 ve 11 geçmeli). PlayMode sonrası Bölüm 6'daki ayar kontrolü.

---

## 3. Bu oturumda yapılanlar (2026-11-24)

| Faz / dal | Yapılanlar |
|---|---|
| 0 / `faz-00-kurulum` | MCP bağlantı testi (küp düştü, Console temiz); PR #1 `main`'e birleşti; `v0.0-faz00` etiketi |
| 1 / `faz-01-photon-fusion` | Kod derlemesi ve test klasörleri; `KaosControls` tuşları (vizyon Bölüm 6); oyuncu başına girdi okuyucu (iki oyuncu kendi cihazını okuyor); `CharacterMotor` hareket hesabı + `DefaultMovement.asset`; 6 haneli `RoomCode`; Ground/Player/Grabbable katmanları; TR/EN menü metinleri; **DevLobby** geliştirici menüsü (Build'de ilk sahne, ağsız) |
| 2 / `faz-02-karakter-hissi` | Zıplama hesabı (coyote time, jump buffer, çift zıplama yok); `CharacterVisual` esneme/eğilme/nefes efekti; Sandbox'ta **test parkuru** |
| 3 / `faz-03-tut-firlat` | `DefaultGrabThrow.asset`; fırlatma gücü/hız hesabı; tutma hedefi seçimi; tut-fırlat-sersemleme durum kuralları |

**Unity'de görmek için:**
- **Geliştirici menüsü:** `Project` penceresinde `Assets/_Project/Scenes/DevLobby` çift tık → Play. "Oda Kur"a basınca "Ağ bağlantısı henüz kurulmadı" yazmalı.
- **Test parkuru:** `Sandbox` sahnesi (karakter Fusion ile gelecek).
- **Testler:** `Window > General > Test Runner` → `EditMode` / `PlayMode` → `Run All` → hepsi yeşil.

---

## 4. Eksik kalanlar

### 4.1 İndirme bekleyenler (gelince bu sırayla)
1. **Photon Fusion 2 SDK** + Photon hesabı/App ID → Faz 1 Adım 2-3, 5, 7, 8, 10; Faz 2 karakter gövdesi; Faz 3 ağ kısmı.
2. **Fusion Physics Addon ve/veya Simple KCC** → Faz 1 Adım 9 (ağ fizik yöntemi denemesi).
3. **Cinemachine 3** → Faz 2 Adım 7 (kamera).
4. **Unity 6000.3 son yaması** (yaklaşık 10-15 GB) → `HATIRLATMALAR.md` #1.

### 4.2 Proje sahibinin kararını bekleyenler
1. Tutan oyuncu **2,5 sn sonra otomatik bıraksın mı?** (F03 Adım 6; şu an açık, istemezsen ayar 0 yapılır)
2. Tut-fırlat **uç durum kuralları** uygun mu? (F03 Bölüm 6.0: sersem olan tutulabilir, birini tutan tutulursa elindekini bırakır)
3. Önceden açık: karakter teması ve oyunun adı (Faz 12'den önce).

### 4.3 Küçük bekleyen işler
- `HATIRLATMALAR.md` #5 (PC görüntü ayarında kırık efekt bağlantısı, Faz 11) ve #6 (Türkçe sabit font atlası, Faz 9/10).

---

## 5. Sıradaki iş: Faz 4'ün indirme gerektirmeyen adımları

Dal **`faz-04-mini-oyun-cercevesi`**, `faz-03-tut-firlat`'ın üstüne açılacak. Plan: [docs/plan/F04_MINI_OYUN_CERCEVESI.md](docs/plan/F04_MINI_OYUN_CERCEVESI.md).

1. **Adım 2:** `RankingCalculator` + `PointsTable` (3/2/1/0; aynı anda elenenler aynı sıra ve aynı puan) + EditMode testleri
   (planın test listesi: 4 oyuncu sıralı, 2 oyuncu, 3 oyuncu, iki kişi aynı anda 3., herkes berabere).
2. **Adım 3:** Tekrarsız mini oyun seçici (torba; tur sınırında arka arkaya aynısı gelmez) + testler.
3. **Adım 4 (ağsız kısmı):** `MinigameDefinition` ScriptableObject (çeviri anahtarları, sahne, süre, oyuncu sayısı).
   `MinigameBase` bir NetworkBehaviour olduğu için ⏸️ Fusion.
4. **Adım 5'in mantığı:** maç akışı durum makinesi, saf C#: Lobi → Tanıtım (5 sn) → 3-2-1 → Oyun → Tur Sonucu → Skor →
   (beraberlikte Final Düellosu) → Final. Ağ sarmalayıcısı (`MatchManager`) ⏸️ Fusion.
5. **Adım 8'in mantığı:** `ICharacterInputSource` + rastgele dolaşan `DumbBot` (`InputFrame` üretir) + testler.
6. **Adım 6-7:** Geçici akış ekranları ve lobi ayarları: arayüz ağsız kurulabilir (`create-ui`), ağa bağlanması sonra.

Kural: her adım test edilir ve commit'lenir; günlük (`INDIRMESIZ_CALISMA.md`) ve bu dosya güncellenir.

---

## 6. Dikkat edilecekler (öğrenilenler)

- **MCP yol harfi:** kayıt hem `C:/...` hem `c:/...` yolunda olmalı (F00 Bölüm 0).
- **MCP ile PlayMode testi:** test aracı Domain Reload ayarını geçici değiştirip diske yazıyor. Her PlayMode testinden sonra
  `EditorSettings.enterPlayModeOptions = None`, sonra `enterPlayModeOptionsEnabled = false`, sonra `AssetDatabase.SaveAssets()`;
  `ProjectSettings/EditorSettings.asset` içinde `m_EnterPlayModeOptions: 0` olmalı (F01 Sık hatalar).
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
