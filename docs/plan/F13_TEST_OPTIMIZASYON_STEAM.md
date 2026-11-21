# Faz 13 — Test, Optimizasyon ve Steam'e Hazırlık

> **Dal:** `faz-13-test-steam` · **Etiket:** `v1.0-rc1` · **Tahmini süre:** 4-8 oturum
> **Bağımlılık:** Tüm fazlar · **Durum:** ⬜

---

## 1. Fazın amacı
Oyunu dışarıdan insanların oynayabileceği kalitede, kararlı ve performanslı hale getirmek; Steam'de
yayınlamak için teknik hazırlığı yapmak.

## 2. Faz sonunda elde edilecek
- Hata listesi (GitHub Issues) temiz; kritik hata yok.
- Hedef: orta seviye PC'de **60 FPS**, ağda 4 oyuncu, 150 ms gecikmede oynanabilir.
- Windows build profili (IL2CPP), sürüm numarası, simge, açılış ekranı.
- Kapalı test (arkadaş grubu) geri bildirimleri işlenmiş.
- Steamworks entegrasyonu (kararlaştırılan kapsamda): başlatma, arkadaş daveti (vizyon 14.6), Steam overlay.
- Steam mağaza sayfası için gerekenlerin listesi.

## 3. Kullanılacak skill'ler
| Skill | Ne için |
|---|---|
| `unity-cli` | Komut satırından build ve test |
| `unity-pipeline` *(onaylanırsa)* | Otomatik Play modu testleri, ekran görüntüleri |
| `optimize-audio`, `optimize-text-mesh-pro` | Bellek ve yükleme süresi |
| `unity-perf` (topluluk, **isteğe bağlı**) | Vizyon 12.2: kurulmadan önce içeriği incelenir ve onay alınır |

## 4. İş bölümü
### 4.1 Claude Code
Profil ölçümleri, darboğaz düzeltmeleri, otomatik testler, build betikleri, Steamworks entegrasyon kodu, hata ayıklama.
### 4.2 Sen
- **Steamworks hesabı ve Steam Direct ücreti (uygulama başına 100 USD)** — 💰 ücretli, senin kararın.
- Kapalı testi organize etmek, geri bildirim toplamak.
- Mağaza görselleri ve metinleri (Claude taslak yazabilir).
- **Mali müşavir görüşmesi** (vizyon 13 notu) — geliştirmeyi engellemez.

## 5. Adımlar
1. **Hata yakalama turu:** GitHub Issues'da etiketler (`hata`, `kritik`, `his`), 3 mini oyun × 2/3/4 oyuncu × bot zorlukları test matrisi. `plan: test matrisi eklendi`
2. **Performans ölçümü:** Profiler, Frame Debugger, Memory Profiler; çizim çağrısı, GC tahsisleri. `düzeltme: performans iyileştirmeleri`
3. **Ağ ölçümü:** Fusion network istatistikleri, tick rate ve bant genişliği; gerekirse tick 60 → 50/30. `düzeltme: ağ trafiği optimizasyonu`
4. **Build profili:** `File > Build Profiles > Windows` → IL2CPP, sürüm, simge. `kurulum: Windows build profili`
5. **Kapalı test** (build ZIP veya Steam Playtest). Geri bildirim → Issues.
6. **Steamworks kütüphanesi seçimi** (Steamworks.NET vs Facepunch.Steamworks — `docs/kararlar/`'a gerekçeli) ve entegrasyon. `özellik: Steamworks temel entegrasyonu`
7. **Steam ile davet / Photon kimlik bağlantısı** (kapsam vizyon 14.6 kararına göre).
8. **Sürüm adayı:** `v1.0-rc1` etiketi.

## 6. Sık hatalar ve çözümleri
| Belirti | Neden | Çözüm |
|---|---|---|
| Editörde çalışıyor, build'de çökme | IL2CPP'de kod ayıklandı (stripping) | `link.xml` ile koru, Managed Stripping Level düşür |
| Build'de çeviri yok | Addressables derlenmedi | Faz 10 tablosu |
| Build'de Photon bağlanmıyor | App ID asset'i build'e girmedi (gitignore'dan dolayı yeni klonda boş) | Build makinesinde App ID'yi gir; build öncesi kontrol betiği |
| `steam_api` başlatılamıyor | `steam_appid.txt` yok / Steam kapalı | Geliştirmede `steam_appid.txt` (gitignore'da), Steam açık |
| FPS dalgalı | GC tahsisleri (her karede `new`) | Profiler'da GC Alloc sütunu, nesne havuzu |

## 7. "Bitti" tanımı
- [ ] Kritik hata yok, test matrisi geçti.
- [ ] 60 FPS ve 150 ms gecikme hedefleri tutuyor.
- [ ] Steam build'i çalışıyor (kararlaştırılan kapsamda).
- [ ] `v1.0-rc1` etiketi atıldı.

## 8. Belirsizlikler
- Steam entegrasyonunun zamanı ve kapsamı (vizyon 14.6).
- Steam mikro ödeme yolu (vizyon 13) — `implement-in-app-purchases` skill'i Unity IAP odaklı; Steam için ayrı araştırma gerekir.
- Unity Personal'da açılış ekranı (splash) zorunluluğu — Unity 6'da kaldırıldığı biliniyor, build anında doğrulanacak.
