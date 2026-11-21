# Faz 12 — Modüler Karakter ve Kozmetik Altyapısı

> **Dal:** `faz-12-moduler-karakter` · **Etiket:** `v0.12-faz12` · **Tahmini süre:** 3-5 oturum
> **Bağımlılık:** Faz 1, 9 (ve tema kararı) · **Durum:** ⬜

---

## 1. Fazın amacı
Vizyon Bölüm 10: gövde tabanı + slotlar (başlık, kıyafet, eldiven, ayakkabı, sırt aksesuarı) + değişen yüz ifadeleri.
Lobide kostüm seçimi, ağda herkesin aynı görünümü görmesi. İleride kozmetik satışının (Bölüm 13) temeli.

## 2. Faz sonunda elde edilecek
- `CosmeticItem` ScriptableObject (kimlik, slot, prefab/mesh, materyal, nadirlik, "kilitli mi") ve `CosmeticCatalog`.
- `CharacterAppearance` bileşeni: slotlara parça takar, renk uygular; **oynanışı etkilemez** (collider yok).
- Yüz ifadeleri: normal, mutlu, şaşkın, kızgın, sersem, elenmiş → oyun olaylarına bağlı (sersemleyince "sersem").
- Ağ: `[Networked]` slot kimlikleri dizisi + renk indeksi; geç katılan oyuncu da doğru görür.
- Lobide kostüm/renk seçim ekranı + önizleme.
- Kayıt: seçili kostümler yerel olarak kaydedilir.
- En az 1 gövde tabanı + slot başına 2-3 yer tutucu parça (tema kararı sonrası gerçek modeller).

## 3. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `create-ui` | Kostüm seçim ekranı |
| `implement-in-app-purchases` | **Bu fazda yalnızca okunur**; satış mimarisine uygunluk kontrolü (Steam için ayrı yol gerekebilir) |

## 4. İş bölümü
### 4.1 Claude Code
Veri yapıları, takma sistemi, ağ senkronu, seçim ekranı, ifade sistemi, model içe aktarma ayarları (MCP).
### 4.2 Sen
- **Karakter teması kararı** (vizyon 14.1) — bu fazdan önce şart.
- Model kaynağı: Asset Store (ücretli → onay) / kendi tasarımın / dış tasarımcı.
- **Kostüm kazanma yöntemi** (vizyon 14.5) — kilit sisteminin şeklini belirler.

## 5. Adımlar
1. **Model kuralları** `docs/kararlar/karakter_model_kurallari.md`: ölçek, pivot, iskelet (humanoid mi generic mi), slot bağlantı noktaları (kafa, sırt, eller, ayaklar), poligon bütçesi. `plan: karakter model kuralları eklendi`
2. **Veri yapıları** (`CosmeticItem`, `CosmeticCatalog`, `CharacterLoadout`). `özellik: kozmetik veri yapıları eklendi`
3. **Takma sistemi** (`CharacterAppearance`). `özellik: modüler karakter takma sistemi eklendi`
4. **Yüz ifadeleri** (doku değişimi veya ayrı yüz parçaları; olaylara bağlama). `özellik: karakter yüz ifadeleri eklendi`
5. **Ağ senkronu** + geç katılım testi. `özellik: kostümler ağda senkronlanıyor`
6. **Lobi kostüm ekranı** + yerel kayıt. `özellik: lobide kostüm ve renk seçimi`
7. **Kilit altyapısı** (satın alma/kazanma kararına göre boş arayüz: `IUnlockProvider`). `özellik: kozmetik kilit altyapısı`
8. Fazı kapat.

## 6. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| Parça yanlış yerde/boyutta | Pivot/ölçek farklı | Model kurallarındaki bağlantı noktaları ve ölçek |
| Geç katılan oyuncu varsayılan görünüm görüyor | Görünüm yalnızca değişimde uygulanıyor | `Spawned()` içinde de mevcut ağ durumunu uygula |
| Kostüm takınca karakter takılıyor | Parçada collider var | Kozmetik prefab'larda collider yasak (doğrulama scripti) |
| Bellek artıyor | Her parça ayrı materyal | Ortak atlas/materyal, `MaterialPropertyBlock` ile renk |

## 7. "Bitti" tanımı
- [ ] Lobide seçilen kostüm 4 oyuncuda aynı görünüyor, geç katılımda da.
- [ ] Görünüm değişince oynanış kodu değişmedi.
- [ ] Yeni kostüm eklemek = yeni `CosmeticItem` varlığı (kod değişmez).
