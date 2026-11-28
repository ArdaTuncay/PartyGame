# Hatırlatmalar (yapılacaklar listesi)

> Şimdi yapılmayan ama unutulmaması gereken işler. Her oturum başında göz at.
> **Kural:** Buradaki hiçbir indirme/kurulum proje sahibinin onayı olmadan yapılmaz.

| # | Ne | Ne zaman | Durum | Not |
|---|---|---|---|---|
| 1 | **Unity'yi 6000.3 serisinin en güncel yamasına yükselt** (şu an 6000.3.8f1) | Bir fazın sonunda, `main` temizken. Önerilen: Faz 2'ye (karakter hissi) başlamadan önce, ya da bir hata eski yamadan kaynaklanıyorsa hemen | ⬜ Yapılacak | Önce proje sahibine sor (yaklaşık 10-15 GB indirme). Adımlar: Unity Hub > `Installs` > `Install Editor` > 6000.3'ün son yaması + `Windows Build Support` → projeyi Hub'dan yeni sürümle aç → Console temiz mi kontrol → `kurulum: Unity 6000.3.x yamasına yükseltildi` commit'i. Photon Fusion'ın o yamayı desteklediğini kontrol et. 6.4+ değil, 6.3 serisinde kal. **2026-11-23:** Unity Hub "Upgrade recommended" güvenlik uyarısı gösterdi (açık kaynak araçlarda yeni açıklar, yamalı sürüm öneriliyor) → öncelik arttı; yayın build'inden (Faz 13) önce mutlaka yapılmalı. |
| 2 | Karakter teması (vizyon 14.1) ve oyunun adı (14.2) kararı | Faz 12'den önce | ⬜ | `KAOS` şimdilik geçici ad. |
| 3 | Aynı ekranda yerel oyun modu (vizyon 14.4) | MVP'den (Faz 10) sonra | ⬜ | Girdi sistemi Faz 1'den itibaren buna hazır kuruluyor. |
| 4 | Host göçü (host ayrılınca maçın devam etmesi) | MVP'den sonra, istenirse | ⬜ | MVP'de host ayrılınca maç biter. |
| 6 | **Türkçe karakterli sabit (static) font atlası**: şu an `LiberationSans SDF - Fallback` dinamik; ekranda yeni karakter görüldükçe kendini (ve dosyasını) güncelliyor | Faz 9/10 (arayüz, yerelleştirme) | ✅ 2026-11-28: Nunito Bold SDF sabit atlas (`Art/Fonts/Nunito/`), TMP varsayılanı. **Yeni karakterli metin eklenirse** atlas yeniden üretilmeli (yoksa o harf yedek LiberationSans'tan gelir). | Zararsız ama git'te ara sıra "değişti" görünür; o zaman commit'lenebilir. Faz 9/10'da TR + EN karakter setiyle sabit atlas üretilip ana fonta eklenir (`optimize-text-mesh-pro` skill'i). Dinamik veri build'de temizleniyor (`Clear Dynamic Data On Build` açık). |
| 5 | `PC_RPAsset`'in **Volume Profile** alanı silinmiş `SampleSceneProfile`'ı gösteriyor (kırık bağlantı; `Mobile_RPAsset`'te Unity temizledi) | Faz 11 (post-processing) | ⬜ | Zararsız: proje varsayılanı `DefaultVolumeProfile` geçerli. Faz 11'de yeni efekt profili atanırken bu alan da düzeltilir. Yer: `Assets/Settings/PC_RPAsset.asset` > Inspector > `Volumes > Volume Profile`. |
