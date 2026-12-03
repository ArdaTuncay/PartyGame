# İndirilecekler listesi (kota açılınca) — 2026-12-03

Karar: **yalnızca ücretsiz paketler** (proje sahibi, 2026-12-03). Hepsi CC0 ya da ücretsiz ticari kullanım.
Bu siteler otomatik indirmeye izin vermediği için indirmeyi **proje sahibi elle** yapar; Claude dosyaları inceler, gereken
parçaları projeye alır, lisansı Emeği Geçenler'e yazar. Boyutlar yaklaşıktır.

**Genel kural:** her zip'i proje klasörünün **dışına**, ayrı bir klasöre çıkar (ör. `Masaüstü\indirilenler\<paket-adı>`),
sonra klasör yollarını Claude'a yaz. Projeye doğrudan kopyalama.

## A. Görsel cila için (öncelik sırasıyla)

| # | Paket | Boyut | Lisans | Ne için | Nereden / nasıl |
|---|---|---|---|---|---|
| 1 | ✅ **Kenney Particle Pack** (2026-12-03 alındı; 8 doku `Resources/Vfx`, `a116281`) | ~3 MB | CC0 | Toz, yıldız, kıvılcım, patlama, konfeti efektleri | kenney.nl/assets/particle-pack → **Download** → bağış ekranında "Continue without donating" |
| 2 | ✅ **KayKit Character Animations** (2026-12-03 indirildi; projede 4 dosyası zaten vardı. Yeni: Special (Taunt), CombatMelee (Spin, yumruk/tekme), CombatRanged, Tools. 2026-12-04: Special + CombatMelee projeye alındı → 4 yeni emote) | ~20-40 MB | CC0 | Yeni sevinç / emote / düşme hareketleri (mevcut karakterlerle uyumlu) | kaylousberg.itch.io/kaykit-character-animations → **Download Now** → fiyat **0** → "No thanks, just take me to the downloads" → Unity/FBX zip'i |
| 3 | **Kenney UI Pack** | ~5 MB | CC0 | Çizilmiş düğme/panel/kaydırıcı dokuları (kodla çizilenlerin yerine daha detaylı kaplama) | kenney.nl/assets/ui-pack → Download |
| 4 | **Kenney Interface Sounds** | ~3 MB | CC0 | Menü tıklama, açılma, onay sesleri (eksik olanlar) | kenney.nl/assets/interface-sounds → Download |
| 5 | **KayKit paketleri (ücretsiz olanlar)** | her biri ~10-50 MB | CC0 | Arena dekorları (aynı çizim tarzı) | kaylousberg.itch.io → ücretsiz olan "Mini-Game Variety", "Holiday"/"Halloween" gibi paketler; hangisi alınacağına birlikte bakılır |
| 6 | **Low-Poly Cartoon Mini Pack** (Unity Asset Store, ücretsiz) | ~10-30 MB | Asset Store EULA | Ağaç, kaya, çit gibi sahne süsleri | Tarayıcıda assetstore.unity.com/packages/3d/environments/landscapes/low-poly-cartoon-mini-pack-free-227405 → **Add to My Assets** → Unity'de `Window > Package Manager > My Assets` → indir → **İçe aktarmadan önce Claude'a söyle** |

## B. İsteğe bağlı / büyük

| Paket | Boyut | Not |
|---|---|---|
| **Sonniss GDC 2026 Game Audio Bundle** | **~7,5 GB** | Profesyonel ses efektleri, ücretsiz ve telifsiz. Çok büyük: yalnızca kota bolsa. sonniss.com → GDC bundle. Lisansta "yapay zekâ eğitimi yasak" maddesi var, oyunda kullanmak serbest. |

## C. Satış öncesi (ayrı karar gerektirir)

| Paket | Boyut | Not |
|---|---|---|
| **Steamworks.NET** | ~5 MB | Steam bağlantısı (F20.1). Steamworks hesabı açılınca (100 USD, proje sahibi). |
| **Unity sürüm yamaları** | ~3-5 GB | `docs/plan/HATIRLATMALAR.md`; Unity Hub üzerinden, ayrıca onay. |

## İndirildikten sonra Claude'un yapacakları
1. Zip içeriğini inceler, lisans dosyasını okur.
2. Yalnızca kullanılacak dosyaları `Assets/_Project/Art/ThirdParty/<Paket>/` altına alır (proje şişmesin).
3. Emeği Geçenler (`Resources/Credits.txt`) satırını ekler, testi günceller.
4. Efekt/ses/arayüz bağlantılarını kurar, oyunda dener, ekran görüntüsüyle gösterir.
