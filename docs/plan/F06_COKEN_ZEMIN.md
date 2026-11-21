# Faz 6 — Mini Oyun: Çöken Zemin

> **Dal:** `faz-06-coken-zemin` · **Etiket:** `v0.6-faz06` · **Tahmini süre:** 2-3 oturum
> **Bağımlılık:** Faz 4 (Faz 5 önerilir) · **Durum:** ⬜

---

## 1. Fazın amacı
Çok sayıda ağ durumunu (yüzlerce karo) **verimli** senkronlamayı öğrenmek ve ikinci mini oyunu eklemek.

## 2. Faz sonunda elde edilecek
- 2 katlı (vizyon: "isteğe bağlı birden fazla kat") 12×12 karo zemin; üst kattan düşen alt kata iner, alttan düşen elenir.
- Basılan karo **titrer** ve **1 sn** sonra çöker; çöken karo geri gelmez.
- Sıralama: düşme sırası.
- `CokenZemin.asset` + çeviri anahtarları; *(Öneri C)* Kolay bot (çökmeyen karolara git, kenarda bekleme).

## 3. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `fix-3d-physics-collisions` | Karo üstüne basma algılama (raycast/overlap), düşen karonun collider'ı |
| `localize-unity-project` | Metinler |

## 4. İş bölümü
### 4.1 Claude Code
Karo ızgarasını script ile üretir (MCP ile elle 288 nesne yerleştirmek yerine), ağ durumu, test.
### 4.2 Sen
Oyun testi: 1 sn yeterli mi? Izgara çok mu büyük? 2. kat gerekli mi?

## 5. Teknik tasarım
- **Her karo ayrı NetworkObject DEĞİL.** Neden? 288 ağ nesnesi gereksiz yük. Bunun yerine tek bir
  `TileGridState` NetworkBehaviour'ında `[Networked, Capacity(288)] NetworkArray<byte>` (durum: 0 sağlam, 1 titriyor, 2 çöktü)
  + titreme başlangıç tick'leri. İstemci bu diziyi okuyup görseli günceller.
- Basma algılama host'ta: her tick canlı oyuncunun ayağının altındaki karo hesaplanır (ızgara matematiği, raycast gerekmez).
- Titreme ve düşme görseli yalnızca istemcide (animasyon), collider host'ta + istemcide durumdan.

## 6. Adımlar
### Adım 1 — Izgara üretici ve sahne
`Scenes/Minigames/CokenZemin.unity`, `TileGridBuilder` (editörde düğmeyle ızgara kurar). **Commit:** `özellik: Çöken Zemin sahnesi ve karo ızgarası eklendi`
### Adım 2 — Ağ durumu ve çökme
- **Test (MPPM 2):** Bir karoya bas → iki ekranda da titrer, 1 sn sonra düşer, aynı anda.
- **Commit:** `özellik: karo titreme ve çökme mantığı (ağda) eklendi`
### Adım 3 — Kat geçişi ve elenme
- **Test:** Üst kattan düşen alt katta devam eder; alttan düşen elenir, doğru sıra.
- **Commit:** `özellik: Çöken Zemin katlar ve elenme eklendi`
### Adım 4 — Tut-fırlat taktiği
- Rakibi titreyen karoya fırlatmak çalışıyor mu (vizyon: "ana taktik")? Fırlatılan oyuncu karoya **inince** basmış sayılır.
### Adım 5 — *(Öneri C)* Kolay bot. **Commit:** `özellik: Çöken Zemin kolay bot davranışı eklendi`
### Adım 6 — Oyun testi, ayar, fazı kapat

## 7. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| Karolar istemcide geç düşüyor | Görsel durum yalnızca tetikte güncelleniyor | `ChangeDetector`/Render'da diziyi oku |
| Bant genişliği yüksek | Her karo ayrı nesne | Tek `NetworkArray` |
| Oyuncu karo kenarında iki karoyu da çökertiyor/hiçbirini | Ayak noktası hesabı | Ayak merkezinin düştüğü tek karo |
| Düşen karo oyuncuyu itiyor | Fizik collider'ı açık kalmış | Çöken karonun collider'ını kapat, sadece görsel düşsün |

## 8. "Bitti" tanımı
- [ ] 4 oyuncuda karo durumları her ekranda aynı.
- [ ] Sıralama/puan doğru; çerçeve kodu değişmedi.

## 9. Commit mesajı önerileri
Adımlarda yazılı.

## 10. Belirsizlikler
- 2 kat MVP'de mi olsun? (Öneri: evet; ızgara üretici bunu ucuz yapıyor.)
