# Faz 11 — Görsel Cila, Oyun Hissi ve Ses

> **Dal:** `faz-11-cila` · **Etiket:** `v0.11-faz11` · **Tahmini süre:** 5-8 oturum (en esnek faz)
> **Bağımlılık:** Faz 5-9 · **Durum:** ⬜

---

## 1. Fazın amacı
Vizyon Bölüm 10-11: "Chibi, yumuşak vinil oyuncak, pastel ve doygun" görünüm; "oyun hissi" efektleri;
yer tutucu sesler yerine gerçek sesler. **Oynanış kodu değişmez** (görsel katman ayrı).

## 2. Faz sonunda elde edilecek
- **Toon görünüm:** URP Shader Graph ile basamaklı (ramp) ışık + yumuşak rim ışığı; vinil parlaklığı.
- **Kenar çizgisi (outline):** URP Render Graph renderer feature (ters hull veya derinlik/normal tabanlı).
- **Post-processing:** Bloom, Color Adjustments, Tonemapping, hafif Vignette (Volume profili).
- **Oyun hissi:** ekran sarsıntısı (Cinemachine Impulse), vuruşta kısa donma (hit-stop), squash & stretch,
  parçacıklar (toz, yıldız, patlama, konfeti), önemli anlarda ağır çekim.
- **Ses:** Audio Mixer (Master/Music/SFX), Faz 10 kaydırıcılarına bağlı; karakter sesleri, menü sesleri, müzik.
- Yer tutucu haritaların yerine dekore edilmiş haritalar (Asset Store paketleri → **satın alma onayına tabi**).

## 3. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `urp-postprocessing` | Volume, Bloom, renk düzenleme |
| `validate-urp-render-graph-renderer-feature` | Outline renderer feature'ının doğruluğu |
| `shader-graph-create-custom-node` | Toon ışık için özel düğüm gerekirse |
| `route-audio-to-mixer-groups` | Ses kaynaklarını mikser gruplarına yönlendirme |
| `optimize-audio` | Ses dosyası ayarları (sıkıştırma, mono, yükleme tipi) |
| `craft-game-floors` *(onaylanırsa)* | Görsel/his/ses kontrol listesi ve "bitti kapısı" |
| `migrate-birp-to-urp` | Built-in shader'lı satın alınan paketleri URP'ye çevirmek |

## 4. İş bölümü
### 4.1 Claude Code
Shader Graph'lar, renderer feature, Volume profili, efekt sistemleri (MCP ile sahnelere yerleştirme), ses altyapısı.
### 4.2 Sen
- **Görsel zevk kararları** (renk paleti, outline kalınlığı, efekt dozu).
- **Ücretli asset'ler:** Claude önerir, fiyatı yazar; **satın alma kararı ve işlemi senin**.
- Ses kaynakları: ücretsiz/lisanslı kütüphaneler (lisanslar kontrol edilir) ya da satın alma.

## 5. Önemli teknik uyarı — ağda "ağır çekim"
`Time.timeScale` değiştirmek Fusion'ın ağ simülasyonunu bozar. **Ağır çekim yalnızca görsel olur:** simülasyon
kısa bir "dondurma" durumuna geçer (host tüm oyunculara aynı anda bildirir), istemciler bu sırada kamerayı
yaklaştırıp animasyonu/efektleri yavaş oynatır. Vuruşta donma (hit-stop) da yalnızca görsel katmandadır.

## 6. Adımlar (her biri ayrı commit)
1. **Sanat yönü belgesi** `docs/kararlar/sanat_yonu.md`: palet (pastel + doygun), ışık, malzeme, referans notları (telif: kopyalama yok). `plan: sanat yönü belgesi eklendi`
2. **Toon shader** (karakter + çevre varyantı). `görsel: toon shader eklendi`
3. **Outline renderer feature** + doğrulama skill'i. `görsel: kenar çizgisi efekti eklendi`
4. **Post-processing Volume'ları** (sahne başına profil). `görsel: post-processing ayarları eklendi`
5. **Kamera sarsıntısı, hit-stop, squash & stretch** (`FeedbackPlayer` bileşeni, olay tabanlı). `görsel: oyun hissi efektleri eklendi`
6. **Parçacıklar** (toz, yıldız, patlama, konfeti, karo çatlama). `görsel: parçacık efektleri eklendi`
7. **Ağır çekim anları** (son eleme, bomba patlaması). `özellik: önemli anlarda görsel ağır çekim`
8. **Audio Mixer + kaydırıcı bağlama**. `ses: ses mikseri ve ayar bağlantısı eklendi`
9. **Sesler ve müzik** yerleştirme + `optimize-audio`. `ses: karakter, menü ve mini oyun sesleri eklendi`
10. **Harita görselleri** (yer tutucuların değişimi). `görsel: mini oyun haritaları dekore edildi`
11. **Performans kontrolü:** hedef 60 FPS (orta seviye PC) korunuyor mu (`Window > Analysis > Profiler`). Fazı kapat.

## 7. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| Post-processing görünmüyor | Kamerada `Post Processing` kapalı | Camera > Rendering > Post Processing ✓ |
| Outline yalnızca editörde görünüyor | Renderer feature yanlış URP asset'te | Tüm kalite seviyelerinin URP asset'ine ekle |
| Satın alınan paket pembe | Built-in shader | `migrate-birp-to-urp` |
| Ses ayarı çalışmıyor | Mikser parametresi "exposed" değil | Parametreyi expose et, desibel dönüşümü (log) uygula |
| Ağda efektler farklı zamanda | Efekt yerel olaya bağlı | Efektleri ağ durumu değişimine bağla |

## 8. "Bitti" tanımı
- [ ] Görünüm vizyon tarzına yakın (senin onayın).
- [ ] Ses seviyeleri ayrı ayrı çalışıyor.
- [ ] 60 FPS hedefi korunuyor; oynanış kodu değişmedi.
