# Faz 7 — Mini Oyun: Sıcak Bomba

> **Dal:** `faz-07-sicak-bomba` · **Etiket:** `v0.7-faz07` · **Tahmini süre:** 2-3 oturum
> **Bağımlılık:** Faz 4, Faz 3 · **Durum:** ⬜

---

## 1. Fazın amacı
Tut-fırlat sistemini bir **nesneyle** (bomba) oyunun merkezine koymak; "gizli zamanlayıcı" gibi
istemcilerden saklanması gereken bilgiyi doğru yönetmek.

## 2. Faz sonunda elde edilecek
- Küçük engelli arena.
- Tur başında rastgele bir oyuncunun elinde bomba; **10-20 sn** arası gizli süre sonra patlar, tutan elenir; yeni bombayla devam; son kalan 1.
- Aktarma: bombayı taşıyan **başka oyuncuya çarparak** veya **fırlatarak** verir.
- Hızlanan tik-tak sesi (yer tutucu) ve kırmızı yanıp sönme.
- `SicakBomba.asset` + çeviri; *(Öneri C)* Kolay bot (bomba bendeyse en yakına koş, değilse bombadan kaç).

## 3. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `fix-3d-physics-collisions` | Çarparak aktarma (temas algılama), fırlatılan bombanın yakalanması |
| `localize-unity-project` | Metinler |

## 4. İş bölümü
### 4.1 Claude Code
Arena (MCP), bomba prefab'ı (`IGrabbable` kullanır), kurallar, ses/yanıp sönme yer tutucuları, testler.
### 4.2 Sen
Oyun testi; tasarım kararları (aşağıda).

## 5. Tasarım soruları (fazın başında sorulacak)
1. Çarparak aktarmada "geri verme koruması" olsun mu? (Öneri: yeni alan kişi 0.5 sn geri veremez — ping-pong'u önler.)
2. Fırlatılan bomba yere düşerse: en yakın oyuncuya mı ışınlanır, yerden alınabilir mi? (Öneri: yerden kapılabilir, 3 sn kimse almazsa en yakına geçer.)
3. Bomba taşıyan biraz daha hızlı mı koşsun? (Öneri: +%10, kovalamayı kolaylaştırır.)

## 6. Teknik tasarım
- **Gizli süre:** Patlama tick'i yalnızca host'ta tutulur (`[Networked]` DEĞİL) → istemciler hile ile göremez.
  İstemcilere yalnızca "tehlike seviyesi" (0-3) `[Networked]` gönderilir; tik-tak hızı buna göre.
- Bomba `NetworkObject` + `NetworkRigidbody3D` (Faz 2 kararına göre), `GrabbableProp`'tan türer ama
  "elden bırakılamaz, sadece aktarılır" kuralı var.

## 7. Adımlar
### Adım 1 — Arena sahnesi. **Commit:** `özellik: Sıcak Bomba arenası eklendi`
### Adım 2 — Bomba nesnesi ve doğuş. **Test:** Tur başında rastgele birinin elinde, iki ekranda aynı kişide. **Commit:** `özellik: bomba nesnesi ve rastgele başlangıç eklendi`
### Adım 3 — Çarparak aktarma. **Test:** Taşıyan diğerine değince bomba geçer, 0.5 sn geri verilemez. **Commit:** `özellik: çarparak bomba aktarma eklendi`
### Adım 4 — Fırlatarak aktarma. **Test:** Fırlatılan bomba değdiği oyuncuya geçer. **Commit:** `özellik: fırlatarak bomba aktarma eklendi`
### Adım 5 — Gizli zamanlayıcı, patlama, elenme, yeni bomba. **Test:** 4 oyuncuda 3 patlama sonra son kalan 1.; sıralama doğru. **Commit:** `özellik: bomba zamanlayıcısı ve patlama ile eleme eklendi`
### Adım 6 — Ses ve yanıp sönme (yer tutucu). **Commit:** `ses: bomba tik-tak ve uyarı efektleri (yer tutucu)`
### Adım 7 — *(Öneri C)* Kolay bot. **Commit:** `özellik: Sıcak Bomba kolay bot davranışı eklendi`
### Adım 8 — Oyun testi, ayar, fazı kapat. **Sonra:** 3 mini oyun karışık 10 turluk tam maç testi.

## 8. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| Bomba iki kişide birden | Aktarma istemcide de yapılıyor | Aktarma kararı yalnızca host'ta |
| Patlama zamanı istemcide görülebiliyor | Süre `[Networked]` | Yalnızca host tutar; istemciye seviye gider |
| Bomba ping-pong yapıyor | Koruma yok | Aktarma bekleme süresi |
| Elenen oyuncu bombayla kalıyor | Elenmede bomba temizlenmiyor | Patlamada bomba yok edilir, sonra yeni bomba |

## 9. "Bitti" tanımı
- [ ] 4 oyuncuda bomba her ekranda aynı kişide, patlama aynı anda.
- [ ] 3 mini oyunlu 10 turluk maç baştan sona hatasız.

## 10. Commit mesajı önerileri
Adımlarda yazılı.
