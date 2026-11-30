# CLAUDE.md — KAOS projesi çalışma talimatı

## Keşif kuralları (token tasarrufu, karar 2026-11-26)
- Kod yapısı, sembol, çağrı zinciri ve "bunu değiştirirsem ne etkilenir" soruları için ÖNCE kod grafiği MCP araçlarını
  (CodeGraph, `codegraph_explore`) kullan; grep/glob/Read yalnızca grafik yetmezse. (CodeGraph henüz kurulu değil; kurulunca geçerli.)
- Tanım ve referans bulmak için LSP aracını kullan (csharp-lsp kurulduysa).
- Dosyaları baştan sona okuma; ihtiyaç olan sembolü/satır aralığını oku. Büyük keşif gerekiyorsa Explore subagent'ı kullan.
- Plan ve vizyon dosyaları (`OYUN_VIZYONU.md`, `docs/plan/`, `docs/kararlar/`) her oturumda okunmaz; yalnızca o işin
  ilgili bölümü gerektiğinde (grep ile başlık bulup o aralığı) okunur.

## Durum takibi (MD yerine git)
- Yeni oturumda "neredeydik" için `git log --oneline -15`, `git status` ve `git diff --stat` yeterli; projeyi yeniden tarama.
- Sıradaki adımlar ve fazların durumu `docs/plan/DEVAM_PLANI.md`'dedir: oturum başında okunur, her iş biriminden sonra güncellenir.
- `GUNCEL_DURUM.md` ve `docs/plan/INDIRMESIZ_CALISMA.md` donduruldu: her oturumda okunmaz/güncellenmez, yalnızca bir faz
  bitince kısa bir not düşülür. Yarım kalan iş commit mesajında `WIP: ...` notuyla belirtilir.
- Her anlamlı iş biriminin sonunda açıklayıcı commit mesajı öner (ne yapıldı + yarım kalan); **commit/push öncesi proje sahibine sor.**
- Oturum sonunda proje sahibine kısa rapor: yapılan, kalan, onun yapması gereken.

## Proje sahibiyle iletişim
- Proje sahibinin Unity ve C# deneyimi çok az. **Her şey Türkçe ve adım adım** anlatılır.
- Editörde yapılacak her işlem menü yoluyla yazılır (ör. `Window > Package Manager > ...`).
- Her teknik karar için 1-2 cümlelik basit "neden" açıklaması verilir.
- Her adımda test yöntemi ve beklenen sonuç ("Play'e basınca şunu görmelisin") yazılır.
- Her adımın sonunda kısa özet + proje sahibinin yapması gereken bir şey varsa açıkça söylenir.
- Ücretli asset veya servis gerektiren adımlar önceden belirtilir ve onay alınır.

## İndirme kuralı (kesin)
- **Proje sahibinin açık onayı olmadan hiçbir şey indirilmez ve kurulmaz:** Unity editörü/yaması, araçlar
  (uv, Unity CLI vb.), Unity paketleri, SDK'lar (Photon), asset'ler, git paketleri.
- Onay istemeden önce ne indirileceği, yaklaşık boyutu ve neden gerektiği söylenir.
- Bir onay yalnızca o iş için geçerlidir; sonraki indirme için yeniden sorulur.
- Unity sürüm yükseltmesi bekleyen bir iştir (`docs/plan/HATIRLATMALAR.md`); kendiliğinden yapılmaz.

## Çelişki kuralı
`OYUN_VIZYONU.md` ile çelişen bir şey gerekiyorsa **önce proje sahibine sor**, onay almadan yapma.
Onaylanan değişiklikler `docs/kararlar/` altına tarihli bir kayıt olarak yazılır.

## Git ve commit kuralları (vizyon Bölüm 12.1)
- `main` her zaman çalışan sürümdür; çalışmayan kod `main`'e girmez.
- Her faz için dal: `faz-NN-kisa-ad` (ör. `faz-01-photon-fusion`). Faz bitip test edilince `main`'e birleştirilir ve etiket atılır (ör. `v0.1-faz01`).
- Her küçük, çalışan ve test edilmiş adım commitlenir (proje sahibine sorduktan sonra).
- Commit mesajları Türkçe ve önekli: `kurulum:`, `özellik:`, `düzeltme:`, `plan:`, `görsel:`, `ses:`.
- Push, proje sahibinin onayıyla yapılır.
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Build/` ve gizli anahtarlar (Photon App ID vb.) asla commitlenmez.

## Unity skill'leri
- Her fazda ilgili Unity skill'i kullanılır (vizyon Bölüm 12.2 ve faz planındaki "Skill'ler" başlığı).
  Skill'ler `unity@unity-agent-plugin` plugin'indeki `using-unity` dizininden okunur.
- **`setup-multiplayer-services` ve onun güncel karşılığı `build-multiplayer-game` kullanılmaz.**
  Ağ altyapımız **Photon Fusion 2**'dir; Unity'nin kendi ağ çözümü (Netcode/UGS) kurulmaz.
- Vivox, LevelPlay, 2D'ye özel ve UGS canlı servis (`build-live-game`) skill'leri bu projede kullanılmaz.
- Vizyonda olmayanlardan yalnızca `craft-game-floors` onaylandı (Faz 2 ve 11). `unity-pipeline` kullanılmaz,
  Unity Pipeline paketi kurulmaz (karar: `docs/kararlar/2026-11-23_faz0_oncesi_kararlar.md`).
- İnternetten rastgele topluluk skill'i kurulmaz; gerekirse önce içerik incelenir ve onay alınır.

## MCP for Unity
- MCP for Unity (CoplayDev) Faz 0'da kurulur. Kurulduktan sonra editör işleri (sahne, nesne,
  bileşen, Play modu testi, konsol okuma) **mümkün olduğunca MCP ile** yapılır.
- Her MCP işleminden sonra ne yapıldığı ve editörde nereye bakılırsa görüleceği kısaca söylenir.
- MCP bağlantısı koparsa veya iş MCP ile yapılamazsa, adım editör tıklama yollarıyla anlatılır.

## Kod standartları
- C#, anlaşılır İngilizce isimler, kısa ve tek sorumluluklu sınıflar, önemli yerlerde Türkçe yorum.
- Kodun içine doğrudan Türkçe/İngilizce oyuncu metni yazılmaz; metinler çeviri tablosundan gelir.
- Girdi oyuncu başına ayrı kurulur (ileride aynı ekranda yerel oyun gelecek); tek global girdiye bağlı kod yazılmaz.
- Proje dosyaları `Assets/_Project/` altında: Scripts, Prefabs, Scenes, ScriptableObjects, Art, Audio, UI, Localization.
