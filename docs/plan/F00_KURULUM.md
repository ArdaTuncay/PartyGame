# Faz 0 — Kurulum

> **Dal:** `faz-00-kurulum` · **Etiket:** `v0.0-faz00` · **Tahmini süre:** 1-2 oturum (3-6 saat)
> **Bağımlılık:** Yok · **Durum:** ✅ Tamamlandı (2026-11-24 · PR #1 `main`'e birleştirildi · etiket `v0.0-faz00`)
>
> **2026-11-23 kararlarının bu plana etkisi** (`docs/kararlar/2026-11-23_faz0_oncesi_kararlar.md`):
> - Unity sürümü **6000.3.8f1** (kurulu olan). Yükseltme yok → Adım 4 kapandı.
> - **Onaysız indirme yok.** Her indirme/kurulum (paketler, uv, MCP paketi) öncesinde ayrıca onay alınır.
> - **Unity CLI kurulmuyor:** URP şablonu (`com.unity.template.urp-blank` 17.0.14) editörün içinde hazır.
>   Proje, kurulu `Unity.exe` ile `-createProject ... -cloneFromTemplate ...` komutuyla oluşturulur → Adım 2, 3, 6 değişti.
>   Lisans Unity Hub'dan gelir. Unity CLI yalnızca bu yol tıkanırsa (ve onayla) kurulur.
> - **Pipeline paketi kurulmuyor** (`unity-pipeline` reddedildi) → Adım 7'de yalnızca editör açılır;
>   paketler (Adım 9) editör ilk açılmadan önce `Packages/manifest.json`'a yazılır. MCP'nin "B planı" iptal; yedek plan elle anlatım.
> - **Localization zorunlu** (Öneri B) → Adım 13 artık koşulsuz.

---

## 0. İlerleme (son güncelleme: 2026-11-24, 2. oturum)

> **Faz 0 kapandı.** Sıradaki faz: [F01_PHOTON_FUSION.md](F01_PHOTON_FUSION.md) (proje sahibinin onayıyla başlar).
> Aşağıdaki "Her çalışma oturumunda geçerli notlar" sonraki fazlarda da geçerlidir.

| Adım | Durum | Not |
|---|---|---|
| 0 Çalışma klasörü | ✅ | VS Code `...\PartyGame\PartyGame` klasöründe |
| 1 Faz dalı | ✅ | `faz-00-kurulum` |
| 2 Unity CLI | ⏭️ Atlandı | Gerek kalmadı; şablon editörün içinde (karar kaydı) |
| 3 Lisans | ✅ | İlk komut satırı denemesi lisans yüzünden durdu (çıkış 198; Hub'da oturum yoktu). Proje sahibi Hub'a giriş yaptı → lisans yenilendi (2026-11-23) |
| 4 Sürüm | ✅ | 6000.3.8f1 (karar). Yükseltme: `HATIRLATMALAR.md` #1 |
| 5 VS Code Unity eklentisi | ⬜ | Proje sahibi, istediğinde (eklenti indirmesidir) |
| 6 Proje dosyaları | ✅ | Şablon `urp-blank` 17.0.14 içeriği köke kopyalandı (şablonun `Library`'si alınmadı; Readme/TutorialInfo silindi), `ProjectVersion.txt` eklendi; Hub'dan hatasız açıldı |
| 7 Editörü aç | ✅ | Hub > `Add project from disk` > aç. Console'da derleme hatası yok. Pipeline paketi yok (karar) |
| 8 Proje ayarları | ✅ | Force Text, Visible Meta Files, Input System (New), Linear, `KAOS Studio`/`KAOS`, Run In Background: editör açıldıktan sonra dosyadan doğrulandı |
| 9 Paketler | ✅ | Hepsi editöre gömülü sürümlerden kuruldu; internetten yalnızca 11,5 KB paket listesi indi (`upm.log`). URP 17.3.0, Input System 1.18.0, Localization 1.5.8 (+Addressables 2.8.1), MPPM 2.0.1, VS bağlantısı 2.0.26, Test Framework 1.6.0, uGUI 2.0.0 + modüller. **Cinemachine 3 Faz 2'de** (indirme, onay gerekir) |
| 10-13 TMP, klasörler, Sandbox, Localization | ✅ | Kurulum betiği Hub'dan ilk açılışta kendiliğinden çalıştı. Sandbox (Build listesinde tek sahne), SampleScene silindi, tr/en + proje dili tr + `UI` tablosu (`menu.play` = Oyna/Play), TMP Essential Resources. Localization, Addressables ayarlarını `Assets/AddressableAssetsData` altına kurdu (normal). Betik ve asmdef silindi |
| 14 İlk Unity commit'i | ✅ | `kurulum: Sandbox sahnesi, TR/EN yerelleştirme iskeleti ve TMP kaynakları eklendi` |
| 15 uv | ✅ | uv 0.13.9 (winget, onaylı). Yol: `%LOCALAPPDATA%\Microsoft\WinGet\Links\uv.exe` |
| 16 MCP for Unity | ✅ | `com.coplaydev.unity-mcp` v10.3.0, git adresiyle `manifest.json`'a eklendi (onaylı), hatasız derlendi |
| 17 Claude Code kaydı | ✅ | MCP kendini kaydetti: `UnityMCP`, HTTP `http://127.0.0.1:8080/mcp`, kapsam **Local** (`~/.claude.json`; depoya girmez). **2026-11-24 düzeltmesi:** kayıt büyük harfli `C:/...` yoluna yazılmıştı; VS Code klasörü küçük harfli `c:/...` ile açtığı için Claude Code bunu ayrı proje sayıyor ve araçlar yüklenmiyordu. Kayıt küçük harfli yola da eklendi (aşağıdaki nota bak) |
| 18 Bağlantı testi | ✅ | 2026-11-24: yol harfi düzeltmesinden sonra araçlar aynı oturumda yüklendi. MCP ile: aktif sahne = Sandbox; `MCP_Test_Kupu` (kırmızı, Rigidbody) `0,3,0`'da oluşturuldu; Play'de y=0,5'e (zemin üstü) düştü; Console 0 hata/0 uyarı; küp silindi, sahne kaydedildi. URP kendiliğinden ışığa `UniversalAdditionalLightData` ekledi ve `Mobile_RPAsset`'i 13. sürüme yükseltti (kırık Volume Profile bağlantısını temizledi; `HATIRLATMALAR.md` #5) |
| 19 Fazı kapat | ✅ | "Bitti" listesi doğrulandı (Bölüm 9). PR #1 proje sahibi tarafından birleştirildi (`516a954`), `v0.0-faz00` etiketi bu commit'e atıldı ve gönderildi |

### Kurulum betiği
Tamamlandı ve silindi (Adım 10-13). İçeriği git geçmişinde (`818a1ec` commit'i).

### Sıradaki iş
1. ✅ Sunucu başlatıldı, Unity bağlı, Claude Code kaydı ✔ Connected (2026-11-23).
2. ✅ (2026-11-24) Yol harfi sorunu bulundu ve düzeltildi: UnityMCP artık hem `C:/...` hem `c:/...` proje kaydında var.
   **VS Code yeniden yüklenip yeni sohbet açılır** (MCP araçları oturum başında yüklenir). Yeni oturumda UnityMCP araçları görünmeli
   (`ToolSearch` ile "UnityMCP" aranınca `mcp__UnityMCP__...` araçları çıkmalı).
3. ✅ Adım 18 bağlantı testi → commit `kurulum: MCP for Unity bağlantısı test edildi` (2026-11-24).
4. ✅ Adım 19: PR #1 birleştirildi, `v0.0-faz00` etiketi atıldı, yol haritasında Faz 0 ✅ (2026-11-24).

**Her çalışma oturumunda geçerli notlar**
- Unity açık olmalı ve `Window > MCP for Unity > Toggle MCP Window` (`Ctrl+Shift+M`) penceresinde sunucu
  çalışıyor olmalı. Değilse `Start Server`, sonra gerekirse `Start Session`.
- UnityMCP kaydı **Local** kapsamda, `.../PartyGame/PartyGame` proje yoluna bağlı.
  Claude Code bu klasörde açılmalı; üst klasörde açılırsa UnityMCP görünmez (`claude mcp get UnityMCP` de bulamaz).
- **Yol harfi tuzağı:** Claude Code yerel kayıtları yolun yazımına göre tutar; `C:/...` ve `c:/...` ayrı projedir.
  Terminaldeki CLI büyük harf, VS Code küçük harf kullanıyor. MCP kaydı yeniden yapılırsa (ör. Unity'de `Configure`'a
  tekrar basılırsa) küçük harfli yola da eklenmeli:
  `cmd /c "cd /d c:\Users\ardat\Desktop\Projects\PartyGame\PartyGame && claude mcp add --transport http --scope local UnityMCP http://127.0.0.1:8080/mcp"`.
  Kontrol: `~/.claude.json` içinde `projects` altında iki yazımda da `UnityMCP` olmalı.
- Editör açıkken komut satırı (batchmode) aynı projeyi açamaz.

---

## 1. Fazın amacı

Oyun kodu yazmadan önce sağlam bir zemin kurmak: doğru Unity sürümü, deponun kök klasöründe
URP projesi, doğru proje ayarları, gerekli paketler, klasör düzeni, GitHub'a ilk push ve
Claude Code'un Unity editörünü doğrudan kontrol edebilmesi için **MCP for Unity** bağlantısı.

**Neden önemli?** Yanlış ayarla başlayan bir proje (ör. ikili serileştirme, yanlış render pipeline,
`Library/` klasörünün commitlenmesi) ileride düzeltmesi saatler süren sorunlar çıkarır.

## 2. Faz sonunda elde edilecek

- Unity Hub + **Unity 6.3 LTS (6000.3.x)** + Unity CLI kurulu ve lisanslı.
- `PartyGame/` deposunun kökünde `Assets/`, `Packages/`, `ProjectSettings/` bulunan URP 3D projesi.
- `Assets/_Project/` altında vizyon belgesindeki klasör yapısı.
- Paketler: URP, Input System, Cinemachine 3, TextMeshPro (uGUI içinde), Multiplayer Play Mode, Localization.
- `Sandbox` test sahnesi.
- GitHub'da Unity dosyaları görünüyor, `Library/` yok.
- MCP for Unity kurulu; Claude Code ile Unity arasında bağlantı test edilmiş.

## 3. Ön koşullar (2026-11-21 kontrol sonuçları)

| Araç | Durum |
|---|---|
| Git 2.53 | ✅ Kurulu |
| Git LFS 3.7.1 | ✅ Kurulu, `git lfs install` yapıldı |
| GitHub CLI 2.96 | ✅ Kurulu, `ArdaTuncay` hesabıyla oturum açık |
| Unity Hub | ✅ Kurulu |
| Unity Editor 6000.3.8f1 | ✅ Kurulu (en güncel 6.3 yaması değil olabilir — Adım 4) |
| Unity CLI (`unity`) | ❌ Kurulu değil → Adım 2 |
| Python 3.12.5 | ✅ (MCP için 3.10+ yeterli) |
| **uv** | ❌ **Kurulu değil** → Adım 13 |
| Claude Code 2.1.309 | ✅ |
| Unity plugin (`unity@unity-agent-plugin` 0.1.10-beta) | ✅ Kuruldu |

## 4. Bu fazda kullanılacak skill'ler

| Skill | Ne için |
|---|---|
| `new-unity-project` | Proje kurulum akışının iskeleti (bulut bağlantısı kapalı: `--no-cloud`) |
| `unity-cli` | CLI kurulumu, oturum/lisans, editör kurulumu, proje oluşturma, editörü açma |
| `unity-package-management` | Paketleri `manifest.json`'ı elle düzenlemeden kurmak |
| `localize-unity-project` | Localization iskeleti (Öneri B onaylandı) |

> `new-unity-project` skill'i varsayılan olarak Unity Cloud'a bağlanıp UGS kimliği, LiveOps ve
> Cloud Save ekler, bir de "ilk oynanabilir döngü" kurmak ister. **Bunları kapatıyoruz**, çünkü
> ağ ve hesap altyapımız Photon; oynanış da Faz 1'de başlıyor. Bu, vizyonla değil sadece skill'in
> varsayılanlarıyla bir sapma.

## 5. İş bölümü

### 5.1 Claude Code'un yapacakları (CLI / MCP ile)
- Unity CLI kurulum komutunu çalıştırmak (onayınla).
- `unity auth` / `unity license` durumunu kontrol etmek, onayınla oturum ve lisans komutlarını çalıştırmak.
- Editör sürümünü kontrol edip gerekirse kurmak.
- Projeyi oluşturup depo köküne taşımak, Pipeline paketini kurmak, editörü açmak.
- Proje ayarlarını yapmak (Force Text, Visible Meta Files, Input System).
- Klasörleri, test sahnesini, paketleri oluşturmak/kurmak.
- `git status` ile `Library/` vb. olmadığını doğrulayıp commit + push.
- uv kurulumunu çalıştırmak (onayınla), MCP paketini eklemek, bağlantıyı test etmek.

### 5.2 Senin elle yapacakların
- Kurulum komutlarına **onay** vermek (Claude Code izin sorduğunda "Yes").
- Tarayıcıda **Unity hesabına giriş** sayfasını tamamlamak (açılınca).
- Unity Editör ilk açıldığında çıkabilecek **lisans / şartlar penceresine** tıklamak (Claude göremez).
- MCP for Unity penceresinde **Claude Code için "Configure/Register"** düğmesine basmak.
- Claude Code'u yeniden başlatmak (MCP kaydından sonra).
- GitHub'da sonucu gözle kontrol etmek.

---

## 6. Adımlar

### Adım 0 — Çalışma klasörü kuralı
- **Ne:** Bundan sonra VS Code'u ve Claude Code'u **`C:\Users\ardat\Desktop\Projects\PartyGame\PartyGame`**
  klasöründe (deponun kökünde) açacağız.
- **Neden:** `CLAUDE.md` ve Unity projesi bu klasörde. Üst klasörde açarsan Claude Code `CLAUDE.md`'yi otomatik okumaz.
- **Nasıl (sen):** VS Code > `File > Open Folder...` > `...\PartyGame\PartyGame` > `Select Folder`.
- **Test:** VS Code'un sol üstünde klasör adı `PARTYGAME`, içinde `OYUN_VIZYONU.md`, `CLAUDE.md` görünmeli.

### Adım 1 — Faz dalını aç
- **Claude:** `git checkout main && git pull && git checkout -b faz-00-kurulum`
- **Test:** `git branch` çıktısında `* faz-00-kurulum` görünmeli.

### Adım 2 — Unity CLI'yi kur
- **Neden:** `new-unity-project` ve `unity-package-management` skill'leri editörü ve paketleri bu
  komut satırı aracıyla yönetiyor. Unity Hub'ın yerini almaz, yanında çalışır.
- **Claude (PowerShell):** `irm https://unity.com/install.ps1 | iex`
- **Sen:** Yeni bir terminal açılması gerekebilir; Claude Code'u kapatıp açman istenebilir.
- **Test:** `unity --version` → bir sürüm numarası yazmalı. `unity self-update --check --format json` → güncel olmalı.
- **Beklenen sonuç:** `unity` komutu her terminalde çalışıyor.

### Adım 3 — Unity hesabı, lisans ve şartlar
- **Claude:** `unity auth status --format json` ve `unity license status --format json` ile kontrol.
- Oturum yoksa Claude **sana sorar**, "evet" dersen `unity auth login` çalıştırır → **tarayıcı açılır, sen
  giriş yaparsın**. Sonra `unity license activate --personal --accept-eula` (ücretsiz Unity Personal).
- **Önemli:** "Evet" demek Unity Editor Yazılım Şartları'nı ve Personal EULA'yı kabul etmek demektir
  (https://unity.com/legal/editor-terms-of-service/software). Unity Hub'da zaten lisansın varsa bu adım kısa sürer.
- **Test:** iki komut da "signed in" ve "active license" göstermeli.

### Adım 4 — Unity 6.3 LTS sürümünü netleştir
- **Neden:** Vizyon "Unity 6 LTS" diyor; güncel LTS **6.3**. Photon Fusion 2 de 6.3.x'i destekliyor;
  6.6/6.7'yi listelemiyor. Bu yüzden `new-unity-project`'in "en yeni sürüm" varsayılanını **kullanmıyoruz**.
- **Claude:** `unity editors --installed --format json` ve 6000.3 serisinin en güncel yamasını listeler.
- **Karar (sen):** Kurulu `6000.3.8f1` mi, en güncel 6000.3 yaması mı? (Öneri: en güncel yama.)
- **Kurulum (gerekirse):** `unity editors install <6000.3.x>` + **Windows Build Support** modülü.
  Alternatif elle yol: Unity Hub > `Installs` > `Install Editor` > `Unity 6.3 (LTS)` > modüllerden
  `Windows Build Support (IL2CPP)` işaretle > `Install`.
- **Test:** `unity editors --installed` çıktısında seçilen sürüm görünmeli.

### Adım 5 — Kod editörü (VS Code) bağlantısı
- **Neden:** Unity'nin C# kodunu açması, hata göstermesi ve otomatik tamamlama için.
- **Sen (VS Code):** Extensions (Ctrl+Shift+X) > "Unity" ara > yayıncısı **Microsoft** olan
  "Unity" eklentisini `Install`. (C# Dev Kit de onunla gelir.)
- **Claude (Adım 9'da):** `com.unity.ide.visualstudio` paketi kurulu olduğunu doğrular (VS Code desteği bu paketle gelir).
- **Sen (Adım 6'dan sonra, editörde):** `Edit > Preferences > External Tools > External Script Editor` > `Visual Studio Code`.
- **Test:** Projede bir `.cs` dosyasına çift tıklayınca VS Code'da açılmalı.

### Adım 6 — Projeyi oluştur ve depo köküne yerleştir
- **Sorun:** Unity CLI (ve Hub) projeyi **boş** bir klasöre kurar; depo kökünde `.git` ve belgeler var.
- **Çözüm:** Projeyi geçici bir klasörde oluşturup içeriğini köke taşıyacağız.
- **Claude:**
  1. Şablon kimliğini doğrula: `unity templates --editor-version <sürüm> --type core --format json`
     → **`com.unity.template.urp-blank` ("Universal 3D")** seçilecek.
  2. Oluştur:
     ```
     unity projects create "KAOS" --output-dir "C:\Users\ardat\Desktop\Projects\PartyGame\_gecici"
       --editor-version <sürüm> --template com.unity.template.urp-blank --no-cloud --non-interactive --format json
     ```
  3. `_gecici\KAOS\` içindeki **`Assets/`, `Packages/`, `ProjectSettings/`** klasörlerini depo köküne taşı.
     `Library/`, `Logs/`, `UserSettings/` taşınmaz (Unity yeniden üretir). Şablonun kendi `.gitignore`'u
     varsa bizimkiyle karşılaştırılır, bizimki korunur.
  4. `_gecici` klasörünü sil.
- **Test:** Depo kökünde `Assets`, `Packages`, `ProjectSettings` klasörleri ve `ProjectSettings/ProjectVersion.txt`
  içinde seçilen sürüm yazmalı.

### Adım 7 — Pipeline paketini kur ve editörü aç
- **Neden:** `unity command`, `unity status` gibi komutların çalışan editörle konuşması için gerekli (`unity-cli` skill'i).
- **Claude:** `unity pipeline install --project-path <depo kökü>` → `unity open <depo kökü>` →
  `unity status --until-ready --project-path <depo kökü>`.
- **Sen:** Editör ilk kez açılırken bir **şartlar/lisans penceresi** çıkarsa `Accept`/`Agree` de.
  (Claude bu pencereyi göremez.) "Safe Mode" penceresi çıkarsa Claude'a haber ver.
- **Test:** Unity editörü açık, alt kısımdaki **Console** penceresinde (`Window > General > Console`) kırmızı hata yok.
- **Beklenen sonuç:** Örnek sahne (SampleScene) URP ile normal görünüyor (pembe materyal yok).

### Adım 8 — Proje ayarları
Claude CLI/eval ile yapar; elle yol da yazılı:

| Ayar | Değer | Elle yol | Neden |
|---|---|---|---|
| Asset Serialization | **Force Text** | `Edit > Project Settings > Editor > Asset Serialization > Mode` | Git farkları okunabilir olur; **Photon Fusion zorunlu tutar** |
| Version Control | **Visible Meta Files** | `Edit > Project Settings > Version Control > Mode` | `.meta` dosyaları commitlenmeli |
| Active Input Handling | **Input System Package (New)** | `Edit > Project Settings > Player > Other Settings > Active Input Handling` | Vizyon: yeni Input System. Değişince editör yeniden başlar |
| Company / Product Name | `KAOS Studio` (geçici) / `KAOS` | `Edit > Project Settings > Player` | Kayıt klasörü ve build adı |
| Color Space | Linear (URP varsayılanı) | `Player > Other Settings > Rendering` | Doğru ışık hesabı |
| Run In Background | **Açık** | `Player > Resolution and Presentation > Run In Background` | Ağ testinde pencere arka plandayken oyun durmasın |

- **Test:** Claude ayarları geri okur (`script eval`). Sen de `Edit > Project Settings` yollarından gözle bakabilirsin.

### Adım 9 — Paketler
- **Claude:** `unity command package add ...` ile tek seferde (`unity-package-management` skill'i).
  Önce `unity command package list` ile şablonda gelenleri görür, eksikleri ekler.

| Paket | Kimlik | Neden |
|---|---|---|
| URP | `com.unity.render-pipelines.universal` | Şablonla gelir |
| Input System | `com.unity.inputsystem` | Şablonla gelebilir; yoksa eklenir |
| Cinemachine 3 | `com.unity.cinemachine` | Dinamik kamera (Target Group) |
| uGUI + TextMeshPro | `com.unity.ugui` | Unity 6'da TMP bu pakete dahil |
| Multiplayer Play Mode | `com.unity.multiplayer.playmode` | Tek editörden 2-4 oyuncu testi (6.3+ ister) |
| Visual Studio / VS Code entegrasyonu | `com.unity.ide.visualstudio` | VS Code desteği |
| Localization | `com.unity.localization` | TR/EN en baştan (Öneri B) |
| AI Navigation | `com.unity.ai.navigation` | **Şimdi değil**, Faz 8'de |
| Photon Fusion 2 | .unitypackage | **Şimdi değil**, Faz 2'de |

- **Test:** `Window > Package Management > Package Manager` (eski menüde `Window > Package Manager`) >
  `In Project` sekmesinde listedeki paketler görünmeli. Console'da hata olmamalı.

### Adım 10 — TextMeshPro temel kaynakları
- **Claude veya sen:** `Window > TextMeshPro > Import TMP Essential Resources` > `Import`.
- **Neden:** Varsayılan font ve shader'lar olmadan TMP metinleri görünmez.
- **Test:** `Assets/TextMesh Pro/` klasörü oluşmalı.
- **Not:** Türkçe karakterler (ğ, ş, ı, İ, ö, ç, ü) için font atlası Faz 9/10'da ayrıca ayarlanacak.

### Adım 11 — Klasör yapısı
- **Claude:** Aşağıdaki klasörleri oluşturur; her birine Git boş klasörü takip etsin diye `.gitkeep` koyar
  (Unity nokta ile başlayan dosyaları görmez).
  ```
  Assets/_Project/
  ├── Scripts/      (Core, Network, Player, Minigames, Bots, UI, Utils alt klasörleri ileride)
  ├── Prefabs/
  ├── Scenes/
  ├── ScriptableObjects/
  ├── Art/          (Materials, Models, Textures)
  ├── Audio/
  ├── UI/
  └── Localization/
  ```
- **Neden `_Project`?** Alt çizgi klasörü listenin en üstüne getirir; Asset Store paketleriyle karışmaz.
- **Test:** `Project` penceresinde `Assets > _Project` ve alt klasörleri görünmeli.

### Adım 12 — Test sahnesi
- **Claude:** `Assets/_Project/Scenes/Sandbox.unity` oluşturur: zemin (Plane, 20×20), Directional Light,
  Main Camera (konum `0, 12, -10`, rotasyon `55, 0, 0`). Şablonun `SampleScene`'i silinir.
  Sahne `File > Build Profiles > Scene List`'e eklenir.
- **Test:** Sahneyi açıp Play'e bas → eğik açıdan gri bir zemin görmelisin, Console temiz.

### Adım 13 — Localization iskeleti (Öneri B onaylandı)
- **Claude (`localize-unity-project` skill'i):** `Edit > Project Settings > Localization` > `Create`
  ile ayar dosyası `Assets/_Project/Localization/` altına; locale'ler **Turkish (tr)** ve **English (en)**;
  String Table Collection **`UI`** oluşturulur; ilk anahtar `menu.play` = "Oyna" / "Play".
- **Test:** `Window > Asset Management > Localization Tables` → `UI` tablosunda iki sütun (tr, en) görünmeli.

### Adım 14 — İlk Unity commit'i ve push
- **Claude:** Editörde `File > Save Project`; sonra `git add -A` → `git status` ile kontrol:
  **`Library/`, `Temp/`, `Logs/`, `UserSettings/` listede olmamalı.** Her asset'in `.meta` dosyası olmalı.
- **Commit:** `kurulum: Unity 6.3 LTS URP projesi depo köküne oluşturuldu`
- **Push:** `git push -u origin faz-00-kurulum`
- **Sen (GitHub):** `github.com/ArdaTuncay/PartyGame` > dal seçiciden `faz-00-kurulum` →
  `Assets`, `Packages`, `ProjectSettings` klasörlerini görmelisin; `Library` olmamalı.
- **Bu commit "geri dönüş noktası"dır;** bundan sonra bir şey bozulursa buraya dönebiliriz.

### Adım 15 — uv kurulumu (MCP for Unity gereksinimi)
- **Neden:** MCP for Unity'nin sunucusu Python ile çalışır ve **uv** (hızlı Python paket yöneticisi) ile başlatılır.
  Paket uv'yi kendisi kurmaz.
- **Claude (onayınla):** `winget install --id=astral-sh.uv -e`
  (alternatif: `powershell -ExecutionPolicy ByPass -c "irm https://astral.sh/uv/install.ps1 | iex"`)
- **Test:** yeni terminalde `uv --version` → sürüm yazmalı.

### Adım 16 — MCP for Unity paketini ekle
- **Claude:** Güncel README'den kararlı sürüm etiketini doğrular. `main` kanalı tercih edilir
  (yeni sürümler önce `beta`'ya gelir). Git adresi:
  `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0`
  (2026-11-23 kontrolü: son kararlı sürüm **v10.3.0**, 2026-10-04. Deponun varsayılan dalı artık `beta`;
  README hâlâ `#main` / `#v10.0.0` gösteriyor. Sabit etiket her bilgisayarda aynı sürümü kurar.)
- **Elle yol:** `Window > Package Management > Package Manager` > sol üstteki **`+`** > `Install package from git URL...`
  > adresi yapıştır > `Install`.
- **Test:** Package Manager'da "MCP for Unity" görünmeli; üst menüde **`Window > MCP for Unity`** çıkmalı.

### Adım 17 — MCP kurulum sihirbazı ve Claude Code kaydı
- Paket kurulunca sihirbaz kendiliğinden açılır (açılmazsa `Window > MCP for Unity`).
- **Sen:**
  1. Python ve uv satırları **yeşil** olmalı. "uv Not Found" kırmızıysa → "Choose UV Install Location" ile
     `%LOCALAPPDATA%\Microsoft\WinGet\Links\uv.exe` seç.
  2. Taşıma yöntemi (transport): **HTTP** (varsayılan, `http://localhost:8080/mcp`).
  3. İstemci listesinde **Claude Code** → **`Configure`** (bazı sürümlerde `Register`) düğmesi.
     "Claude Not Found" yazarsa → "Choose Claude Location" ile `claude.exe` yolunu göster
     (Claude Code'da `where claude` çıktısı).
  4. Sunucu başlamadıysa `Start Server`.
- **Ne olur?** Eklenti arka planda `claude mcp add ... UnityMCP` komutunu çalıştırıp Claude Code'a kaydeder.
- **Sen:** Claude Code'u **kapat ve yeniden aç** (VS Code'da Claude panelini kapatıp açmak ya da VS Code'u yeniden başlatmak).
- **Test:** Terminalde `claude mcp list` → **`UnityMCP`** satırı **connected/✓** olmalı.
  MCP for Unity penceresindeki durum **`Connected`** yazmalı.

### Adım 18 — Bağlantı testi
Claude Code yeniden açıldıktan sonra Claude şunları **MCP ile** yapar ve her birini anlatır:
1. Aktif sahneyi okur → "Sandbox" olduğunu söyler.
2. Orijinde (`0, 3, 0`) **`MCP_Test_Kupu`** adlı kırmızı bir küp oluşturur ve **Rigidbody** ekler.
   → **Sen:** `Hierarchy`'de küpü, `Scene` görünümünde kırmızı küpü görmelisin.
3. Play moduna girer → küp zemine düşer; Play'den çıkar.
4. Console'u okur → hata yok.
5. Test küpünü siler, sahneyi kaydeder.
- **Beklenen sonuç:** Tüm adımlar birkaç saniyede, sen editöre dokunmadan gerçekleşir.
- **Commit:** `kurulum: MCP for Unity eklendi ve bağlantı test edildi`
  (`Packages/manifest.json` değişikliği + varsa MCP ayar dosyaları; kişisel yol içeren dosya varsa `.gitignore`'a eklenir).

### Adım 19 — Fazı kapat
- Bitti tanımını birlikte kontrol et (Bölüm 9).
- GitHub'da Pull Request: `faz-00-kurulum` → `main` (`gh pr create` Claude yapar, **sen GitHub'da "Merge pull request"e basarsın**).
- **Claude:** `git checkout main && git pull && git tag v0.0-faz00 && git push --tags`
- Yol haritasında Faz 0 → ✅ (`plan: faz 0 tamamlandı olarak işaretlendi`).

---

## 7. MCP for Unity kurulamazsa ne yapılacak?

Sırayla dene; **en fazla 1 oturum** uğraşılır, sonra B planına geçilir ve karar `docs/kararlar/`'a yazılır.

1. **Sık hatalar tablosu** (Bölüm 8) — özellikle uv yolu, port 8080 çakışması, "Claude Not Found".
2. `Window > MCP for Unity` > **`Restart Server`**, sonra Claude Code'u yeniden başlat.
3. Taşıma yöntemini **stdio**'ya çevir (`Window > MCP for Unity > Settings`), yeniden `Configure`, Claude Code'u yeniden başlat.
4. Elle kayıt (doğrulanmamış, son çare): `claude mcp add --transport http UnityMCP http://localhost:8080/mcp`.
5. ~~B planı — Unity CLI + `unity-pipeline`~~ → **iptal** (2026-11-23: `unity-pipeline` kullanılmıyor).
   Gerekirse proje sahibine yeniden sorulabilir.
6. **C planı — elle:** Claude her editör adımını menü yollarıyla anlatır, sen tıklarsın (vizyon 12.2 bunu öngörüyor).
7. Sorunu https://github.com/CoplayDev/unity-mcp/issues üzerinden takip et; yeni sürüm çıkınca tekrar dene.

## 8. Sık hatalar ve çözümleri

| Belirti | Neden | Çözüm |
|---|---|---|
| `Project path already exists` (çıkış kodu 6) | CLI dolu klasöre proje kurmaz | Adım 6'daki geçici klasör yöntemi |
| Editör açılıyor ama komutlar beklemede kalıyor | İlk açılışta şartlar/lisans penceresi açık | Pencereyi sen kabul et; `unity terms accept` |
| Materyaller **pembe** | URP olmayan şablon ya da bozuk shader | Şablon `urp-blank` mi kontrol; `Edit > Project Settings > Graphics` URP asset atanmış mı |
| `git status`'ta `Library/` görünüyor | `.gitignore` yanlış yerde | `.gitignore` depo kökünde olmalı; yanlışlıkla eklendiyse `git rm -r --cached Library` |
| "LF will be replaced by CRLF" uyarısı | Windows satır sonu | Zararsız; `.gitattributes` yönetiyor |
| Input System açınca "editör yeniden başlatılsın mı?" | Normal | `Yes` |
| `unity` komutu bulunamadı | Kurulumdan sonra PATH yenilenmedi | Terminali/VS Code'u kapatıp aç |
| `uv Not Found` | uv kurulu değil ya da birden fazla uv | Adım 15; "Choose UV Install Location" |
| `Claude Not Found` | Unity, `claude.exe`'yi bulamıyor | "Choose Claude Location"; `where claude` |
| `claude mcp list`'te UnityMCP yok | Kayıt yapılmadı ya da Claude yeniden başlatılmadı | `Configure`'a tekrar bas, Claude Code'u yeniden aç |
| CLI'da UnityMCP ✔ Connected ama VS Code'daki Claude'da MCP araçları yok | Kayıt `C:/...` yoluna yapılmış, VS Code `c:/...` kullanıyor (ayrı proje sayılıyor) | Bölüm 0 "Yol harfi tuzağı" notundaki `cmd /c ... claude mcp add ...` komutu, sonra VS Code'u yeniden yükle |
| "No Unity Instances Found" | Unity kapalı ya da sunucu durmuş | Unity açık mı? `Restart Server` |
| Port 8080 kullanımda | Başka program (ör. Tailscale) | MCP ayarlarından portu değiştir (ör. 8090) |
| `fatal: not in a git directory` (MCP) | Git güvenlik ayarı | `git config --global --add safe.directory "C:/Users/ardat/Desktop/Projects/PartyGame/PartyGame"` |
| Proje çok yavaş açılıyor | İlk açılış `Library/` üretir | Normal (5-15 dk). Antivirüs proje klasörünü tarıyorsa istisna ekle |

## 9. "Bitti" tanımı

> 2026-11-24 kontrolü: ilk beş madde dosyalardan ve MCP ile doğrulandı; altıncısı PR #1 birleşince tamamlandı.

- [x] Unity 6.3 LTS (6000.3.8f1) ile proje depo kökünde hatasız açılıyor, Console temiz (0 hata, 0 uyarı).
- [x] Asset Serialization = Force Text, Visible Meta Files, Input System (New) aktif.
- [x] Paketler kurulu (Cinemachine 3 karar gereği Faz 2'de); `Assets/_Project/` yapısı ve `Sandbox` sahnesi var.
- [x] GitHub'da Unity dosyaları var, `Library/`/`Temp/`/`Logs/`/`UserSettings/` yok.
- [x] `claude mcp list` → UnityMCP bağlı; MCP ile küp oluşturma/Play/silme testi başarılı.
- [x] `main`'e birleştirildi, `v0.0-faz00` etiketi atıldı.

## 10. Commit mesajı önerileri

1. `kurulum: Unity 6.3 LTS URP projesi depo köküne oluşturuldu`
2. `kurulum: proje ayarları, paketler ve klasör yapısı eklendi`
3. `kurulum: Sandbox test sahnesi eklendi`
4. `kurulum: yerelleştirme iskeleti (TR/EN) eklendi`
5. `kurulum: MCP for Unity eklendi ve bağlantı test edildi`
6. `plan: faz 0 tamamlandı olarak işaretlendi`

## 11. Belirsizlikler (fazın başında doğrulanacak)

- ~~6000.3 serisinin en güncel yama numarası~~ → 6000.3.8f1 ile devam (yükseltme `HATIRLATMALAR.md` #1).
- ~~MCP for Unity'nin kararlı sürüm etiketi~~ → `v10.3.0` (2026-11-23, GitHub releases).
- MCP kaydının Claude Code'da hangi kapsamda (kullanıcı/proje) yapıldığı; proje kapsamındaysa `.mcp.json` commitlenebilir (yalnızca `localhost` adresi içerir).
- URP şablonunda Input System'in hazır gelip gelmediği ve varsayılan `InputSystem_Actions` dosyası.
