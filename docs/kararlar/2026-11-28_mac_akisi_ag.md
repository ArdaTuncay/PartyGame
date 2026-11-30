# Maç akışının ağ yapısı (F04 Adım 4-5) — 2026-11-28

**Kayıt:** Claude Code · Vizyonla çelişen bir şey yok (F04 planındaki teknik karar adımı).

| Konu | Karar | Neden |
|---|---|---|
| Karakterler sahneler arası | **Her sahnede yeniden doğar** (`PlayerSpawner`, sahne yüklenince). Sahnede `SpawnPoints` varsa onun noktaları kullanılır. | Her mini oyunun kendi doğma noktaları var; Fusion sahne yüklemesiyle en sade ve hatasız yol. Kalıcı karakter, sahneye özel bileşenler (ring, karo) eklendikçe sorun çıkarırdı. |
| Maç yöneticisi | `MatchManager` ağ nesnesi, oturum başında host doğurur, `Runner.MakeDontDestroyOnLoad` ile sahneler arası kalır. Ekranlar (`MatchFlowScreens`) onun alt nesnesi. | Durum, puan ve ekranlar sahne değişince kaybolmasın. |
| Kural mantığı | Host'ta mevcut saf C# `MatchFlow` + `LobbyState` çalışır; `MatchManager` sonuçları `[Networked]` alanlara yazar (durum, kalan süre, tur, mini oyun sırası, koltuk başına puan/sıra). | Puanı yalnızca host hesaplar (F04 sık hatalar); istemci aynı ekranları ağ alanlarından çizer. |
| Sahne yükleme | Tanıtım başlarken host mini oyun sahnesini yükler; Final'den "Lobiye Dön" ile merkez sahne (Sandbox). "Tekrar Oyna" lobi sahnesine uğramaz. | Tanıtım ekranı yükleme süresini örter. |
| Mini oyun sözleşmesi | `MinigameBase` (sahne ağ nesnesi): OnSetup / OnBegin / OnTick / Eliminate / BuildRanking / Finish. Varsayılan bitiş: son kalan kazanır (`EliminationTracker`) + tanımdaki süre. | Yeni mini oyun = sahne + `MinigameDefinition` + `MinigameBase`'ten türeyen sınıf. |
| Boş koltuklar | Lobi varsayılanıyla botla dolar (kimlik 1001+). Botların karakteri F08'de; şimdilik yalnızca sıralamada yer alırlar. | Tek kişilik testte de maç 2-4 oyuncuyla oynanabilsin. |
| Başlatma | Geçici "Maçı Başlat" düğmesi (yalnızca oda sahibi, lobideyken). Ağ lobisi (hazır olma, tur seçimi) F04 Adım 7. | |
