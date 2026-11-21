# Faz 8 — Botlar ve Zorluk Seviyeleri

> **Dal:** `faz-08-botlar` · **Etiket:** `v0.8-faz08` · **Tahmini süre:** 3-4 oturum
> **Bağımlılık:** Faz 5, 6, 7 · **Durum:** ⬜

---

## 1. Fazın amacı
Vizyon Bölüm 9: Kolay/Orta/Zor botlar, her mini oyunda ayrı davranış, insanlarla **aynı girdi arayüzü**.
Boş koltuklar botla dolar; bağlantısı kopan oyuncunun yerini aynı puanla bot alır.

## 2. Faz sonunda elde edilecek
- `BotBrain` altyapısı (host'ta çalışır) → `InputFrame` üretir (insanla aynı yol).
- `BotDifficulty` ScriptableObject'leri: tepki gecikmesi, nişan hatası, karar sıklığı, "hata yapma" olasılığı.
- Mini oyun başına bot davranışı: `RingBotBehaviour`, `TileBotBehaviour`, `BombBotBehaviour`.
- NavMesh ile yol bulma (engelli arenalar için).
- Lobide "boş koltukları botla doldur" + bot zorluğu seçimi (oda sahibi).
- Bağlantı kopunca bot devralma (puan korunur).

## 3. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `initialize-ai-navigation` | NavMesh Surface, Agent ayarları, dinamik engeller (çöken karolar!) |
| `unity-package-management` | `com.unity.ai.navigation` paketi |

## 4. İş bölümü
### 4.1 Claude Code
Paket, NavMesh kurulumu (MCP), bot kodu, otomatik bot-bot test maçları (4 bot, 20 tur, hata kaydı).
### 4.2 Sen
Her zorlukta 1'e 3 oynayıp: Kolay = rahat yenilir, Orta = dengeli, Zor = zorlar ama hile yapıyor hissi vermez.

## 5. Teknik tasarım
- **Bot NavMeshAgent'ı hareket ettirmez.** Agent yalnızca yol hesaplar (`NavMesh.CalculatePath`); bot bir sonraki köşeye
  doğru Move girdisi üretir. **Neden?** Hareket her zaman ağdaki karakter fiziğinden geçmeli; yoksa botlar farklı kurallarla oynar.
- Çöken Zemin'de NavMesh sürekli değişir → NavMesh yerine doğrudan karo dizisini okuyan basit ızgara arama (A*) daha ucuz olabilir; adım 5'te karar.
- Zorluk = aynı davranış, farklı parametre (tepki 0.6/0.3/0.12 sn, nişan sapması 30°/12°/4° gibi başlangıç değerleri).

## 6. Adımlar
1. **Paket + NavMesh** (İtiş Ringi ve Sıcak Bomba arenalarına `NavMeshSurface`). **Commit:** `kurulum: AI Navigation paketi ve NavMesh yüzeyleri eklendi`
2. **BotBrain altyapısı ve zorluk varlıkları** (Faz 4'teki aptal bot bunun üstüne taşınır). **Commit:** `özellik: bot beyni altyapısı ve zorluk seviyeleri eklendi`
3. **İtiş Ringi botu (Orta/Zor):** kenar farkındalığı, rakibi kenara itme, tutulunca kurtulma tuşlama. **Commit:** `özellik: İtiş Ringi botları zorluk seviyeleriyle`
4. **Sıcak Bomba botu:** bomba sendeyse en yakın/en kolay hedef, değilse taşıyandan uzaklaş, engelleri kullan. **Commit:** `özellik: Sıcak Bomba botları zorluk seviyeleriyle`
5. **Çöken Zemin botu:** güvenli karo seçimi, rakibi titreyen karoya fırlatma. **Commit:** `özellik: Çöken Zemin botları zorluk seviyeleriyle`
6. **Lobide bot doldurma + zorluk seçimi.** **Commit:** `özellik: lobide botla doldurma ve zorluk seçimi`
7. **Bağlantı kopunca devralma.** **Test:** MPPM'de P3 penceresini kapat → karakteri durmadan bota geçer, puanı aynı. **Commit:** `özellik: kopan oyuncunun yerini bot alıyor`
8. **Otomatik bot maçları:** 4 bot × 20 tur editör testi; takılma/sonsuz döngü yok. **Commit:** `özellik: otomatik bot test maçı aracı`
9. Fazı kapat.

## 7. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| Bot olduğu yerde titriyor | Hedefe çok yakın, yön sürekli değişiyor | Varış yarıçapı + karar sıklığı sınırı |
| Bot duvara sürtünüp duruyor | NavMesh yarıçapı karakterden küçük | Agent radius = kapsül yarıçapı + pay |
| Botlar istemcide farklı davranıyor | Bot kodu istemcide de çalışıyor | Bot yalnızca `runner.IsServer` iken |
| Zor bot "hile" gibi | Tepkisiz mükemmel nişan | Tepki gecikmesi + küçük rastgele hata her zorlukta olsun |

## 8. "Bitti" tanımı
- [ ] 1 insan + 3 bot ile her zorlukta 3 mini oyunlu maç tamamlanıyor.
- [ ] Botlar insanlarla aynı girdi yolunu kullanıyor.
- [ ] Kopma → bot devralma çalışıyor.

## 9. Belirsizlikler
- Host ayrılırsa botlar da gider (oda kapanır) → Faz 2'deki karara bağlı.
