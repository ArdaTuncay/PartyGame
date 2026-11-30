# Faz 2 — Karakter Hissi: Zıplama, Kaygan Fizik, Kamera (ağ üzerinde)

> **Dal:** `faz-02-karakter-hissi` · **Etiket:** `v0.2-faz02` · **Tahmini süre:** 2-3 oturum
> **Bağımlılık:** Faz 1 · **Durum:** 🔨 İndirmesiz ön adımlar (2026-11-24) · İlerleme: [INDIRMESIZ_CALISMA.md](INDIRMESIZ_CALISMA.md)
>
> 🔁 **Öneri A onaylandı (2026-11-23).** Bu plan eski Faz 1'dir; artık **Faz 2**. Ayrıntılı yeniden
> düzenleme Faz 2'nin başında yapılacak. Şimdiden bilinen değişiklikler:
> - **Adım 2-4 ve Adım 5'in temel hali Faz 1'de yapıldı** (Input Actions, hareket ayarları, girdi okuyucu,
>   ağda koşan kapsül). Bu faz onların üstüne kurar.
> - Her şey ağ üzerinde: hareket `FixedUpdateNetwork()` içinde, test `GameMode.Single` ve MPPM ile.
> - Ağ fizik yöntemi (Physics Addon / KCC) Faz 1 Adım 9'da seçilmiş olacak; bu faz o yönteme göre yazılır.
> - `craft-game-floors` skill'i onaylandı; "karakter hareketi" kontrol listesi kullanılır.
> - **Önerilen:** Bu faza başlamadan Unity yama yükseltmesini sor (`docs/plan/HATIRLATMALAR.md` #1).

---

## 1. Fazın amacı
Oyunun temel hissini kurmak: yer tutucu bir karakter WASD/gamepad ile akıcı koşar, zıplar;
kamera eğik üstten takip eder. "Kaygan-komik ama kontrol asla kaybolmaz" hissinin ilk taslağı.

## 2. Faz sonunda elde edilecek
- `Sandbox` sahnesinde kapsül + "burun" (yönü gösteren küçük küp) şeklinde yer tutucu karakter.
- Klavye ve gamepad ile hareket, zıplama, yer kontrolü (yerdeyken zıplar, havada iki kere zıplamaz).
- 55° eğik açıyla takip eden Cinemachine kamerası (Faz 4/5'te Target Group'a dönüşecek).
- Hareket ayarları bir **ScriptableObject**'te (hız, ivme, sürtünme, zıplama gücü) → oynarken ayarlanabilir.
- Mimari: **Girdi → Hareket mantığı → Görsel** katmanları ayrı.

## 3. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `fix-3d-physics-collisions` | Zemin kontrolü, çarpışma katmanları, karakterin duvara takılması |
| `unity-package-management` | Input System/Cinemachine sürüm kontrolü |
| `craft-game-floors` | "Karakter hareketi" hissi kontrol listesi (onaylandı) |

## 4. İş bölümü
### 4.1 Claude Code (MCP / kod)
- Input Actions dosyası, C# scriptleri, karakter prefab'ı, kamera kurulumu, test sahnesi düzeni.
- Play modunda MCP ile karakterin konumunu okuyup davranışı doğrulama, Console kontrolü.
### 4.2 Sen
- **Oynayıp hissi değerlendirmek** (en önemli iş!): "çok kaygan / çok ağır / zıplama yüzer gibi" gibi geri bildirim.
- Gamepad'in varsa takıp test etmek.
- Ayar dosyasındaki sayıları Inspector'da değiştirip denemek.

## 5. Mimari (neden böyle?)
```
KaosControls.inputactions ──► PlayerInputReader ──► InputFrame (struct: Move, JumpPressed, GrabHeld)
                                                         │
                                         CharacterMotor (saf C# hesap: hız, ivme, zıplama)
                                                         │
                                          CharacterBody (Unity bileşeni: fiziği uygular)
                                                         │
                                          CharacterVisual (yalnızca görünüm: eğilme, zıplama esnemesi)
```
- **InputFrame** Faz 2'de Fusion'ın `INetworkInput` yapısına neredeyse birebir dönüşür; botlar da (Faz 4/8) aynı yapıyı üretir.
- **CharacterMotor** Unity'den bağımsız hesap yapar (girdi + mevcut hız + dt → yeni hız). Ağa geçince aynen kullanılır.
- **CharacterVisual** ayrı olduğu için görsel model değişince (Faz 11-12) oynanış kodu değişmez (vizyon Bölüm 10).

## 6.0 İndirmesiz ön adımlar (2026-11-24 eklendi)

> Dal `faz-02-karakter-hissi`, `faz-01-photon-fusion`'ın üstüne açıldı. Ağa bağlı karakter gövdesi yine bilerek
> yazılmadı; aşağıdakiler saf hesap, görsel ve sahne işleridir.

| Ön adım | Ne yapıldı | Test |
|---|---|---|
| Ö1 Zıplama hesabı (Adım 6'nın mantığı) | `CharacterMotor.StepVertical` + `JumpState`; ayarlara zıplama alanları (1,6 m, -30, coyote 0,1, buffer 0,1, zıpladıktan sonra 0,1 sn yer yok sayılır) | EditMode: yükseklik, coyote, buffer, çift zıplama yok, yerçekimi |
| Ö2 Görsel esneme (Adım 9) | `CharacterVisual` + `CharacterVisualSimulator` + `ICharacterMotionSource`; craft-game-floors sayıları (uzama 1,1, basılma 0,85, eğilme 8°, nefes alma) | EditMode hesap; PlayMode sahte kaynakla "yalnızca görsel değişir" |
| Ö3 Test parkuru (Adım 8) | Sandbox'ta `TestCourse`: 3 kutu, rampa + kenarı açık platform, dar köprü | Ekran görüntüsü (`Temp/UIReview/`) |

**Bekleyenler:** Adım 5-6'nın gövdesi (Fusion), Adım 7 kamera (**Cinemachine indirmesi**), Adım 8'in "10 dakika oyna" kısmı,
his ayarı. `CharacterVisual`'ın nesne yapısı: kök (çarpışma) → `Visual` (merkez ayak hizasında, `CharacterVisual`) → model.

## 6. Adımlar

### Adım 1 — Dal
`git checkout main && git pull && git checkout -b faz-02-karakter-hissi`

### Adım 2 — Input Actions dosyası
- **Claude:** `Assets/_Project/Settings/Input/KaosControls.inputactions` oluşturur. Action Map **`Gameplay`**:
  | Action | Tip | Klavye | Gamepad |
  |---|---|---|---|
  | Move | Value / Vector2 | WASD (2D Vector composite) | Left Stick |
  | Jump | Button | Space | Button South (A / Çarpı) |
  | Grab | Button | E, Left Mouse | Button West (X / Kare) |
  Map **`UI`** şablonun varsayılanıyla bırakılır. "Generate C# Class" açılır → `KaosControls.cs`.
- **Test:** Dosyaya çift tıkla → Input Actions penceresinde 3 action görünmeli.
- **Commit:** `özellik: oyuncu girdi eylemleri (Move, Jump, Grab) tanımlandı`

### Adım 3 — Hareket ayarları (ScriptableObject)
- **Claude:** `CharacterMovementSettings.cs` → alanlar: `maxSpeed` (7), `acceleration` (40), `deceleration` (25),
  `airControl` (0.6), `turnSpeed` (720°/sn), `jumpHeight` (1.6 m), `gravity` (-30), `coyoteTime` (0.1 sn),
  `jumpBuffer` (0.1 sn). Varlık: `Assets/_Project/ScriptableObjects/Player/DefaultMovement.asset`.
- **Neden "coyote time" ve "jump buffer"?** Kenardan düşerken bir an geç basılan zıplamayı ve yere
  değmeden hemen önce basılan zıplamayı kabul eder; oyuncu "bastım ama zıplamadı" demez.
- **Test:** Project'te asset'i seç → Inspector'da sayılar görünmeli.

### Adım 4 — Girdi okuyucu
- **Claude:** `PlayerInputReader.cs` → Input System'den okur, her karede bir `InputFrame` üretir.
  Kamera eğik olduğu için Move yönü **kameraya göre** düzlenir (W = ekranın yukarısı).
- **Test:** Play'de Console'a geçici log (test sonrası silinir): WASD'ye basınca Move değerleri değişmeli.

### Adım 5 — Karakter gövdesi ve hareket
- **Karar:** Faz 1'de `Rigidbody` (interpolation açık, rotasyon kilitli, sürtünmesiz Physic Material) +
  kendi `CharacterMotor` hesabımız. **Neden Rigidbody?** Vizyon "fizik tabanlı" diyor; itilme/fırlatılma
  Faz 3'te doğal olsun. Ağ tarafındaki son yöntem Faz 2'de (Physics Addon vs KCC) küçük bir denemeyle seçilecek;
  `CharacterMotor` iki durumda da aynen kullanılabilir.
- **Claude:** `CharacterMotor.cs` (saf C#), `CharacterBody.cs` (`FixedUpdate`'te hızı uygular, zemin kontrolü
  `SphereCast` ile, "Ground" katmanı). Prefab: `Assets/_Project/Prefabs/Player/PlayerCharacter.prefab`
  (Capsule 1.8 m, burun küpü, Rigidbody, CapsuleCollider).
- **Katmanlar:** `Edit > Project Settings > Tags and Layers` → `Ground`, `Player`, `Grabbable`.
- **Test:** Play → WASD ile koşmalı, bırakınca kısa bir kayıp durmalı, dönüş yumuşak olmalı. Duvara takılmamalı.

### Adım 6 — Zıplama ve yer kontrolü
- **Test:** Space → bir kez zıplar; havadayken tekrar basmak işe yaramaz; kenardan düşerken 0.1 sn içinde basınca zıplar.
- **Beklenen:** Zıplama "yüzer" değil, hızlı çıkış hızlı iniş (yerçekimi -30 bunun için yüksek).
- **Commit:** `özellik: karakter koşma, zıplama ve yer kontrolü eklendi`

### Adım 7 — Kamera
- **Claude:** `GameObject > Cinemachine > Cinemachine Camera` → `PlayerFollowCam`; Position Control =
  `Follow` (offset `0, 12, -9`), Rotation Control = sabit **55°** X açısı. (Faz 4'te `Target Group Camera`'ya geçecek.)
- **Test:** Karakteri gezdir → kamera yumuşakça takip etmeli, açı değişmemeli.
- **Commit:** `özellik: eğik açılı takip kamerası eklendi`

### Adım 8 — Test parkuru
- **Claude (MCP):** Sandbox'a rampa, 3 farklı yükseklikte kutu, dar köprü, kenarı açık platform ekler.
- **Sen:** 10 dakika oyna, şu soruları cevapla: Durması çok mu uzun? Zıplama yeterli mi? Gamepad nasıl?
- **Claude:** geri bildirime göre `DefaultMovement.asset` değerlerini ayarlar.
- **Commit:** `özellik: hareket test parkuru ve ayar iyileştirmeleri`

### Adım 9 — Görsel geri bildirim (basit)
- **Claude:** `CharacterVisual.cs` → zıplarken uzama, inerken basılma (squash & stretch), koşarken hafif öne eğilme.
  Yalnızca görsel alt nesneyi etkiler.
- **Test:** Zıplayınca karakter esneyip yere inince basılmalı; çarpışma kutusu değişmemeli.
- **Commit:** `görsel: karaktere basit esneme ve eğilme efekti eklendi`

### Adım 10 — Fazı kapat
PR → main, `v0.2-faz02` etiketi, yol haritası güncelleme.

## 7. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| Karakter devriliyor | Rigidbody rotasyonu serbest | `Constraints > Freeze Rotation X, Z` (Y'yi kodla döndürüyoruz) |
| Duvara yapışıyor | Sürtünme | Sürtünmesiz Physic Material (Friction 0, Combine Minimum) |
| Yokuşta kayıyor/titriyor | Yer normali hesaba katılmıyor | Hızı zemin düzlemine izdüşür (`Vector3.ProjectOnPlane`) |
| Hareket titrek görünüyor | Kamera Update, fizik FixedUpdate | Rigidbody `Interpolate` açık |
| Tuşlar çalışmıyor | Active Input Handling eski | Faz 0 Adım 8 ayarı |
| W ekranın yukarısına gitmiyor | Yön kameraya göre değil | Move'u kameranın yatay ileri/sağ vektörüne göre dönüştür |
| İki kere zıplıyor | Yer kontrolü zıplamadan hemen sonra hâlâ "yerde" | Zıplamadan sonra 0.1 sn yer kontrolünü yok say |

## 8. "Bitti" tanımı
- [ ] Klavye ve gamepad ile koşma/zıplama akıcı, Console temiz.
- [ ] Hareket değerleri ScriptableObject'te, kod içinde sabit sayı yok.
- [ ] Girdi, hareket ve görsel ayrı sınıflarda.
- [ ] Sen hissi "kabul edilebilir" buldun.

## 9. Commit mesajı önerileri
Adımlarda yazılı. Son: `plan: faz 2 tamamlandı olarak işaretlendi`

## 10. Belirsizlikler
- Ağda karakter yöntemi (Rigidbody + Physics Addon mu, Photon'un Simple KCC addon'u mu) → Faz 1 Adım 9'daki denemeyle seçilmiş olacak.
