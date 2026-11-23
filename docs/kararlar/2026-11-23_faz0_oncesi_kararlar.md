# 2026-11-23 — Faz 0 öncesi kararlar

> Proje sahibi bu kararları 2026-11-23'te verdi. Soruların ayrıntısı: `docs/plan/00_YOL_HARITASI.md` Bölüm 3 ve 7.

## 1. Faz sırası (yol haritası Bölüm 3)

| Öneri | Karar | Sonuç |
|---|---|---|
| **A** — Faz 1 ↔ Faz 2 | ✅ Onaylandı | Yeni **Faz 1 = Photon Fusion 2 + ağda kapsül hareketi + geliştirici oda menüsü**. Yeni **Faz 2 = karakter hissi (zıplama, kaygan fizik, kamera), ağ üzerinde**. Plan dosyaları `F01_PHOTON_FUSION.md` ve `F02_KARAKTER_HISSI.md` olarak yer değiştirdi. |
| **B** — Yerelleştirme Faz 0'da | ✅ Onaylandı | Localization paketi + TR/EN `UI` tablosu Faz 0'da kurulur. Her faz kendi metnini tabloya ekler. Faz 10 = eksik çeviriler + dil seçimi + ayarlar. |
| **C** — Test botu Faz 4'te | ✅ Onaylandı | Faz 4'te `ICharacterInputSource` + rastgele dolaşan basit bot (`DumbBot`). Faz 5-7'de her mini oyuna Kolay bot davranışı. Faz 8 = Orta/Zor + NavMesh. |
| **D** — Geliştirici menüsü | ℹ️ Bilgi | Yeni Faz 1'de (eski Faz 2 planında zaten vardı). |

## 2. Teknik kararlar

| Konu | Karar | Neden / not |
|---|---|---|
| Unity sürümü | **Kurulu 6000.3.8f1 kalır.** | Yükseltme ileride yapılacak; hatırlatma `docs/plan/HATIRLATMALAR.md` içinde. |
| İndirme kuralı | **Proje sahibinin açık onayı olmadan hiçbir şey indirilmez ve kurulmaz.** | Editör, araç, paket, SDK, asset fark etmez. `CLAUDE.md`'ye kural olarak yazıldı. |
| Host ayrılırsa | **Maç biter**, herkes "Host ayrıldı" mesajıyla ana menüye döner. | Host göçü (host migration) MVP'de yok; karmaşık ve riskli. |
| Ek skill: `craft-game-floors` | ✅ Kullanılacak | Oyun hissi kontrol listesi: Faz 2 (his) ve Faz 11 (cila). |
| Ek skill: `unity-pipeline` | ❌ Kullanılmayacak | Sonuç: Unity Pipeline paketi kurulmaz. Paketler `Packages/manifest.json` üzerinden eklenir, editör işleri MCP ile yapılır. MCP kurulamazsa yedek plan doğrudan elle anlatımdır (F00 Bölüm 7'deki "B planı" iptal). |
| Referans görseller | ✅ `docs/referans/` altına kopyalandı | Asıl dosyalar üst klasördeki `Screenshots/` içinde duruyor. |

## 3. Vizyon Bölüm 14'teki açık sorular

| Soru | Karar | Etkilediği faz |
|---|---|---|
| 14.3 Maç sonu beraberlik | **Final düellosu**: eşit puanlı oyuncular kısa bir ek turda karşılaşır. | Faz 4 (durum makinesine `Tiebreaker` durumu), Faz 9 (ekran) |
| 14.4 Aynı ekranda yerel oyun | **MVP'den sonra gelecek.** Girdi sistemi baştan buna hazır kurulur: oyuncu başına ayrı girdi (`PlayerInput` / cihaz eşleme), tek bir global girdiye bağlı kod yazılmaz. | Faz 1 (ağ girdisi), Faz 2, Faz 4 (girdi soyutlaması), Faz 9 (lobi) |
| 14.6 Steam entegrasyonu | **Faz 13'te kalır.** MVP'de oda kodu ile giriş. Oda sistemi, ileride Steam davetinin aynı oda kodunu taşıyabileceği şekilde tasarlanır. | Faz 1, Faz 13 |
| 14.1 Karakter teması, 14.2 oyunun adı | Ertelendi; Faz 12'den önce karar verilecek. | Faz 11-12 |

## 4. Faz 0'a etkisi

- Proje, Unity CLI kurulmadan, kurulu editörün kendi şablonu (`com.unity.template.urp-blank` 17.0.14) ile
  `Unity.exe -createProject ... -cloneFromTemplate ...` komutuyla oluşturulur. Unity CLI kurulumu (eski Adım 2) gerekmedikçe yapılmaz.
- Localization (eski Adım 13) artık zorunlu.
- Pipeline paketi (eski Adım 7) kurulmaz.
