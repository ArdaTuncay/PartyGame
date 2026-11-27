# Faz 1 — Photon Fusion 2: Oda Kur / Katıl, Ağda Kapsül Hareketi

> **Dal:** `faz-01-photon-fusion` · **Etiket:** `v0.1-faz01` · **Tahmini süre:** 3-5 oturum
> **Bağımlılık:** Faz 0 · **Durum:** 🔨 İndirmesiz ön adımlar (2026-11-24) · İlerleme: [INDIRMESIZ_CALISMA.md](INDIRMESIZ_CALISMA.md)
>
> 🔁 **Öneri A onaylandı (2026-11-23).** Bu plan eski Faz 2'dir; artık **Faz 1**. Ayrıntılı yeniden
> düzenleme Faz 1'in başında, Fusion sürümü doğrulanınca yapılacak. Şimdiden bilinen değişiklikler:
> - Ortada hazır karakter yok. Eski Faz 1'in **Adım 2 (Input Actions), Adım 3 (hareket ayarları),
>   Adım 4 (girdi okuyucu) ve Adım 5'in sade hali (kapsül, koşma)** bu faza gelir ve doğrudan
>   `FixedUpdateNetwork()` + `INetworkInput` ile yazılır. Tek başına test `GameMode.Single` ile.
> - Zıplama ayarı, kaygan his, kamera, test parkuru ve görsel esneme **Faz 2**'ye kalır.
> - **Girdi oyuncu başına** kurulur (aynı ekranda yerel oyun MVP sonrası gelecek; karar 14.4).
> - **Host ayrılırsa maç biter**, herkes "Host ayrıldı" mesajıyla menüye döner (host göçü yok).
> - Oda kodu sistemi, ileride Steam davetinin (Faz 13) aynı kodu taşıyabileceği şekilde tasarlanır.
> - Aşağıda "Faz 1 karakteri", "Faz 1'deki gibi" geçen yerler bu fazın kendi kapsülü demektir.
> Bu fazın sonunda proje "gerçekten çok oyunculu" olur. Projenin **en riskli** fazlarından biridir.

---

## 1. Fazın amacı
Photon Fusion 2'yi **Host Mode** ile kurmak; bir oyuncunun 6 haneli kodla oda kurması, diğerlerinin
bu kodla katılması ve 2-4 karakterin her ekranda akıcı ve aynı hareket etmesi.

## 2. Faz sonunda elde edilecek
- Fusion 2 SDK kurulu, App ID **depoya girmeden** ayarlı.
- Basit "geliştirici menüsü": **Oda Kur** (kod gösterir) / **Kodla Katıl** / Ayrıl. Metinler çeviri tablosundan.
- Faz 1 karakteri ağ nesnesi olarak doğuyor; host tarafından yönetiliyor, istemcide tahminli (predicted) hareket.
- Multiplayer Play Mode ile tek editörden 2-4 oyuncu testi.
- Ağ yöntemi kararı (Physics Addon vs KCC) `docs/kararlar/` altında.

## 3. Neden Host Mode? (vizyon 12: "Claude Code doğrulayıp gerekçesini açıklamalı")
- **Fusion'ın 3 modu:** Server (ayrı sunucu, ücretli barındırma), **Host** (oyunculardan biri sunucu olur),
  Shared (Photon bulutu odayı tutar, her oyuncu kendi nesnesinin "sahibi").
- **Tut-fırlat oyuncular arası bir etkileşim.** Shared Mode'da A oyuncusu B'yi tutunca B'nin "sahipliği"
  B'de olduğu için çekişme olur; yetki devri gerekir, gecikme ve titreme doğar. Host Mode'da **tek bir hakem**
  (host) tüm fiziği hesaplar → herkes aynı sonucu görür.
- Photon'un kendi rehberi: çok fizik kullanan, 2-4 oyunculu oyunlar için **Client Host** uygundur.
- Ayrı sunucu (Server Mode) parası gerekmez; geliştirme için Photon **ücretsiz 20 CCU** veriyor.
- **Bedeller:** (1) Host'un gecikmesi sıfırdır (küçük avantaj). (2) **Host oyundan çıkarsa oda kapanır**
  (Fusion'da host göçü var ama karmaşık) → MVP kararı sana soruldu. (3) Host'un interneti herkesi etkiler.

## 4. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `unity-package-management` | MPPM paketi, bağımlılıklar |
| `create-ui` | Geliştirici menüsü (uGUI + TMP) |
| `fix-3d-physics-collisions` | Ağ nesnelerinde çarpışma/katman sorunları |
| `localize-unity-project` | Menü metinleri (tablo Faz 0'da kuruldu) |
| ❌ `build-multiplayer-game` | **Kullanılmaz** (Unity Netcode/UGS içindir) |

## 5. İş bölümü
### 5.1 Claude Code
- .unitypackage'ı içe aktarma (sen indirdikten sonra), Fusion ayarları, NetworkRunner prefab'ı, scriptler,
  karakterin ağ nesnesine dönüştürülmesi, menü, MPPM ayarı, testleri MCP ile çalıştırma.
### 5.2 Sen
- **Photon hesabı açmak** (ücretsiz): https://dashboard.photonengine.com → kayıt.
- **App ID oluşturmak:** Dashboard > `Create a New App` > Application Type **Multiplayer Game** > Photon SDK **Fusion** >
  SDK Version **Fusion 2** > ad: `KAOS-Dev` > `Create`. Çıkan **App ID**'yi kopyala ve **sadece Claude'a ya da
  doğrudan Fusion Hub'a** yapıştır (GitHub'a, sohbete gerek yoksa hiçbir yere yazma).
- **SDK'yı indirmek:** https://doc.photonengine.com/fusion/current/getting-started/sdk-download → en yeni
  **Stable** sürüm (.unitypackage). Dosyayı `Downloads` klasöründe bırak, yolunu söyle.
- 2-4 pencerede oynayıp gecikme/titreme olup olmadığını değerlendirmek.

## 6.0 İndirmesiz ön adımlar (2026-11-24 eklendi)

> Fusion SDK şimdilik indirilemediği için önce ağdan bağımsız parçalar yapılır; hepsi Faz 0'da kurulu paketlerle
> çalışır. **Ağa bağlı karakter gövdesi (`FixedUpdateNetwork`) bilerek yazılmaz**, çünkü vizyon (Bölüm 12)
> "önce tek oyunculu yazıp sonra ağ ekleme"yi yasaklıyor. Yazılan hesaplar saf C#'tır ve Fusion gelince aynen kullanılır.

| Ön adım | Ne yapılır | Test | Commit |
|---|---|---|---|
| Ö1 Kod derlemeleri | `Scripts/Kaos.Runtime.asmdef`, `Scripts/Tests/EditMode` ve `Scripts/Tests/PlayMode` test derlemeleri | Console temiz; Test Runner'da derlemeler görünür | `kurulum: kod derlemeleri ve test klasörleri eklendi` |
| Ö2 Girdi eylemleri | `ScriptableObjects/Input/KaosControls.inputactions`: `Gameplay` (Move, Jump, Grab) + `UI` haritası; şablonun genel (project-wide) girdi dosyası kaldırılır | EditMode testi: eylemler ve klavye/gamepad bağları var | `özellik: oyuncu girdi eylemleri (Move, Jump, Grab) tanımlandı` |
| Ö3 Girdi okuyucu | `InputFrame` (tek adımlık girdi), `InputFrameBuilder` (kameraya göre yön), `PlayerInputReader` (oyuncu başına `PlayerInput`) | EditMode: yön çevirme; PlayMode: sanal klavyede W → ileri | `özellik: oyuncu başına girdi okuyucu eklendi` |
| Ö4 Hareket | `CharacterMovementSettings` + `ScriptableObjects/Player/DefaultMovement.asset`, saf C# `CharacterMotor` | EditMode: hızlanma, yavaşlama, havada kontrol, dönüş | `özellik: karakter hareket hesabı ve ayarları eklendi` |
| Ö5 Oda kodu | `RoomCode`: 6 haneli kod üretir, yazılan kodu doğrular | EditMode | `özellik: 6 haneli oda kodu üretici eklendi` |
| Ö6 Katmanlar | `Ground`, `Player`, `Grabbable`; Sandbox zemini `Ground` katmanında | `Edit > Project Settings > Tags and Layers` | `kurulum: oyun katmanları eklendi` |
| Ö7 Menü metinleri | `UI` tablosuna `devlobby.*` anahtarları (TR/EN) | `Window > Asset Management > Localization Tables` | `özellik: geliştirici menüsü metinleri eklendi` |
| Ö8 Geliştirici menüsü | `Scenes/DevLobby.unity` + `DevLobbyMenu` (ağsız; "Oda Kur"/"Katıl" olay yayınlar, dinleyen yoksa "ağ henüz yok" der) | Play: düğmeler görünür, hatalı kodda uyarı çıkar | `özellik: geliştirici menüsü ekranı eklendi (ağ bağlantısız)` |

**Plandan bilinçli sapmalar (gerekçeli):**
1. Girdi dosyası eski plandaki `Settings/Input` yerine **`ScriptableObjects/Input`** altında: vizyonun klasör listesinde
   `Settings` yok; `.inputactions` dosyası zaten bir ScriptableObject.
2. **"Generate C# Class" kullanılmıyor:** oluşturulan sınıf tek, ortak bir girdi kopyası kullanmaya iter. `PlayerInput`
   bileşeni ise her oyuncuya kendi kopyasını verir (CLAUDE.md: girdi oyuncu başına; ileride aynı ekranda yerel oyun).
3. **Multiplayer Play Mode sanal oyuncuları (Adım 4) Fusion gelince açılır:** paket kurulu ama şimdilik test edecek ağ yok.

## 6. Adımlar

### Adım 1 — Dal
`git checkout main && git pull && git checkout -b faz-01-photon-fusion`

### Adım 2 — Fusion SDK'yı içe aktar
- **Claude/Sen:** `Assets > Import Package > Custom Package...` > indirilen `.unitypackage` > `Import` (tümü seçili).
- Fusion Hub penceresi açılır (`Tools > Fusion > Fusion Hub`).
- **Test:** Console'da hata yok; `Assets/Photon/` klasörü var.
- **Not:** SDK sayfası en yeni sürümü 2.1.4 (26 Ekim 2026) olarak gösteriyor ama sayfalar arasında tutarsızlık var → indirme anında kontrol.

### Adım 3 — App ID'yi gir ve **gizli tut**
- **Sen:** Fusion Hub > `Welcome`/`Setup` > **App Id Fusion** alanına yapıştır.
  (ya da `PhotonAppSettings` asset'ini seç > Inspector > `App Settings > App Id Fusion`).
- **Bölge sabitleme:** `PhotonAppSettings` > **Fixed Region** = `eu` (Türkiye için en yakın).
  **Neden?** Fusion odaları bölgeye göre ayrıdır; farklı bölgeye bağlanan arkadaşın kodu bulamaz.
- **Claude:** `git status` ile `PhotonAppSettings.asset`'in **görünmediğini** doğrular (`.gitignore`'da var).
  Asset'in gerçek yolunu bulur, kural yanlışsa düzeltir.
- **Yeni bilgisayarda/klonlamada:** Fusion Hub'a App ID'yi yeniden girmek gerekir → README'ye not eklenir.
- **Test:** `git status` temiz (App ID dosyası yok); Fusion Hub'da App ID yeşil.
- **Commit:** `kurulum: Photon Fusion 2 SDK eklendi (App ID depoda değil)`

### Adım 4 — Multiplayer Play Mode
- `Window > Multiplayer > Multiplayer Play Mode` (sürüme göre `Window > Multiplayer Play Mode`) →
  **Player 2, 3, 4**'ü etkinleştir. Her sanal oyuncuya farklı **Tag** ver (`P2`, `P3`, `P4`).
- **Neden MPPM?** Unity'nin resmi aracı, 6.3+ ile tek editörden toplam 4 oyuncu, proje kopyalamaz.
  ParrelSync aynı projede MPPM ile birlikte kullanılamaz; yalnızca yedek plan.
- **Test:** Play'e basınca ana editörle birlikte ayrı sanal oyuncu pencereleri açılmalı.

### Adım 5 — NetworkRunner ve bağlantı yöneticisi
- **Claude:** `Assets/_Project/Prefabs/Network/NetworkRunner.prefab` (NetworkRunner + NetworkSceneManagerDefault +
  `RunnerSimulatePhysics3D` (fizik için)), `Scripts/Network/ConnectionManager.cs`:
  - `HostAsync()` → 6 haneli rastgele kod üretir, `StartGame(GameMode.Host, SessionName = kod, PlayerCount = 4)`.
  - `JoinAsync(kod)` → `StartGame(GameMode.Client, SessionName = kod)`.
  - `GameMode.Single` → tek başına test.
  - Hata mesajları (oda yok, oda dolu, bağlantı yok) çeviri anahtarlarıyla.
- **Tick hızı:** NetworkProjectConfig > Simulation > Tick Rate = **60** (fizik hissi için). Bant genişliği Faz 13'te ölçülür.
- **Commit:** `özellik: oda kurma ve kodla katılma bağlantı yöneticisi eklendi`

### Adım 6 — Geliştirici menüsü
- **Claude (`create-ui`):** `Scenes/DevLobby.unity` → Canvas, "Oda Kur" düğmesi, kod giriş kutusu (6 hane, sadece rakam),
  "Katıl" düğmesi, durum metni, oda kodunu büyük yazan etiket. Gamepad ile gezinilebilir.
- **Test:** Play → "Oda Kur" → ekranda 6 haneli kod çıkmalı.

### Adım 7 — Ağ girdisi
- **Claude:** `NetworkInputData : INetworkInput` { `Vector2 Move`, `NetworkButtons Buttons` (Jump, Grab), `float GrabCharge` gerekirse }.
  `INetworkRunnerCallbacks.OnInput` içinde Faz 1'in `PlayerInputReader`'ı → `NetworkInputData`.
- **Neden?** Fusion'da istemci girdiyi gönderir, host karar verir; istemci aynı girdiyle **tahmin** yapar ki gecikme hissedilmesin.

### Adım 8 — Karakteri ağ nesnesine dönüştür
- **Claude:** `PlayerCharacter.prefab` → `NetworkObject` + hareketi uygulayan `NetworkBehaviour`
  (`FixedUpdateNetwork()` içinde `GetInput(out NetworkInputData)` → `CharacterMotor`).
  `PlayerSpawner`: host, `PlayerJoined` olayında 4 doğma noktasından birinde karakter doğurur, `PlayerLeft`'te kaldırır
  (Faz 8'de bot devralacak). Her oyuncuya farklı renk (Faz 12'ye kadar geçici).
- **Test (1 kişi, Single mod):** Faz 1'deki gibi oynanabiliyor olmalı.

### Adım 9 — Ağda fizik yöntemi denemesi (spike) ⚠️ Karar adımı
İki yöntemi **küçük bir deneme sahnesinde** 1 saat sınırla karşılaştır:
| | A) Rigidbody + Fusion Physics Addon | B) Photon Simple KCC addon + "sahte" fizik |
|---|---|---|
| Nasıl | `NetworkRigidbody3D`, istemcide fizik tahmini (resimülasyon) | Kinematik karakter, itme/fırlatma hızını kodla uygularız |
| Artı | Gerçek fizik, itiş doğal | Hafif, kararlı, Photon'un önerdiği karakter yöntemi |
| Eksi | PhysX resimülasyonu pahalı; Photon "basit çözüm yok" diyor | Fırlatma/itme davranışını kendimiz yazarız |
- **Ölçüt:** 4 oyuncuda 100-150 ms gecikme simülasyonuyla (Fusion `Network Simulation` ayarı) titreme var mı, itiş tutarlı mı?
- **Ön tahminim:** Oyuncular için **B (KCC)**, bomba gibi nesneler için **NetworkRigidbody3D**. Kesin değil.
- **Sonuç:** `docs/kararlar/2026-xx-xx_ag_fizik_yontemi.md` + gerekirse sana sorulur.

### Adım 10 — Senkron testi (2-4 oyuncu)
- **Test:** MPPM ile ana editör "Oda Kur", P2/P3/P4 kodla "Katıl". Her pencerede herkes hareket edebiliyor;
  her pencerede tüm karakterler aynı yerde. Bir oyuncu çıkınca diğerlerinde karakteri kayboluyor.
- **Gecikme testi:** NetworkProjectConfig/Runner üzerinde gecikme simülasyonu 120 ms → kendi karakterin hâlâ anında tepki veriyor (tahmin çalışıyor), diğerleri akıcı.
- **İnternet testi (sen):** Bir arkadaşınla build üzerinden (Faz 13'ten önce basit bir Windows build) kodla bağlan.
- **Commit:** `özellik: 2-4 oyuncu ağda senkron hareket ediyor`

### Adım 11 — Fazı kapat
PR, `v0.1-faz01`, yol haritası güncellemesi.

## 7. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| "Invalid AppId" | Yanlış/boş App ID ya da Fusion 1 App ID | Dashboard'da SDK Version = Fusion 2 olan uygulamayı kullan |
| Kodla katılınca "oda bulunamadı" | Farklı bölgeler | Fixed Region = `eu` herkes için aynı |
| Karakter istemcide titriyor | Hareket `Update`'te ya da görsel interpolasyon yok | Hareket yalnızca `FixedUpdateNetwork`'te; görsel için Fusion'ın interpolasyonu |
| İstemcide karakter hareket etmiyor | Girdi `OnInput`'ta verilmemiş / callback kayıtlı değil | `runner.AddCallbacks(...)`, `ProvideInput = true` |
| Her istemcide 2 karakter | Hem host hem istemci spawn ediyor | Spawn **yalnızca** `runner.IsServer` iken |
| MPPM penceresi bağlanamıyor | Aynı Tag/kimlik | Her sanal oyuncuya farklı Tag |
| Asset Serialization uyarısı | Force Text değil | Faz 0 Adım 8 |
| `PhotonAppSettings.asset` git'te görünüyor | Yol farklı | `.gitignore` kuralını düzelt, `git rm --cached` |
| MPPM sanal oyuncusunda "Failed to load NetworkProjectConfigAsset", konsolda "Asset Database is set to Read Only, but it has found out-of-date assets" (2026-11-27'de yaşandı) | Fusion'ın içe aktarıcı anahtarları (ScriptOrder, Prefabs, Addressables) oturum başında yalnızca bir kez kaydediliyor; Fusion'ın kurulduğu oturumda bu kayıt `Temp/FusionMppm` klasörü oluşmadan yapılmış, sanal oyuncu anahtarları alamamış | Ana editörde `FusionCustomDependencyEager` alanlarının `Refresh(true)` ile yeniden kaydı (ya da Unity'yi yeniden başlatmak), sonra sanal oyuncuyu kapat-aç. `Temp/FusionMppm` içinde 5 `Dependency_*.json` olmalı. Sanal oyuncudaki `Packages/manifest.json` bulunamadı hatası zararsız (Fusion kurulum yardımcısı) |
| Pencere arka plandayken oyun duruyor | Run In Background kapalı | Faz 0 Adım 8 |
| MCP ile PlayMode testinden sonra `ProjectSettings/EditorSettings.asset`'te `m_EnterPlayModeOptions` değişmiş | MCP test aracı testleri hızlandırmak için Domain Reload'u geçici kapatıyor; editörde geri alıyor ama diske yazmıyor | Test sonrası `AssetDatabase.SaveAssets()`; dosyada `m_EnterPlayModeOptions: 0` olmalı (= Play'de kod ve sahne sıfırlanır). Unity 6.3'te önce `enterPlayModeOptions = None`, sonra `enterPlayModeOptionsEnabled = false` yazılır; ters sıra özelliği açar. Doğrulama: Play'e basınca `mcpforunity://editor/state` içindeki `last_domain_reload_after_unix_ms` değişmeli |

## 8. "Bitti" tanımı
- [ ] Kodla oda kur/katıl çalışıyor (MPPM ile 4 oyuncu, ve en az bir kez gerçek internetten 2 bilgisayar).
- [ ] 120 ms gecikmede kontrol hissi korunuyor.
- [ ] App ID depoda yok.
- [ ] Ağ fizik yöntemi kararı yazılı.

## 9. Commit mesajı önerileri
Adımlarda yazılı. Son: `plan: faz 1 tamamlandı olarak işaretlendi`

## 10. Belirsizlikler
- Fusion SDK'nın kesin güncel sürümü ve 2.1'deki API isimleri (indirme anında dokümandan doğrulanacak).
- `PhotonAppSettings.asset`'in kesin yolu ve git'ten çıkarılınca Fusion'ın onu yeniden üretip üretmediği.
- ~~Host göçü MVP'ye alınacak mı~~ → **Karar: hayır, host ayrılınca maç biter** (2026-11-23).
