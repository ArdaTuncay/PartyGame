# Faz 5 — İlk Mini Oyun: İtiş Ringi

> **Dal:** `faz-05-itis-ringi` · **Etiket:** `v0.5-faz05` · **Tahmini süre:** 2-3 oturum
> **Bağımlılık:** Faz 4 · **Durum:** ⬜

---

## 1. Fazın amacı
Çerçevenin ilk gerçek kullanıcısı. En basit kuralı olan mini oyun olduğu için ilk sırada:
çerçevedeki eksikleri ucuza bulur.

## 2. Faz sonunda elde edilecek
- Yuvarlak platform (çap 16 m), 20 sn sonra başlayıp kenarlardan halka halka küçülen (en küçük 5 m).
- Düşen oyuncu (Y < -5) elenir, düşme sırası = sıralama.
- Süre sınırı (ör. 90 sn): bitince kalanlar ortak 1. (ya da sana sorulacak alternatif).
- `ItisRingi.asset` (MinigameDefinition), çeviri anahtarları (`minigame.ring.name`, `.desc`, `.controls`).
- *(Öneri C)* Kolay bot: merkeze yakın kal, yakındaki rakibi tut ve kenara doğru fırlat.

## 3. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `fix-3d-physics-collisions` | Halka çöküşünde collider güncellemesi, düşme algılama tetikleyicisi |
| `localize-unity-project` | Mini oyun metinleri |

## 4. İş bölümü
### 4.1 Claude Code (MCP ağırlıklı)
Sahneyi MCP ile kurar (platform halkaları, doğma noktaları, ölüm bölgesi, kamera Target Group), scriptleri yazar, 4 oyunculu testleri çalıştırır.
### 4.2 Sen
Oynayıp: küçülme hızı, platform boyutu, süre. "Eğlenceli mi?" sorusunun cevabı.

## 5. Adımlar
### Adım 1 — Sahne
- `Scenes/Minigames/ItisRingi.unity`; platform 4 eşmerkezli halka mesh'inden (yer tutucu: ince silindirler).
- **Neden halkalar?** Küçülmeyi tek mesh'i ölçeklemek yerine halka halka düşürmek hem ağda basit (tek `[Networked] int` aşama), hem görsel olarak net.
- **Kamera:** `GameObject > Cinemachine > Target Group Camera`; hedefler = canlı oyuncular; açı 55° (vizyon 5).
- **Test (MCP Play):** Sahne açılınca 4 doğma noktasında oyuncular, kamera hepsini kapsıyor.
- **Commit:** `özellik: İtiş Ringi sahnesi eklendi`
### Adım 2 — Kurallar (`ItisRingiMinigame : MinigameBase`)
- `[Networked] int ShrinkStage`, `TickTimer NextShrink`; dış halka önce 1.5 sn titrer (uyarı) sonra düşer.
- Ölüm bölgesi tetikleyicisi → `Eliminate(player)`.
- Bitiş: ≤1 canlı oyuncu ya da süre doldu.
- **Test:** 2 oyuncuda biri düşünce diğeri 1., düşen 2. — sonuç ekranında doğru puanlar (3, 2).
- **Commit:** `özellik: İtiş Ringi kuralları ve küçülen platform eklendi`
### Adım 3 — Elenme ve izleyici (temel)
- Elenen karakter komik şekilde uçup kaybolur (yer tutucu: dönerek küçülme), kamera hedef grubundan çıkar.
  "Elendin — X. sıra" metni (çeviri anahtarı). Tam izleyici modu Faz 9'da.
- **Commit:** `özellik: İtiş Ringi elenme akışı eklendi`
### Adım 4 — *(Öneri C)* Kolay bot
- **Test:** 1 insan + 3 Kolay bot → botlar düşmemeye çalışıyor, ara sıra seni tutup atıyor.
- **Commit:** `özellik: İtiş Ringi kolay bot davranışı eklendi`
### Adım 5 — Oyun testi ve ayar
- **Sen + Claude:** 5 tur oyna, sayıları ayarla. **Commit:** `özellik: İtiş Ringi denge ayarları`
### Adım 6 — Fazı kapat

## 6. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| Düşen oyuncu elenmiyor | Ölüm bölgesi tetikleyici değil / katman | Collider `Is Trigger`, Layer Collision Matrix'te Player ile çakışıyor mu |
| Halka düşerken üzerindeki oyuncu havada kalıyor | Collider kapatılmadı | Halkanın collider'ını düşme anında kapat |
| İstemcide halka farklı zamanda düşüyor | Yerel zamanlayıcı | `TickTimer` + `[Networked]` aşama |
| İki kişi aynı anda düşünce sıra yanlış | Farklı tick'lerde kayıt | Aynı tick'te düşenler aynı sırada (Faz 4 kuralı) |

## 7. "Bitti" tanımı
- [ ] 2, 3 ve 4 oyunculu ağ testinde doğru sıralama ve puan.
- [ ] Mini oyun, çerçeveye **yalnızca** yeni sahne + tanım + sınıf eklenerek bağlandı.
- [ ] Sen "eğlenceli" dedin (ya da yapılacaklar listesi çıktı).

## 8. Commit mesajı önerileri
Adımlarda yazılı.

## 9. Belirsizlikler
- Süre dolunca kalanlar ortak 1. mi, yoksa platformun en dar hali sonsuza kadar mı? (Öneri: ortak 1.)
