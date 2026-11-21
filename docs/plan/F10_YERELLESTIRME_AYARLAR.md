# Faz 10 — Yerelleştirme (TR/EN) ve Ayarlar Menüsü

> **Dal:** `faz-10-yerellestirme` · **Etiket:** `v0.10-faz10` · **Tahmini süre:** 2-3 oturum
> **Bağımlılık:** Faz 9 · **Durum:** ⬜
> ⚠️ **Öneri B** onaylanırsa altyapı Faz 0'da kurulmuş olur; bu faz "tamamlama + ayarlar"a dönüşür.

---

## 1. Fazın amacı
Tüm metinlerin Türkçe ve İngilizce çevirisinin tamamlanması, oyun içinde dil değiştirme ve
ses/grafik/kontrol ayarlarının kalıcı olarak kaydedilmesi. **Bu fazın sonunda MVP tamamdır.**

## 2. Faz sonunda elde edilecek
- Localization: `tr` ve `en` locale'leri; tablolar `UI`, `Minigames`, `Gameplay`. Eksik çeviri sıfır.
- İlk açılışta sistem diline göre otomatik seçim (Türkçe sistem → TR, diğerleri → EN).
- Ayarlar menüsü:
  - **Dil**
  - **Ses:** Genel, Müzik, Efekt kaydırıcıları (vizyon 11; mikser Faz 11'de bağlanır, kaydırıcılar burada)
  - **Grafik:** çözünürlük, tam ekran/pencere, V-Sync, kalite seviyesi
  - **Kontroller:** tuş atama (vizyon 6: "ayarlardan değiştirilebilir") — Input System **rebinding**, varsayılana dön
- Ayarların kalıcı kaydı (`PlayerPrefs` değil, `Application.persistentDataPath` altında JSON — neden: tuş atama verisi büyük ve okunabilir olsun).

## 3. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `localize-unity-project` | Locale, String Table, Smart String (ör. "{0}. sıra"), font değişimi |
| `create-ui` | Ayarlar ekranı, tuş atama satırları |
| `optimize-text-mesh-pro` | Dil başına font fallback |

## 4. İş bölümü
### 4.1 Claude Code
Tablo düzeni, tüm metinlerin taşınması, eksik anahtar raporu (kodda sabit metin araması), ayarlar ekranı, kayıt sistemi.
### 4.2 Sen
- **İngilizce çevirileri gözden geçirmek** (ya da Türkçe metinlerin tonunu onaylamak: "sevimli ama acımasız").
- Tuş atamayı deneyip kaydedildiğini kontrol etmek.

## 5. Adımlar
1. **Durum taraması:** tüm `TMP_Text`'lerde `LocalizeStringEvent` var mı, kodda sabit metin var mı (Claude arar). **Commit:** `düzeltme: yerelleştirilmemiş metinler tabloya taşındı`
2. **Tabloların tamamlanması** + Smart String'ler ("{player} elendi!", "{place}. sıra"). **Commit:** `özellik: TR/EN çeviri tabloları tamamlandı`
3. **Dil seçimi** (ana menü + ayarlar) + otomatik ilk seçim. **Test:** Dil değişince açık ekran anında değişir. **Commit:** `özellik: oyun içi dil seçimi`
4. **Ayar kayıt sistemi** (`SettingsService`, JSON). **Commit:** `özellik: ayarlar kayıt sistemi`
5. **Ses ve grafik ayarları.** **Commit:** `özellik: ses ve grafik ayarları`
6. **Tuş atama** (Input System `PerformInteractiveRebinding`, klavye ve gamepad ayrı). **Commit:** `özellik: tuş atama ayarları`
7. **MVP kontrolü:** iki dilde tam maç (1 insan + 3 bot, ve 4 insan MPPM). Fazı kapat, `v0.10-faz10` = **MVP**.

## 6. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| Dil değişince bazı metinler değişmiyor | Kodla atanmış metin | `LocalizedString` kullan, `StringChanged` olayını dinle |
| Build'de çeviriler boş | Addressables derlenmedi | Localization tabloları Addressables ile gelir; build öncesi `Addressables > Build` (ya da Build Profile ayarı) |
| Tuş ataması yeniden başlatınca kayboluyor | Kaydedilmedi | `SaveBindingOverridesAsJson` → dosyaya |
| Türkçe'de "i" → "I" büyük harf hatası | Kültür | Faz 9 tablosu |

## 7. "Bitti" tanımı
- [ ] TR ve EN'de tüm ekranlar eksiksiz; eksik anahtar raporu boş.
- [ ] Ayarlar oyun kapatılıp açılınca korunuyor.
- [ ] **MVP:** 3 mini oyun, online, botlu, iki dilli, menülerle tam maç.
