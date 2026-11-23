# Faz 4 — Mini Oyun Çerçevesi, Maç Durum Makinesi, Puanlama

> **Dal:** `faz-04-mini-oyun-cercevesi` · **Etiket:** `v0.4-faz04` · **Tahmini süre:** 3-4 oturum
> **Bağımlılık:** Faz 3 · **Durum:** ⬜
> Bu faz projenin **omurgası**dır: her yeni mini oyun buraya "takılır".

---

## 1. Fazın amacı
Vizyon Bölüm 3, 4 ve 12'deki maç akışını ağda çalışan tek bir durum makinesiyle kurmak; her mini oyunun
türediği ortak sözleşmeyi, ScriptableObject tanımlarını, sıralama ve puanlamayı hazırlamak.
Girdi soyutlaması ve "aptal bot" da burada (**Öneri C onaylandı, 2026-11-23**).

> **Kararlar (2026-11-23):** Maç sonu beraberlikte **final düellosu** oynanır (durum makinesine
> `Tiebreaker` durumu eklenir: eşit puanlı oyuncular kısa bir ek turda karşılaşır). Girdi soyutlaması
> oyuncu başına ayrı kurulur (MVP sonrası aynı ekranda yerel oyun gelecek). Host ayrılırsa maç biter.

## 2. Faz sonunda elde edilecek
- `MatchManager`: Lobi → Tanıtım (5 sn) → Geri sayım (3-2-1) → Oyun → Tur Sonucu → Skor → (tekrar) → Final.
- `MinigameBase` ortak sözleşmesi: **Hazırlık, Başlangıç, Oyuncu Eleme, Bitiş Koşulu, Sıralama Raporu**.
- `MinigameDefinition` ScriptableObject: kimlik, ad/açıklama/kontrol **çeviri anahtarları**, sahne, süre sınırı, min/max oyuncu, simge.
- Tekrarsız rastgele seçici ("torba": tüm mini oyunlar oynanmadan aynısı gelmez).
- Puanlama: 3/2/1/0, beraberlikte aynı sıra = aynı puan.
- Test için **"Boş Arena"** mini oyunu (5 sn sonra rastgele sıralama).
- Geçici, sade ekranlar (Faz 9'da güzelleşecek): tanıtım, sonuç, skor, final.
- `ICharacterInputSource`: insan ve bot aynı arayüzden `InputFrame` üretir; `DumbBot` rastgele dolaşır.

## 3. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `create-ui` | Geçici akış ekranları |
| `localize-unity-project` | Mini oyun adları/açıklamaları çeviri tablosunda |
| (Mimari işi; özel skill yok) | |

## 4. İş bölümü
### 4.1 Claude Code
Tüm scriptler, ScriptableObject varlıkları, sahneler, test sahnesi, birim testleri (puanlama ve torba için Unity Test Framework EditMode testleri).
### 4.2 Sen
- ~~Maç sonu beraberlik kuralı kararı~~ → **Karar: final düellosu** (2026-11-23).
- Akışı baştan sona izleyip süreleri değerlendirmek (5 sn tanıtım uzun mu kısa mı?).

## 5. Mimari
```
MatchManager (NetworkBehaviour, host yetkili)
 ├─ [Networked] MatchState State           (Lobby, Intro, Countdown, Playing, RoundResult, Scoreboard, Final)
 ├─ [Networked] TickTimer StateTimer
 ├─ [Networked] int RoundIndex, RoundCount (5/10/15)
 ├─ MinigameSelector (tekrarsız torba, host'ta tohumlu rastgele)
 ├─ ScoreBoard  ([Networked] puan dizisi, PlayerRef → puan)
 └─ aktif MinigameBase ◄── her mini oyun sahnesinde bir tane

MinigameBase (abstract NetworkBehaviour)
 ├─ OnSetup()          : harita/oyuncu yerleşimi
 ├─ OnBegin()          : geri sayım bitince
 ├─ Eliminate(player)  : eleme sırasını kaydeder (aynı tick = aynı sıra)
 ├─ CheckEndCondition(): bool
 └─ BuildRanking()     : List<(PlayerRef, place)>  → MatchManager'a rapor
```
- **Sahne yönetimi:** her mini oyun ayrı sahne; `Runner.LoadScene(SceneRef)` ile host yükler, herkes takip eder.
  Oyuncu karakterleri sahneler arası korunur (DontDestroyOnLoad'lu ağ nesneleri) ya da her sahnede yeniden doğar → adım 4'te karar.
- **Sıralama kuralı (vizyon 4):** "standart yarışma sıralaması" — iki kişi aynı anda 3. olursa ikisi de 3. (1 puan); 4. yoktur.
- **Kod içinde metin yok:** her ekran metni çeviri anahtarı.

## 6. Adımlar
### Adım 1 — Dal ve klasörler
`Scripts/Core/Match/`, `Scripts/Minigames/Common/`, `ScriptableObjects/Minigames/`.
### Adım 2 — Puanlama ve sıralama (saf C# + EditMode testleri)
- `RankingCalculator`, `PointsTable` (3,2,1,0).
- **Testler:** 4 oyuncu sıralı; 2 oyuncu (3,2); 3 oyuncu (3,2,1); iki kişi aynı anda 3.; herkes berabere.
- **Test yöntemi:** `Window > General > Test Runner` > `EditMode` > `Run All` → hepsi yeşil.
- **Commit:** `özellik: sıralama ve puanlama hesaplayıcı (testli) eklendi`
### Adım 3 — Tekrarsız seçici (testli)
- **Test:** 3 mini oyun, 10 tur → her 3 turda her biri bir kez; tur sınırında arka arkaya aynısı gelmez.
- **Commit:** `özellik: tekrarsız mini oyun seçici eklendi`
### Adım 4 — `MinigameDefinition` ve `MinigameBase`
- **Commit:** `özellik: mini oyun ortak sözleşmesi ve tanım varlığı eklendi`
### Adım 5 — `MatchManager` durum makinesi
- **Test:** MPPM 2 oyuncu, "Boş Arena" ile 5 tur → Console'da durum geçişleri iki pencerede aynı sırayla; puanlar eşit.
- **Commit:** `özellik: maç durum makinesi eklendi`
### Adım 6 — Geçici ekranlar
- Tanıtım (ad + kural + kontrol), 3-2-1, tur sonucu (sıra + kazanılan puan), skor tablosu, final (1-2-3).
- **Commit:** `özellik: maç akışı geçici ekranları eklendi`
### Adım 7 — Lobi ayarları
- Oda sahibi tur sayısını (5/10/15) seçer; herkes "Hazır" → başlar. (Kostüm seçimi Faz 12, bot doldurma Faz 8.)
- **Commit:** `özellik: lobide tur sayısı seçimi ve hazır olma eklendi`
### Adım 8 — *(Öneri C)* Girdi soyutlaması ve aptal bot
- Karakter, girdiyi `GetInput` (insan) **veya** host'taki `BotBrain`'den alır. **Neden?** Fusion'da `GetInput` yalnızca
  gerçek oyuncunun girdisini verir; botların girdisini host üretir. Aynı `InputFrame` → aynı kurallar → bot hile yapamaz (vizyon 9).
- **Test:** 1 insan + 3 aptal bot "Boş Arena" ile 5 tur tamamlanır.
- **Commit:** `özellik: girdi soyutlaması ve test botu eklendi`
### Adım 9 — Bağlantı kopması (ilk sürüm)
- Oyuncu ayrılırsa puanı korunur; *(Öneri C)* karakterini aptal bot devralır (gelişmiş hali Faz 8).
### Adım 10 — Fazı kapat

## 7. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| İstemcide ekran geçişi gecikiyor/atlıyor | Durum değişimi RPC ile yapılmış | Durum `[Networked]` değişken; istemci değişimi `ChangeDetector` ile algılar |
| Sahne yüklenince karakterler kayboluyor | Ağ nesneleri sahneyle yok oldu | Karakterleri kalıcı yap ya da her sahnede yeniden doğur (tek yöntem seç) |
| Puanlar istemcide farklı | İstemci de puan hesaplıyor | Puanı **yalnızca host** hesaplar, `[Networked]` ile dağıtır |
| Aynı mini oyun art arda | Torba tur sınırında sıfırlanırken | Yeni torbanın ilk elemanı öncekinin sonuncusuysa değiştir |

## 8. "Bitti" tanımı
- [ ] "Boş Arena" ile 5/10/15 tur maç ağda baştan sona çalışıyor.
- [ ] Puanlama testleri yeşil; beraberlik kuralı uygulanıyor.
- [ ] Yeni mini oyun eklemek = yeni sahne + yeni `MinigameDefinition` + `MinigameBase`'den türeyen bir sınıf (başka kod değişmez).

## 9. Commit mesajı önerileri
Adımlarda yazılı.

## 10. Belirsizlikler
- Maç sonu beraberlik kuralı (sana soruldu).
- Karakterlerin sahneler arası taşınma yöntemi (Adım 4'te teknik karar, `docs/kararlar/`).
