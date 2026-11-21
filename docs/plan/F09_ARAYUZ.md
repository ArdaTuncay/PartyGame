# Faz 9 — Arayüz: Menü, Lobi, Tanıtım, Sonuç, Skor, Final, İzleyici

> **Dal:** `faz-09-arayuz` · **Etiket:** `v0.9-faz09` · **Tahmini süre:** 4-5 oturum
> **Bağımlılık:** Faz 4 (ekranların mantığı) · **Durum:** ⬜

---

## 1. Fazın amacı
Faz 2 ve 4'teki geçici ekranları vizyon Bölüm 3'teki gerçek akışla değiştirmek; klavye-fare ve
gamepad'le eksiksiz kullanılabilir arayüz.

## 2. Faz sonunda elde edilecek
- Ana Menü (Oyna, Ayarlar, Dil, Çıkış) → Oda Kur / Katıl → Lobi (renk/kostüm yeri, tur sayısı, bot zorluğu, botla doldur, Hazır).
- Mini oyun tanıtımı (ad, kural, kontroller, ~5 sn) + 3-2-1.
- Tur sonucu (sıra + puan animasyonu), skor tablosu (animasyonlu sıralama değişimi).
- Final kürsüsü (1-2-3, konfeti, kutlama) + "Tekrar Oyna" / "Lobiye Dön".
- İzleyici modu: "Elendin — X. sıra", kamerayı ortak görünüm ↔ hayatta kalan oyuncular arasında değiştirme.
- Ekran geçiş efektleri, düğme sesleri (yer tutucu).

## 3. UI teknolojisi seçimi: **uGUI + TextMeshPro** (vizyon 12.2: "gerekçesiyle seçilir")
| | uGUI (önerilen) | UI Toolkit |
|---|---|---|
| Gamepad gezinme | Olgun (EventSystem + InputSystemUIInputModule) | Var, ama oyun içi örnekler daha az |
| Animasyon/esneme efektleri | Animator, DOTween benzeri kolay | USS geçişleri sınırlı |
| Dünya-uzayı UI (karakter üstü isim, şarj halkası) | Doğrudan | Sınırlı |
| Öğrenme kaynakları | Çok fazla | Daha az |
| MCP ile kurma | GameObject tabanlı → kolay | UXML/USS dosyaları → kod yazarak |
| Gelecek | Unity hâlâ destekliyor | Unity'nin uzun vadeli yönü |
→ Oyun içi, animasyonlu, gamepad'li bir parti oyunu ve yeni başlayan biri için **uGUI**. (`create-ui` skill'i "projenin kullandığına uy" der; Faz 2'den beri uGUI kullanıyoruz.)

## 4. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `create-ui` | Tüm ekranlar |
| `optimize-text-mesh-pro` | Font atlası, **Türkçe karakterler**, fallback fontlar |
| `localize-unity-project` | Tüm metinler tablodan |

## 5. İş bölümü
### 5.1 Claude Code
Ekran prefab'ları (MCP), `UIScreenManager`, gamepad gezinme, geçişler, izleyici kamera mantığı.
### 5.2 Sen
Ekranları gamepad'le dolaşıp takıldığın yeri söylemek; renk/yerleşim zevki; geçici logo/isim (oyun adı henüz yok).

## 6. Adımlar
1. **UI çatısı:** `UIScreenManager` (yığın: aç/kapat/geri), ortak düğme/panel prefab'ları, "Geri" = Esc / B. **Commit:** `özellik: arayüz ekran yöneticisi ve ortak bileşenler`
2. **Font ve Türkçe karakter:** yuvarlak, sevimli, açık lisanslı bir font (ör. Google Fonts'tan — lisans kontrol edilir), TMP Font Asset'te Türkçe karakter seti. **Test:** "ĞÜŞİÖÇ ğüşıöç" düzgün görünüyor. **Commit:** `görsel: Türkçe destekli arayüz fontu eklendi`
3. **Ana Menü + Oda Kur/Katıl** (Faz 2 geliştirici menüsünün yerine). **Commit:** `özellik: ana menü ve oda kur/katıl ekranları`
4. **Lobi:** oyuncu kartları (renk, isim, hazır), oda kodu kopyalama, sahip ayarları. **Commit:** `özellik: lobi ekranı`
5. **Tanıtım + geri sayım** (`MinigameDefinition`'dan beslenir). **Commit:** `özellik: mini oyun tanıtım ekranı`
6. **Tur sonucu + skor tablosu** animasyonları. **Commit:** `özellik: tur sonucu ve skor tablosu ekranları`
7. **Final kürsüsü** (ayrı küçük sahne, konfeti parçacıkları). **Commit:** `özellik: final kürsüsü ekranı`
8. **İzleyici modu.** **Test:** Elenince Sol/Sağ (veya LB/RB) ile canlı oyuncular arasında geçiş, Yukarı ile ortak görünüm. **Commit:** `özellik: izleyici modu`
9. **Oyun içi HUD:** oyuncu isimleri/renk işaretleri, şarj halkası, kalan süre. **Commit:** `özellik: oyun içi arayüz`
10. **Gamepad turu:** fare hiç kullanılmadan menüden finale kadar. Fazı kapat.

## 7. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| Gamepad'le hiçbir düğme seçilmiyor | İlk seçili nesne yok | Ekran açılınca `EventSystem.SetSelectedGameObject` |
| Türkçe harfler kare/boş | Font atlasında yok | Karakter setine ekle veya fallback font |
| "İ" ve "ı" büyük/küçük harf dönüşümü bozuk | Kültür bağımsız `ToUpper` | Metinleri tabloda doğru yaz; kodda `ToUpperInvariant` kullanma (Türkçe için `CultureInfo("tr-TR")`) |
| UI farklı çözünürlükte kayıyor | Canvas Scaler | `Scale With Screen Size`, 1920×1080, Match 0.5 |
| Eski Input Module uyarısı | StandaloneInputModule | `InputSystemUIInputModule` ile değiştir |

## 8. "Bitti" tanımı
- [ ] Menüden finale kadar tüm ekranlar, sadece gamepad ile ve sadece klavye-fare ile kullanılabiliyor.
- [ ] Hiçbir ekranda koda gömülü metin yok.
- [ ] İzleyici modu çalışıyor.
