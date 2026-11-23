# Faz 3 — Tut, Fırlat ve Sersemleme (Ağ Üzerinde)

> **Dal:** `faz-03-tut-firlat` · **Etiket:** `v0.3-faz03` · **Tahmini süre:** 3-4 oturum
> **Bağımlılık:** Faz 2 · **Durum:** 🔨 İndirmesiz ön adımlar (2026-11-24) · İlerleme: [INDIRMESIZ_CALISMA.md](INDIRMESIZ_CALISMA.md)

---

## 1. Fazın amacı
Oyunun imza mekaniği: yakındaki oyuncuyu veya nesneyi **tutmak**, basılı tutup güç doldurarak
**fırlatmak**, fırlatılanın **sersemlemesi** ve tutulanın hızlı tuşlamayla **kurtulması**. Hepsi ağda tutarlı.

## 2. Faz sonunda elde edilecek
- `Grabbable` sözleşmesi: oyuncular ve nesneler (ör. ileride bomba) aynı sistemle tutulur.
- Tut → taşı → bas-tut-bırak ile güçlü fırlatma. Fırlatılan oyuncu yay çizerek uçar, yere düşünce sersemler.
- Tutulan oyuncu tuşlara hızlıca basarak kurtulur (kurtulma çubuğu).
- Sersemleme: kısa süre kontrol kaybı + yıldızlar/sallanma (yer tutucu efekt).
- Hepsi host yetkili; gecikmeli istemcide de "tuttum" hissi anında.
- Test sahnesi: 3 tutulabilir kutu + ring kenarı (düşme testi için).

## 3. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `fix-3d-physics-collisions` | Tutma alanı (OverlapSphere), tetikleyiciler, fırlatılan oyuncunun duvardan geçmemesi |
| `craft-game-floors` *(onaylanırsa)* | "Geri bildirim" (feedback) kontrol listesi |

## 4. İş bölümü
### 4.1 Claude Code
- Scriptler, durum makinesi, test sahnesi (MCP), MPPM ile 2-4 oyunculu test, gecikme simülasyonuyla doğrulama.
### 4.2 Sen
- Oynayıp değerlendirme: tutma mesafesi, fırlatma gücü, sersemleme süresi, kurtulma zorluğu.
- Tasarım kararı: aynı anda iki kişi birbirini tutmaya çalışırsa kim kazanır? (Öneri: tuşa ilk basan — host tick sırasına göre.)

## 5. Tasarım ve mimari
**Oyuncu durumları (ağda `[Networked]` enum):**
```
Normal ──Tut──► Holding ──Fırlat──► Normal
  │                                 
  ├──tutuldu──► Held ──kurtuldu──► Normal
  │               └──fırlatıldı──► Thrown ──yere değdi──► Stunned ──süre──► Normal
  └──elendi──► Eliminated (Faz 4)
```
- `GrabSystem` (NetworkBehaviour): Grab'e basınca önde 1.2 m yarıçapta **lag compensated** arama
  (`Runner.LagCompensation.OverlapSphere` + Hitbox) → en yakın `IGrabbable`.
  **Neden lag compensation?** İstemci, ekranında gördüğü konuma göre tutabilsin; yoksa gecikmede "kaçırdım" hissi olur.
- Tutulan oyuncu tutanın başının üstünde taşınır; hareketi tutanınkine bağlanır, kendi girdisi "kurtulma"ya sayılır.
- Fırlatma gücü: Grab basılı tutuldukça 0→1 (0.8 sn'de dolar), hız = lerp(min 8, max 18) m/s, 35° yukarı açı.
- Ayarlar `GrabThrowSettings` ScriptableObject'inde.
- Fırlatılan oyuncu ağda Faz 2'deki yönteme göre (KCC: hızı biz uygularız / Rigidbody: impulse) uçar.

## 6.0 İndirmesiz ön adımlar (2026-11-24 eklendi)

> Dal `faz-03-tut-firlat`, `faz-02-karakter-hissi`'nin üstüne açıldı. Ağ (tutma araması, taşıma, fırlatılan
> gövdenin uçuşu) yazılmadı; Bölüm 5'teki kurallar ve hesaplar saf C# olarak hazır.

| Ön adım | Ne yapıldı |
|---|---|
| Ö1 Ayar dosyası (Adım 1) | `GrabThrowSettings` + `ScriptableObjects/Player/DefaultGrabThrow.asset`: 1,2 m, ön 90°, şarj 0,8 sn, 8-18 m/sn, 35°, sersem 1,2 sn, 8 basış, **2,5 sn otomatik bırakma (onayın bekleniyor; istemezsen 0 yap)** |
| Ö2 Hesaplar | `ThrowMath` (basılı tutma → güç → hız/yön), `GrabTargeting` (menzildeki adaylardan önde en yakını) |
| Ö3 Durum kuralları | `CharacterAction` + `CharacterActionState` (ağda saklanacak) + `GrabRules` (tut, fırlat, bırak, kurtul, in, sersem bitişi, otomatik bırakma) |

**Seçilen uç durum kuralları (öneri, oynayınca değişebilir):** tutulan/uçan/elenmiş tutulamaz; sersem olan tutulabilir;
birini tutan tutulursa elindekini bırakır. "Aynı anda karşılıklı tutma" ağ sırasıyla (host tick'i) çözülecek.

## 6. Adımlar
### Adım 1 — Dal ve ayar varlığı
`faz-03-tut-firlat`; `GrabThrowSettings.asset` (tutma mesafesi 1.2, şarj süresi 0.8, min/max hız, sersem 1.2 sn, kurtulma 8 basış).

### Adım 2 — `IGrabbable` ve tutulabilir kutu
- `GrabbableProp` (NetworkObject + NetworkRigidbody3D): tutulunca fizik kapatılır, bırakılınca açılır.
- **Test (Single mod):** Kutunun yanına git → E → kutu başının üstüne gelmeli → E bırak → önüne fırlatmalı.
- **Commit:** `özellik: nesne tutma ve fırlatma eklendi`

### Adım 3 — Güç doldurma
- Basılı tutarken karakterin altında dolan halka (yer tutucu görsel).
- **Test:** Kısa basış yakına, uzun basış uzağa fırlatır.
- **Commit:** `özellik: basılı tutarak fırlatma gücü doldurma eklendi`

### Adım 4 — Oyuncu tutma (ağ)
- **Test (MPPM 2 oyuncu):** P1, P2'ye yaklaşıp E → P2 her iki ekranda P1'in başının üstünde.
- **Commit:** `özellik: oyuncuların birbirini tutması eklendi`

### Adım 5 — Oyuncu fırlatma ve sersemleme
- **Test:** P1 P2'yi fırlatır → P2 yay çizer, yere düşünce 1.2 sn hareket edemez, başında yıldızlar döner (iki ekranda aynı).
- **Commit:** `özellik: oyuncu fırlatma ve sersemleme eklendi`

### Adım 6 — Kurtulma
- Tutulan oyuncu Move/Jump'a hızlı basınca kurtulma sayacı artar; dolunca kurtulur ve kısa itilir.
  Tutan, 2.5 sn sonra otomatik bırakır (sonsuz tutmayı önlemek için — senin onayınla).
- **Commit:** `özellik: tutulan oyuncunun kurtulma mekaniği eklendi`

### Adım 7 — Uç durumlar
- Aynı anda karşılıklı tutma, tutarken tutulma, havadayken tutma, tutulan oyuncunun bağlantısı koparsa,
  fırlatılan oyuncunun duvara çarpması (duvardan geçmemeli). Her biri için kısa test.
- **Commit:** `düzeltme: tut-fırlat uç durumları ele alındı`

### Adım 8 — Gecikme testi ve his ayarı
- 120 ms gecikmede: istemci tuttuğunda anında görsel tepki (tahmin), sonuç host'la aynı.
- **Sen:** 4 oyuncu MPPM ile 10 dk "kim kimi ringden atar" oyna; ayarları birlikte düzeltelim.
- **Commit:** `özellik: tut-fırlat ayarları oyun testine göre iyileştirildi`

### Adım 9 — Fazı kapat

## 7. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| İstemcide tutma "geri sarılıyor" | Tahmin edilen durum host'tan farklı | Tutma kararı yalnızca `FixedUpdateNetwork` içinde, `[Networked]` durumla |
| Tutulan oyuncu titriyor | İki ayrı hareket kaynağı | Tutulunca kendi hareketi tamamen kapatılır, konum tutanınkine bağlanır |
| Fırlatılan oyuncu duvardan geçiyor | Yüksek hız, ince collider | Sürekli çarpışma algılama ya da hareket öncesi SphereCast |
| Kendini tutuyor | Arama kendi collider'ını buluyor | Kendi Hitbox'ını hariç tut |
| Tutma mesafesi gecikmede kısa hissediyor | Lag compensation yok | `Runner.LagCompensation` + `HitboxRoot` |

## 8. "Bitti" tanımı
- [ ] Nesne ve oyuncu tut/fırlat/kurtul/sersemle 4 oyuncuda tutarlı.
- [ ] 120 ms gecikmede kabul edilebilir his.
- [ ] Tüm sayılar ScriptableObject'te.

## 9. Commit mesajı önerileri
Adımlarda yazılı. Son: `plan: faz 3 tamamlandı olarak işaretlendi`

## 10. Belirsizlikler
- Fırlatma fiziğinin uygulanışı Faz 2 Adım 9 kararına bağlı.
- Tutma/fırlatmanın aynı tuşta olması (vizyon: "tutarken tekrar bas") gamepad'de rahat mı → oyun testinde.
