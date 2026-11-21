# CLAUDE.md — KAOS projesi çalışma talimatı

## Her oturumun başında
1. `OYUN_VIZYONU.md` dosyasını oku (ana vizyon; kararlar kesindir).
2. `docs/plan/00_YOL_HARITASI.md` dosyasını oku; hangi fazda olduğumuzu ve sıradaki adımı bul.
3. Aktif fazın plan dosyasını (`docs/plan/NN_*.md`) ve `docs/kararlar/` altındaki kayıtları oku.

## Proje sahibiyle iletişim
- Proje sahibinin Unity ve C# deneyimi çok az. **Her şey Türkçe ve adım adım** anlatılır.
- Editörde yapılacak her işlem menü yoluyla yazılır (ör. `Window > Package Manager > ...`).
- Her teknik karar için 1-2 cümlelik basit "neden" açıklaması verilir.
- Her adımda test yöntemi ve beklenen sonuç ("Play'e basınca şunu görmelisin") yazılır.
- Her adımın sonunda kısa özet + proje sahibinin yapması gereken bir şey varsa açıkça söylenir.
- Ücretli asset veya servis gerektiren adımlar önceden belirtilir ve onay alınır.

## Çelişki kuralı
`OYUN_VIZYONU.md` ile çelişen bir şey gerekiyorsa **önce proje sahibine sor**, onay almadan yapma.
Onaylanan değişiklikler `docs/kararlar/` altına tarihli bir kayıt olarak yazılır.

## Git ve commit kuralları (vizyon Bölüm 12.1)
- `main` her zaman çalışan sürümdür; çalışmayan kod `main`'e girmez.
- Her faz için dal: `faz-NN-kisa-ad` (ör. `faz-01-karakter-hareketi`). Faz bitip test edilince `main`'e birleştirilir ve etiket atılır (ör. `v0.1-faz01`).
- Her küçük, çalışan ve test edilmiş adım commitlenir.
- Commit mesajları Türkçe ve önekli: `kurulum:`, `özellik:`, `düzeltme:`, `plan:`, `görsel:`, `ses:`.
- Her oturum sonunda push yapılır.
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Build/` ve gizli anahtarlar (Photon App ID vb.) asla commitlenmez.

## Unity skill'leri
- Her fazda ilgili Unity skill'i kullanılır (vizyon Bölüm 12.2 ve faz planındaki "Skill'ler" başlığı).
  Skill'ler `unity@unity-agent-plugin` plugin'indeki `using-unity` dizininden okunur.
- **`setup-multiplayer-services` ve onun güncel karşılığı `build-multiplayer-game` kullanılmaz.**
  Ağ altyapımız **Photon Fusion 2**'dir; Unity'nin kendi ağ çözümü (Netcode/UGS) kurulmaz.
- Vivox, LevelPlay, 2D'ye özel ve UGS canlı servis (`build-live-game`) skill'leri bu projede kullanılmaz.
- İnternetten rastgele topluluk skill'i kurulmaz; gerekirse önce içerik incelenir ve onay alınır.

## MCP for Unity
- MCP for Unity (CoplayDev) Faz 0'da kurulur. Kurulduktan sonra editör işleri (sahne, nesne,
  bileşen, Play modu testi, konsol okuma) **mümkün olduğunca MCP ile** yapılır.
- Her MCP işleminden sonra ne yapıldığı ve editörde nereye bakılırsa görüleceği kısaca söylenir.
- MCP bağlantısı koparsa veya iş MCP ile yapılamazsa, adım editör tıklama yollarıyla anlatılır.

## Kod standartları
- C#, anlaşılır İngilizce isimler, kısa ve tek sorumluluklu sınıflar, önemli yerlerde Türkçe yorum.
- Kodun içine doğrudan Türkçe/İngilizce oyuncu metni yazılmaz; metinler çeviri tablosundan gelir.
- Proje dosyaları `Assets/_Project/` altında: Scripts, Prefabs, Scenes, ScriptableObjects, Art, Audio, UI, Localization.
