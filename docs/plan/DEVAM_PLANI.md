# Devam planı (2026-11-27)

## ⏭️ YENİ OTURUMDA BURADAN BAŞLA (ara verildi: 2026-12-04 gece)

**İLK İŞ (2026-12-05, proje sahibi: "yarın yapacağız") — bot hata ayıklamasının kalanı:**
1. Son kontrol turu: bot düzeltmelerinden (`c200951`) sonra yeniden denenmeyen 9 oyunda 20 sn kısa test (scratchpad `bottest.py`,
   oyun sırası 0,3,4,6,9,10,11,12,13: İtiş Ringi, Yankı, Gizli Av, Smaç, Tahterevalli, Kutuplar, Tepe Kralı, Kaos Futbolu, Paket Teslimatı).
2. Sıcak Bomba: köşedeki bombayı botun oyunda aldığını gözle doğrula (şimdilik yalnızca birim testi var).
3. Kalabalık: av botları son testte 20 sn'de kimseyi tutmadı — fazla pasif mi, daha uzun test.
4. Smaç / Kaos Futbolu / Paket Teslimatı: bazı tutmalar 0,2 sn'de bitiyor — sebebi (rakip mi düşürüyor) incelenecek.
5. Sonra 👤 proje sahibi oynar: bot hissi + yeni Kaos Koşusu zorluğu.

**DURUM:** Kodla yapılabilen her şey bitti ve push edildi (son commit `e595efb`, dal `faz-01b-fusion`). Proje sahibinin testi bekleniyor.
**YENİ ÖNCELİK (2026-12-02):** Aşama E — görsel cila (aşağıda E0→E7). Testler bunun yanında sürer.
**Sıradaki adım (önerilen sıra):** 1) Proje sahibi botlarla oynar (Kaos Turnuvası kısa maç + Klasik 5 tur, yeni 4 mini oyun, T ile emote çarkı)
ve notlarını getirir → ayarlar düzeltilir. 2) Arkadaşla 2 bilgisayarlı test (oda kodu, maç ortasında bağlantı kopup **Maça Dön**) — derleme adımları
istenirse anlatılacak. 3) Testler tamamsa `faz-01b-fusion` → `main` birleştirme + etiket. 4) Steam hazırlığı (para/karar, Aşama D kalanı).

**Oyunun adı: Hurly Burly** (karar: `docs/kararlar/2026-12-01_oyun_adi.md`; teknik ürün adı bilerek hâlâ KAOS).
Satış için yol haritası (rakip araştırması sonucu) 4 aşama; her aşama tek tek, "en gelişmiş ve profesyonel" şekilde yapılıyor.

- **Aşama A — Hissiyat ve kimlik: ✅ BİTTİ**
  - A1 ragdoll: `FlailRig` (yaylı uzuvlar), `DeathRagdoll` (elenince gerçek fizik, `Ragdoll` katmanı)
  - A2 kimlik: oynak gözler (`GooglyEyes`, ifadeli), iri kafa; Bungee başlık fontu, sarı logo, yuvarlak arayüz, toon çizgi
  - A3 sesler: sentez denendi, beğenilmedi → CC0 kayıtlı sesler (`VoiceBank`); proje sahibi isteğiyle **yalnızca elenince "ağğğh"**;
    Kenney sunucu sesi (Round, 3-2-1-Go, Sudden death, Winner)
  - Ek: Çöken Zemin'de alt kata düşünce üst kat saydam; Maçın Yıldızları; emote (1/2 tuşu)
- **Ara iş (2026-12-02) — hemen elenmeye karşı: ✅ BİTTİ** (`66aaa70`, `ce222b3`, `db446f6`): arenalar ×1,5, alçak korkuluklar (`ArenaBarrier`),
  fırlatılınca havada yalnızca yön. 👤 Korkuluk yüksekliği / yıkılma zamanı hissi.
- **Aşama B — Uzun süre oynatan yapı: ✅ BİTTİ (2026-12-02)** (proje sahibi "kalan tüm aşamaları yap, sonradan onay isteme" dedi; toplu kararlar
  `docs/kararlar/2026-12-02_kalan_asamalar_kararlari.md`; commit + push otomatik)
  - B1 Kaos Turnuvası (`a5fd8ef`, cila `e3b3beb`): masa modu, dallı Kaos Adası, zar/yıldız/altın, kare olayları; masa seçilince 10 tur; KayKit dekor,
    iniş tozu, yıldız parıltısı. Kod `Core/Board/`, `BoardDirector`, `BoardView`, `BoardHud`, sahne `Scenes/KaosTurnuvasi`.
  - B2 Takım modu 2v2 + B3 özel kurallar (`310de4e`): lobide **Kurallar** penceresi (Kaos Kuralları, Takımlar, Yerçekimi, Hız, Süre).
    Takım: 1-2. Kırmızı, 3-4. Mavi, puan toplamı, dost atış açık, eşitlikte 4 kişilik düello. Kurallar yalnızca maçta (`CustomRules`, `MinigameBase.TimeLimit`).
  - B4 görevler + sezon (`c4f9646`): günde 3 / haftada 2 görev (`QuestBook`), altın + sezon puanı; her sezona 2 el süsü (KayKit Platformer);
    profil sayfasında "Görevler ve Sezon".
- **Aşama C — Yayıncı/viral: ✅ BİTTİ (2026-12-02)**
  - C1 "Maçın anı" ağır çekim tekrarı (`a6acd48`): sonuç ekranının köşesinde son elenme, yarı hız, ayrı kamera + kopya karakter (ağ zamanı bozulmaz).
  - C2 Twitch oylaması (`44c590e`): Ayarlar > Twitch; anonim sohbet okuma, !1-!4 ile sonraki turun Kaos Kuralı; gerçek sohbete bağlanma denendi.
  - C3 parti kodu (`1c2d472`): Kopyala davet metnini kopyalar, katılma ekranı metinden kodu bulur, gamepad ile 6 rakam kutusu.
- **Aşama D — Satışa hazırlık: 🔶 kodla yapılabilenler bitti (2026-12-02)**
  - Demo sürümü (`GameEdition`, "KAOS_DEMO"): 4 mini oyun, en fazla 5 tur, kilitliler "Tam sürüm" etiketli, maç sonu tanıtım + istek listesi düğmesi
    (`GameEdition.StoreUrl` doldurulunca); ana menüde sürüm etiketi; **KAOS > Derleme > Windows Tam Sürüm / Windows Demo** menüsü.
  - Mağaza sayfası metni, etiketler, ekran görüntüsü ve fragman planı, Next Fest listesi: `docs/magaza/magaza_sayfasi_taslak.md`.
  - **Kalan (👤 karar/para/indirme):** Steamworks hesabı + 100 USD, mağaza sayfası görselleri, Steamworks.NET (F20.1), Remote Play Together testi, Next Fest başvurusu.

- **Geliştirme paketi (2026-12-02, karar `docs/kararlar/2026-12-02_gelistirme_paketi_kararlari.md`): ✅ KOD TARAFI BİTTİ (2026-12-02)**
  - ✅ 1. grup: masa eşyaları + dükkân, Kaos Gemisi haritası, masada takımlar (`33ba36b`); 4 yeni mini oyun Tepe Kralı, Kaos Futbolu,
    Paket Teslimatı, Kaos Koşusu (`08f4e81`, maç listesinde 15 oyun).
  - ✅ 2. grup: kopan oyuncunun geri dönmesi (F19.2), gecikme telafili tutma (`6d5c1e2`) · ✅ 3. grup: bot ayarı, akıllı masa botu,
    tur süreleri (`8a3ac9f`) · ✅ 4. grup: yeni kostümler, emote çarkı/zafer pozu, rozet/unvan (`c871731`)
  - ✅ 5. grup: Almanca, İspanyolca, Portekizce (Brezilya), Fransızca (470 anahtar, sistem dilinden otomatik seçim); yazı tipi
    atlaslarına Latin-1 + Latin Genişletilmiş-A; masaya ayrı müzik (Board), zar/gol/teslimat/eşya sesleri (mevcut CC0 dosyalardan,
    indirme yapılmadı: Kenney sayfası otomatik indirmeye izin vermedi); görev tamamlanınca altın "kutlama" bildirimi, sezon çubuğu.
  - Not: çevirileri Claude yazdı, ana dili konuşan biri okumadı; çıkıştan önce her dil için birer okuma önerilir.

- **Aşama E — Görsel cila (2026-12-02'de başladı; proje sahibi: "yeni özellik değil, görünüş güzelleşsin")** ⬜
  Kural: bu aşamada yeni oyun özelliği eklenmez; yalnızca yazı tipi, arayüz ve dünya görünümü. Her adımda önce/sonra ekran görüntüsü.
  - E0 Görsel denetim: MCP ile tüm ekranların görüntüsü (ana menü, lobi, ayarlar, kostüm, masa HUD, maç HUD, sonuç, podyum) + sorun listesi
  - ✅ İlk adım (`98cf5ad`): şeker düğmeler (`ButtonJuice`), mor/sarı tema, panel gölgesi, logo (`MenuLogo`), fontlar tam Distance Field (kontur görünür), ayar etiketleri tek satır. Tarz: canlı parti (öneri a, sahip seçmedi)
  - ✅ 2. tur (2026-12-03): ikon yazı tipi Material Icons Round indirildi (0,4 MB, onaylı) + ana menü ikonları (`c2f034d`); paneller ekrana sığar + lobi kartları (`8b42957`); maç göstergesi hap kutuları `HudPill` (`0dadb9d`); `Kaos/Sky` bulutlu gökyüzü (20 sahne) + `Kaos/Floor` karolu zemin + renk ayarı (`a3a0250`); Almanca taşma düzeltmesi. EditMode 731/731.
  - ✅ 3. tur (2026-12-03): ayarlar 4 sekme Genel/Ses/Görüntü/Oyun (`0552fbf`); sonuç listesi kartları `RowCard` altın/gümüş/bronz (`576de2a`); kostüm dolabı arka planı + hale + ayak gölgesi `UiGradients` (`d67313c`); ayarlar perdesi mor. E5 sayaç animasyonu zaten vardı.
  - ✅ 4. tur (2026-12-03): masa modu ada çimi + `Kaos/Water` çizgi film deniz (`ff99a58`); final podyumu (`16ba71d`); hareketli zeminler nesneye bağlı desen (`40102a1`); kalan 6 arenaya karolu zemin + KayKit dekor platformları (`2c6d443`). Artık 16 mini oyun sahnesinin hepsinde zemin cilalı (İtiş Ringi/Çöken Zemin KayKit karoları bilerek aynı). EditMode 731, PlayMode 45.
  - ✅ 5. tur (2026-12-03): sade mini oyun tanıtımı — yalnızca ad (proje sahibi isteği, `docs/kararlar/2026-12-03_sade_tanitim.md`, `07d5111`); ikonlar ayarlar/duraklatma/kostüm/Hazırım; boş kalan HUD/kart kutusu hatası düzeltildi; markalı sahne geçiş ekranı (`468ce82`); mağaza görselleri taslağı `docs/magaza/gorseller/` (`b97bade`). Birleştirme proje sahibinin testlerinden sonra (karar 2026-12-03).
  - ✅ 6. tur (2026-12-03/04): Kenney Particle Pack efektleri (`a116281`); lobi paneli sola + hareketten bağımsız; oynak gözler modelin gözüne oturur.
    **4 yeni emote (2026-12-04):** 7 Alay, 8 Fırıldak, 9 Tekme, 0 Ölü Taklidi (KayKit Character Animations: Special + CombatMelee FBX, Death_A);
    çark 10 dilim, yatay elips + arka plan karartması; 7-9 zafer pozu olarak da seçilebilir. Animator'a ekleme `KAOS > Animasyon > Emote Durumlarını Kur`
    (tekrar çalıştırılabilir). EditMode 732/732; oyunda MCP ile denendi.
  - ✅ Eksik mağaza kareleri çekildi (2026-12-04): `docs/magaza/gorseller/ekran/07-10` (İtiş Ringi, Sıcak Bomba, Maçın Anı, final kürsüsü).
  - ✅ Bot insanlaştırma + hata temizliği (2026-12-04, proje sahibi: "köşedeki bombayı alamıyor, sağ-sol takılıyor, insanüstü hamle"):
    `BotHumanizer` her bot beynini sarar (`PlayerCharacterKcc.TryReadBotInput`): çubuk dönüş hızı sınırı + ani geri dönüşte yavaşlama;
    tutma kararı tepki süresi sonra basılır (Zor 0,27 / Orta 0,38 / Kolay 0,55 sn) ve o ana kadar karar yönüne bakılır; denemeler arası bekleme;
    tuttuktan sonra en az taşıma (0,45-0,8 sn), doldurma ertelenir ama süresi (fırlatma gücü) korunur; kurtulma basışı en çok ~8/sn.
    Zor seviye 0,12 → 0,22 sn karar aralığı, 4° → 8° nişan. `BombBot`: yerdeki bombaya doğrudan gider (köşe), duvarda kayar.
    `BotTargeting.Sticky` (hedefi 1,5 m fark olmadan değiştirmez), TargetThrowBot kenar/kaçış eşik gecikmesi, RingBot dolaşma yönü kalıcı,
    `CrowdBot` av hedefine 1,5-3 sn bağlı + av sonrası dinlenme. Kara Delik: botlar tutma izni gelene kadar (10 sn) rakibi görmez
    (eskiden yanına gidip yüz yüze dikiliyordu, duruş %38-76 → %0-2); TargetThrowBot dolaşma yönü kalıcı, duvara doğruysa içeri döner.
    Kısa oyun içi test (15 oyun × 20 sn, Zor botlar): titreme yok denecek kadar az. EditMode 744/744.
    Kaos Koşusu botlarla ~9 sn'de bitiyordu (pist 66 m) → proje sahibi: "uzat ve piste zorluklar ekle".
  - ✅ Kaos Koşusu yeni pist (2026-12-04): 66 m → ~140 m. Bölümler: zikzak bloklar → 2 dönen süpürge (zıpla; botun geçtiği yarıda
    çubuk karşıdan gelir) → 3 uçurum, dar köprülü (atla ya da köprüden geç) → 3 enine itici (zamanla) → dar kapı + hızlı son süpürge.
    Düşen ulaştığı son kontrol noktasından devam eder (açık mavi şerit; `MinigameBase.RespawnPosition`). Veri `RaceCourse`'ta;
    sabit parçalar `KAOS > Sahne > Kaos Koşusu Pistini Kur` ile kurulur (tekrar çalıştırılabilir), hareketli engeller ağ süresinden
    çizilir ve çarpmayı host uygular. Botlar `RaceHazardBot`: süpürgede zıplar (Zor %88, Kolay %40), iticide boşluğu bekler, köprü
    ağzına tam varmadan geçmez. Botlarla yarış 26-43 sn (eskiden 9). EditMode 753, PlayMode 45. 👤 Oynayıp zorluk hissi.
  - Kalan: proje sahibinin genel görsel yorumu; indirme listesindeki 3-6 (her biri ayrı onay).
  - E1 Yazı tipi ve tipografi: boyut basamakları (başlık/alt başlık/gövde/küçük), Bungee için kalın dış çizgi + gölge, Nunito için hafif gölge
    (TMP malzeme ön ayarları), satır aralığı, eksik "−" karakteri, uzaktan okunabilirlik, yazı boyutu ayarı
  - E2 Renk ve tema: `UITheme` genişler (ana/vurgu/başarı/uyarı, oyuncu renkleri), panel gradyanı + gölge + kenarlık,
    düğme durumları (üstüne gelince büyüme, basınca çökme), gamepad odak çerçevesi
  - E3 Bileşenler: düğme (ikon + yazı), sekme, kaydırıcı, açılır liste, aç/kapa; ikonlar (CC0 ikon paketi, **indirme onayı gerekir**)
  - E4 Ekran ekran yerleşim: ana menü (logo hareketi), lobi oyuncu kartları, maç HUD (skor, süre), masa HUD, sonuç/podyum, geçişler
  - E5 Hareket: açılış/kapanış animasyonları, sayıların sayarak artması ("hareketi azalt" ayarına uyar)
  - E6 Dünya görünümü: ışık + post-process (`PC_RPAsset` Volume Profile, HATIRLATMALAR #5), toon/çizgi, gökyüzü, arena malzemeleri, parçacıklar
  - E7 Son kontrol: 1080p/1440p/4K, 16:10 ve Steam Deck 1280×800, 6 dilde taşma (Almanca en uzun)

**Proje sahibinden bekleyenler (👤):** her şeyi oynayıp yorum (masa modu sayıları, takımlar, kurallar, görev ödülleri, sezon parçalarının elde duruşu,
tekrar penceresi); kendi Twitch kanalıyla oylama denemesi; bir Windows Demo derlemesi alıp deneme; 2 bilgisayarlı ağ testleri; F19.2 geri dönme.

**Çalışma notları:** indirme sınırı (B/C/D için CC0 ≤20 MB izinli, bu turda indirme yapılmadı); MCP bot maçlarında `ProfileService.FilePath` test profiline
çevrilmeli (gerçek profil kirlenmesin); editörde gizli kalıcı nesneler (`HideAndDontSave`) oyundan çıkınca yaşar — açılışta eskisini temizle;
uzun bot ölçümünde `MatchManager.DebugAutoPlayHost = true` ve `[Denge]` günlüğü; bot maçı sürerken .cs dosyası değiştirme.
Testler: EditMode 731, PlayMode 45.

> Bu dosya "şu an neredeyiz, sırada ne var" sorusunun tek cevabıdır. Her iş biriminden sonra ilgili satır güncellenir.
> Ayrıntılı adım tanımları faz planlarındadır (`F01`...`F13`); burada yalnızca durum ve sıra tutulur.
> **Yayına kadar tüm kapsam, katmanlar ve ilerleme yüzdesi:** [01_ANA_PLAN.md](01_ANA_PLAN.md) (2026-11-28; yeni fazlar F14-F23).
> `GUNCEL_DURUM.md` ve `INDIRMESIZ_CALISMA.md` donduruldu; 2026-11-27'ye kadarki ayrıntılı geçmiş oradadır.

**İşaretler:** ✅ bitti · 🔶 kısmen (ağsız mantık hazır, ağ/karakter tarafı eksik) · ⬜ başlanmadı · 👤 proje sahibinin işi

---

## 1. Bugünkü durum (özet)

- **Kurulu:** Unity 6000.3.29f1 (+ Windows IL2CPP modülü), Photon Fusion 2.1.4 + Physics Addon 2.1.3 + Simple KCC 2.1.1, Cinemachine 3.1.8, Splines, AI Navigation 2.0.17,
  MCP for Unity, Multiplayer Play Mode (Player 2 açık). App ID ve bölge (`eu`) gizli dosyada, git'e girmiyor.
- **Çalışan:** kodla oda kurma ve katılma (gerçek Photon sunucusu, 2 oyuncu MPPM ile denendi), yanlış kodda "oda bulunamadı".
- **Ağsız hazır olanlar (Faz 1-8):** girdi okuyucu, hareket/zıplama hesabı, tut-fırlat kuralları, maç akışı ve puanlama,
  3 mini oyunun kuralları, Kolay/Orta/Zor botlar, otomatik bot maçları, geçici ekranlar, İtiş Ringi ve Çöken Zemin yerel deneme sahneleri.
- **Testler:** EditMode 350/350 (2026-11-28; en son 419+, bkz. madde 18).
- **Dal:** `faz-01b-fusion` (`faz-08-botlar`'ın üstünde). Faz dalları zincir halinde: `faz-01` → … → `faz-08` → `faz-01b-fusion`.
  Bu yüzden Fusion işi eski `faz-01` dalına değil, zincirin ucuna eklendi.
- **Push:** `f77f460`'tan sonraki commit'ler henüz GitHub'da değil (👤 onay bekliyor).

**Asıl eksik olan tek büyük parça:** gerçek **ağ karakteri**. Faz 2-8'deki 🔶 işlerin neredeyse hepsi "karakter ağda yürüyünce"
bağlanacak. Bu yüzden sıradaki iş Faz 1'in kalan adımlarıdır.

---

## 2. Fazlar ve kalan işler

| Faz | Durum | Kalan işler (sırayla) |
|---|---|---|
| 0 Kurulum | ✅ | — |
| 1 Photon Fusion | 🔶 | Adım 7-8 ✅ · Adım 9 ✅ geçici karar (KCC + NetworkRigidbody) · "Ayrıl" ✅ · Adım 10 senkron + 120 ms testi (👤 son testler) · Adım 11 fazı kapat (PR, `v0.1-faz01`) |
| 2 Karakter hissi | 🔶 | Ağ gövdesi ✅ (KCC) · Cinemachine eğik kamera ✅ · `CharacterVisual` ✅ · test parkurunda 10 dk oynayıp ayar (👤 son testler) · 120 ms testi (son testler) |
| 3 Tut-fırlat | 🔶 | `GrabbableProp` ✅ · oyuncu tut/fırlat/kurtul ✅ · uçuş + sersem yıldızları ✅ · güç halkası ✅ · gecikme telafili tutma · uç durumlar · gecikme testi (son testler) |
| 4 Mini oyun çerçevesi | 🔶 | `MinigameBase` + `EmptyArena` ✅ · `MatchManager` ✅ · karakter taşıma kararı ✅ (her sahnede yeniden doğar) · bot girdisi ✅ · kopunca bot devralma ✅ (👤 2 oyunculu test) · ağ lobisi ✅ (Adım 7) · maç sırasında oda kapalı, oda dolu, sürüm uyumu ✅ (👤 2 oyunculu test) |
| 5 İtiş Ringi | 🔶 | `ItisRingiMinigame` ✅ · Build listesi ✅ · elenme + "Elendin — X. sıra" + izleyici Target Group ✅ · bot beyni ✅ · elenme efekti (Faz 11) · oyun testi + denge (karar #2, 👤) · önizlemeyi silme |
| 6 Çöken Zemin | 🔶 | Ağ sürümü ✅ (karo dizisi, `CokenZeminMinigame`, sahne, Build + maç listesi) · FloorBot ağda ✅ · tut-fırlat taktiği denemesi · oyun testi + tur süresi (karar #3, 👤) · önizlemeyi silme |
| 7 Sıcak Bomba | 🔶 | Ağ sürümü ✅ (`SicakBombaMinigame`, gizli süre host'ta, sahne, Build + maç listesi) · BombBot ağda ✅ · tik-tak sesi (F11) · oyun testi (👤) · önizlemeyi silme |
| 8 Botlar | 🔶 | Bot beyni → ağ karakteri ✅ (İtiş Ringi) · Çöken Zemin/Sıcak Bomba botlarını bağlama · NavMesh ve engel dolaşma · kopunca bot devralma · gerçek karakterle bot ayarı |
| 9 Arayüz | ⬜ | Ana menü, lobi, tanıtım, sonuç, skor, final, izleyici ekranları (geçici ekranların yerine) |
| 10 Yerelleştirme + ayarlar | ⬜ | Dil seçimi, ses/grafik/tuş ayarları, Türkçe karakterli sabit font atlası (HATIRLATMALAR #6) |
| 11 Görsel/ses cila | ⬜ | Toon görünüm, efektler, ekran sarsıntısı, sesler, `PC_RPAsset` Volume Profile düzeltmesi (HATIRLATMALAR #5) |
| 12 Modüler karakter | ⬜ | Kostüm slotları, ağda eşlenmesi · önce tema ve isim kararı (👤) |
| 13 Test/optimizasyon/Steam | ⬜ | Hata listesi, 60 FPS, Steam build |

**MVP = Faz 0-10.** Faz 11-13 yayına hazır sürüm içindir.

---

## 3. Sıradaki adımlar (bu sırayla)

1. ✅ **Ağ girdisi (F01 Adım 7)** — `c775f5d`: `PlayerInputReader` → `NetworkInputData` (Move, Jump, Grab).
2. ✅ **Ağ karakteri (F01 Adım 8)** — `c775f5d`: `PlayerCharacter` (CharacterController + Fusion NetworkCharacterController, yer algılama
   CharacterController'dan), `PlayerSpawner`, oda kurunca Sandbox açılır, kopunca menüye dönülür. Tek kişilik testte koşma/zıplama/geri doğma çalıştı.
   Not: Unity penceresi odakta değilken klavye oyuna gitmez; MCP testlerinde girdi doğrudan ağ girdisine verildi.
   - ✅ 2 oyunculu ağ testi (2026-11-27): Player 2 kodla katıldı, iki yönde akıcı hareket, kapsüller çarpışıyor, tuşlara anında tepki.
   - ✅ Renk/doğma sırası düzeltildi (`PlayerSlot`: Fusion oyuncu numarası 1'den başlıyor).
3. ✅ **Ağ fizik denemesi (F01 Adım 9) — GEÇİCİ KARAR (2026-11-28):** oyuncu = **Simple KCC** (`Spike/PlayerCharacterKcc`),
   nesneler = **NetworkRigidbody** (Physics Addon 2.1; runner'da `RunnerSimulatePhysics`). Kayıt: `docs/kararlar/2026-11-28_ag_fizik_yontemi.md`.
   Tek kişilik modda iki yöntem de denendi (savrulma 4,08 m ikisinde aynı, kutu itme çalışıyor); 2 oyunculu bağlantı 👤 "başarılı".
   `E` = deneme itişi (`SpikePusher`). `PlayerSpawner > useKccPrefab` açık; host Sandbox'a 4 deneme kutusu doğurur.
   - ✅ "Ayrıl" düğmesi (`LeaveRoomOverlay` prefab'ı Sandbox'ta, `LeaveRoomButton`), tek kişilik modda menüye dönüş denendi.
   - ✅ `DevLobbyMenuTests` artık gerçek Photon bağlantısı açmıyor (eskiden açıyordu ve 4 PlayMode testini bozuyordu). PlayMode 37/37.
   - Tick hızı: Fusion varsayılanı 64/sn (60 seçeneği yok) — böyle kalıyor.
4. **👤 ERTELENDİ → "Son testler" (aşağıda Bölüm 3b):** 👤 elle testleri en sona bıraktı.
5. **Faz 1'i kapat:** plan güncellemesi, PR → `main`, etiket `v0.1-faz01`. (👤 push/PR onayı; son testlerden sonra)
6. ✅ **Kamera ve his (F02, 2026-11-28):** Sandbox'ta `PlayerFollowCam` (CinemachineCamera + CinemachineFollow, dünya ekseni,
   ofset 0/12/-9, 55°, FOV 50, sönüm 0,5 sn) + Main Camera'da `CinemachineBrain`. `LocalPlayerCamera` yalnızca kendi karakterini bağlar.
   İki karakter prefab'ı: kök → `Visual` (`CharacterVisual`) → `Body`; kökte `CameraTarget` (y=1). MCP ile denendi: takip, zıplama,
   koşarken 7,8° öne eğilme. 👤 "10 dk oyna" ve sayı ayarı son testlerde.
7. 🔶 **Tut-fırlat ağda (F03, 2026-11-28):** `Scripts/Network/Fusion/Grab/`: `IGrabbable`, `PlayerGrab` (ağ durumu + host kararları,
   GrabRules/ThrowMath/GrabTargeting kullanır), `GrabbableProp` (deneme kutuları), `GrabVisuals` (güç halkası, sersem yıldızları).
   Tuş kuralı botlarla aynı: bas=tut, bırak, basılı tut=güç, bırak=fırlat; tutulan Tut/Zıpla ile 8 basışta kurtulur; 2,5 sn'de otomatik bırakma.
   Bırakılan/kurtulan oyuncu tutanın ~2-3 m önüne düşer. Yalnızca KCC karakterinde (CharacterController karakteri hâlâ `SpikePusher`).
   MCP ile tek kişilik modda (sahneye girdisiz ikinci karakter doğurarak) denendi: kutu ve oyuncu tut/fırlat, sersemleme, kurtulma, otomatik bırakma.
   **Kalan:** gecikme dengelemeli tutma (`LagCompensation` + Hitbox), uç durumlar (karşılıklı tutma, duvara çarpma), 2-4 oyunculu ağ testi (👤 son testler).
8. 🔶 **Mini oyun çerçevesi ağda (F04, 2026-11-28):** `Scripts/Network/Fusion/Match/`: `MatchManager` (host'ta MatchFlow + LobbyState,
   [Networked] ayna, sahne yükleme, sahne yüklenirken saat durur), `MinigameBase`, `EmptyArenaMinigame`, `NetworkMatchPresenter`
   (hazır MatchFlowScreens'i ağa bağlar), `StartMatchButton` (geçici, yalnızca oda sahibi), `SpawnPoints`.
   Prefab `Prefabs/Network/MatchManager` (ekranlar içinde); sahne `Scenes/Minigames/EmptyArena` (Build'de). Karar: `docs/kararlar/2026-11-28_mac_akisi_ag.md`.
   MCP ile tek kişilik modda (3 bot kimliğiyle) baştan sona denendi: 5 tur → beraberlik → final düellosu → Final → Lobiye Dön.
   **Kalan:** Adım 7 ağ lobisi (tur seçimi, hazır olma; LobbyScreen'i ağa bağlama), Adım 8 bot girdisinin karaktere bağlanması (F08 ile),
   Adım 9 kopunca bot devralma, 2 oyunculu MPPM testi (👤 son testler).
9. 🔶 **İtiş Ringi ağda (F05, 2026-11-28):** `ItisRingiMinigame : MinigameBase` (ItisRingiRules + RingPlatform; geçen süre [Networked],
   halkalar herkeste aynı anda düşer; elenen karakter kaldırılır; ani ölüm). `Scenes/Minigames/ItisRingi` ağ sahnesine çevrildi
   (takip kamerası, Ayrıl/Başlat, SpawnPoints), Build'de; maç listesinde şimdilik yalnızca İtiş Ringi.
   Karakterlere kimlik (`PlayerCharacterKcc.PlayerId/Slot`): renk ve doğma noktası koltuğa göre. Mini oyunda **botlar için de karakter doğar**
   (şimdilik hareketsiz; tutulup atılabilir). Mini oyunda düşen yeniden doğmaz.
   MCP testi: botu tutup ringden attım (elendi), halka düşünce iki bot aynı anda düştü → ortak 2.; ben 1. (3/2/2/0 puan doğru).
   Eski önizlemeli sahne testler için `ItisRingi_Preview.unity` (önizleme silinince birlikte gider).
   **Kalan:** bot beyni (RingBot) karaktere bağlama (F08 / F04 Adım 8), elenince "X. oldun" yazısı + izleyici kamerası,
   Cinemachine Target Group, önizleme sahnelerini silme, 👤 oyun testi ve denge (son testler).
10. ✅ **Bot beyinleri karakterlerde (F04 Adım 8 + F08, 2026-11-28):** host'ta bot karakteri (PlayerId 1001+) girdiyi
    `MinigameBase.CreateBotBrain`'den okur (insanla aynı NetworkInputData yolu; yalnızca oyun sürerken). İtiş Ringi → `RingBot`
    (BotSnapshot: kendisi, ayaktaki rakipler, güvenli yarıçap). Zorluk lobiden (`MatchManager.botDifficulties` = Kolay/Orta/Zor, varsayılan Orta).
    MCP testi (Orta, ben hareketsiz): botlar birbirini tuttu, biri kurtulup karşısındakini attı, son bot beni attı; tur ~18 sn, sıralama doğru.
11. ✅ **İtiş Ringi tamamlandı + kopunca bot devralma (F04 Adım 9, karar a, 2026-11-28):** maç sırasında çıkan oyuncunun
    karakteri kalır, girdi sahibi kaldırılır ve host'ta bot beyni oynatır; sonraki turlarda da onun yerine bot doğar, puanı korunur.
    Lobiye dönünce (ya da "Tekrar Oyna") koltuğu boşalır, bot doldurur (`MatchManager.IsBotControlled`, `_departed`).
    Elenen oyuncu "Elendin — X. sıra" görür (`match.eliminated`, `MinigameBase.AnnounceElimination`, aynı adımda düşenler aynı sıra);
    kamerası ayakta kalanları izleyen `SpectatorTargetGroup`'a geçer. MCP testi (tek kişilik): 3. sıra yazısı ve sonuç aynı, kamera 2 kişilik
    gruba geçti, sonraki turda kendi karakterine döndü. Bot devralma 2 oyuncu gerektirir → son testler.
12. ✅ **Çöken Zemin ağda (F06.4-F06.5, 2026-11-28):** `CokenZeminMinigame` (CokenZeminRules + TileFloor; karo başına titreme tick'i
    tek `[Networked]` dizide, istemci kendi ızgarasını bundan kurar). Sahne ağ sahnesine çevrildi, eski hâli `CokenZemin_Preview`
    (TileFloorTests oraya bakar). Maç listesinde artık İtiş Ringi + Çöken Zemin. Botlar `FloorBot`. MCP testi (tek kişilik, Orta):
    karolar çöküyor, botlar alt kata düşüp devam ediyor, hareketsiz kalan ben 3. oldum, sıralama doğru, izleyici kamerası çalıştı.
13. ✅ **Sıcak Bomba ağda (F07.3-F07.5, 2026-11-28):** `SicakBombaMinigame` (SicakBombaRules; patlama anı yalnızca host'ta,
    ağda tutan/serbest konum/tehlike 0-3). Bomba ayrı ağ nesnesi değil, görseli bu durumdan çizilir. Taşıyanın Tut tuşunu mini oyun
    alır (`MinigameBase.CapturesGrab/OnCapturedGrab`), bas-bırak fırlatır; taşıyan %10 hızlı (`SpeedMultiplier`, `CharacterMotor` speedScale).
    F07 tasarım soruları önerilerle uygulandı (0,5 sn geri verme koruması, yerden kapılır / 3 sn sonra en yakına, +%10 hız).
    Sahne ağ sahnesine çevrildi (eski hâli `SicakBomba_Preview`), duvar çarpışması 6 m. Maç listesinde artık üç mini oyun.
    MCP testi (tek kişilik, Orta): botlar çarpıp fırlatarak aktarıyor, patlayan elendi, insan fırlatması ve 3 sn kuralı çalıştı, 3 tur sorunsuz.
14. ✅ **Ağ lobisi (F04 Adım 7, 2026-11-28):** `ILobbyView` (LobbyState ve ağ aynası ortak), MatchManager'da [Networked] lobi alanları
    (oda sahibi, tur sayısı, bot zorluğu, koltuk başına hazır) + istek RPC'leri (tur, hazır, bot doldur/çıkar, zorluk).
    `NetworkLobbyPresenter` + `LobbyScreen` MatchManager prefab'ının tuvalinde; merkez sahnede lobideyken herkeste görünür.
    Herkes hazır → host maçı kendisi başlatır; lobiye dönünce hazırlar sıfırlanır. Geçici `StartMatchButton` silindi.
    MCP testi (tek kişilik): 10 tur + Zor seç, Hazırım → maç 10 turla, Zor botlarla başladı. MCP girdisinde maç artık `TryStartMatch()` ya da
    lobi düğmesi (`readyButton.onClick.Invoke()`) ile başlatılır.
15. ✅ **Oda kuralları (F04.3, 2026-11-28):** maç sürerken host odayı kapatır (`MatchManager.SetRoomOpen`), lobide açar; kapalı odaya
    katılan "Bu odada maç sürüyor" görür (`devlobby.error.match_in_progress`). Photon `AppVersion` = `Application.version` (0.1.0):
    farklı sürüm odayı bulamaz. `Kaos.Network` artık `Photon.Realtime`'a da bağlı. Gerçek odada deneme son testlerde.
16. ✅ **Bot yol bulma (F08.1, 2026-11-28):** Sıcak Bomba `Arena`'da `NavMeshSurface` (Humanoid, fizik çarpışmaları, çocuklar),
    pişmiş veri `Scenes/Minigames/SicakBomba/NavMesh-Arena.asset`. `BombBot` isteğe bağlı `route` alır; host `SicakBombaMinigame.Route`
    NavMesh yolunun bir sonraki köşesini verir. Fırlatırken yol izlenmez (nişan bozulmasın). Yeni EditMode testi (351).
17. ✅ **2026-11-28 akşamı (kısa):** F08.3 (bot isimleri/hatalar zaten vardı) · F05-F07 tanıtım metinleri · F03.3 tut-fırlat uç durumları
    (duvara çarpınca hız silinir) · F02.2 his ayarları ayar dosyalarında · F09.1 ekran yöneticisi (`Scripts/UI/Framework`, `UI/Common`, `UI/UITheme`)
    · F09.2 Nunito Bold + sabit atlas (TMP varsayılanı). F08.4 15 turluk maç başlatıldı, sonucu beklenmedi (son testler).
18. **✅ F09.3 ana menü, ✅ F09.4 lobi, ✅ F09.5 tanıtım + 3-2-1** (testler yeşil; ağda 2 oyunculu görsel deneme 👤). ✅ F09.6 commitlendi (`e7f8cf9`, EditMode 373, PlayMode ekran testleri 13/13). ✅ F09.7 final kürsüsü (`FinalPodium`, konfeti; 376 EditMode, ekran testleri 13/13; commit bekliyor). ✅ F09.8 izleyici modu, ✅ F09.9 HUD (isim etiketi + kalan süre), ✅ F09.10 duraklatma menüsü, ✅ F09.11 hata penceresi, 🔶 F09.12 gamepad turu (👤), ✅ F10.1-F10.5 (dil, ayar dosyası, ses/grafik, tuş atama). EditMode 419, PlayMode 48 yeşil; hepsi commit bekliyor. ✅ **F15 ilk dalga:** Yankı, Gizli Av, Kalabalık eklendi (maç listesinde 6 oyun; kartlar `docs/plan/F15_YENI_MINI_OYUNLAR.md`; commitlendi ve push'landı, `1367d04`). ✅ **F15.1 (2026-11-30):** seçici oyuncu sayısına uymayan oyunu atlar (Gizli Av 3-4, düelloda çıkmaz); oda sahibi lobide oyunları açıp kapatır (kural + ağ + lobide "Oyunlar" düğme ızgarası; EditMode 459/459, PlayMode 48/48; MCP ile lobide denendi; ağda 2 oyunculu görsel deneme 👤). ✅ **F15 ikinci dalga (2026-11-30):** Smaç!, Kaos Zemini, Kara Delik, Tahterevalli, Kutuplar + Kaos Kuralları (lobi düğmesi, Hızlı/Ağır/Çifte Puan turları); maç listesinde 11 oyun; EditMode 521, PlayMode 48 yeşil; MCP ile hepsi botlarla denendi (commit bekliyor). ✅ **F17 + F16 (2026-11-30):** antrenman sahnesi, cihaza göre kontrol adları, renk körü paleti, hareketi azalt, arayüz boyutu, hareketsizlik uyarısı; profil + XP/seviye + istatistik sayfası (EditMode 576, PlayMode 48 yeşil; hepsi MCP ile denendi; commit bekliyor). ✅ **F18 yerel oyun (2026-11-30):** menüde Yerel Oyun, A/Space ile katıl, Start/Enter ile başlat, 2-4 oyuncu aynı ekranda (commit bekliyor; gerçek gamepad testi 👤 son testlerde). ✅ **F19.1 (2026-11-30):** Hızlı Oyun, bölge seçimi, görünmez kodlu odalar, oyuncu çıkarma (commit bekliyor; 2 bilgisayarlı deneme 👤). **⏭️ SIRADAKİ:** F19.2-F19.5 (👤 kararlar: host göçü, bütçe/Photon planı, analitik aracı); 👤 yeni sekiz oyunu oyna + denge yorumu; 👤 F09.12 + F10.6 elle testler (iki dilde tam maç, gamepad turu, tuş atama), sonra `v0.10` etiketi; ardından F14 kimlik kararları (👤) ya da F11 cila.
    Diğer seçenekler (01_ANA_PLAN):
    F08.2-F08.4 bot ayarı ve 15 turluk tam maç · F05-F07 ⑦ tanıtım metinleri · ⑩ önizleme sahnelerini silme ·
    👤 son testler (2 oyunculu MPPM, oyun testi + denge).
18. **MVP ekranları (F09-F10).**

Her adımın sonunda: derleme temiz, testler geçiyor, MCP ile Play testi, 👤'e commit onayı.

19. ✅ **Uzun çalışma (2026-12-01, kararlar `docs/kararlar/2026-12-01_uzun_calisma_kararlari.md`):** F12 kostüm sistemi (41 parça, seviye + altın, dolap, ağda eşleme) ·
    F11.6 ses ve müzik (CC0) · F11.4 efektler · F11.5 tutma/kutlama animasyonları · ana menü düzeltmesi + 3B karakter sahnesi · ödül bildirimi ·
    Maçın Yıldızları · Krediler sayfası · sahne geçişi · yerel hata günlüğü · denge: botlar tur başında 1 sn (Kara Delik 4,5 sn) tutmaz, Kara Delik açılış süresi
    ve yumuşak çekim, Kaos Zemini zıplatma 11→8, Tahterevalli kayma yumuşatıldı. Bot ölçüm turları (Orta): çoğu oyun 15-45 sn; Tahterevalli ~10 sn ve
    Kara Delik 8-18 sn hâlâ kısa → 👤 insanlarla denenip ayarlanacak. EditMode 632, PlayMode 45.
    **⏭️ SIRADAKİ:** 👤 oyna + kostüm fiyat/seviye ve tur süreleri hakkında yorum; push onayı; F11.1 toon görünüm, F11.7 panel stili,
    lobide emote, Sandbox merkez sahnesinin süslenmesi, kopan oyuncunun maça geri dönmesi (F19.2).

20. ✅ **2026-12-01 akşam:** emote (1 selam / 2 sevinç; gamepad D-pad sol/aşağı), Sandbox pastel süsleme, toon kenar çizgisi (`Kaos/Outline`),
    yuvarlak köşeli arayüz (UITheme). F19.2 geri dönme tasarımı 01_ANA_PLAN'a yazıldı (uygulanmadı, 2 bilgisayarlı testle yapılmalı).

21. ✅ **2026-12-01 gece:** ayak sesi, panel açılış animasyonu, elenme animasyonu, arenaların dekoruna da toon çizgisi.
    Performans: maç sırasında kare ~1,8 ms (≈500 FPS, hedef 60 rahat). Zor botlarla 10 tur hatasız (turlar Orta'dan biraz kısa).
    Yapılmadı: önemli anlarda görsel ağır çekim (ağ zamanı bozulmadan yapılması için ayrı kamera/animasyon hilesi gerekir; ertelendi).

### 3b. Son testler (👤 en sona bıraktı — 2026-11-28)
Hazırlık: `NetworkProjectConfig.fusion` → `NetworkConditions.Enabled = true` (60 ms + 60 ms, %1 kayıp; değerler dosyada hazır).
Test bitince yeniden `false` yapılır. İnternet: 2 oyuncu, 10 dk ≈ 10-25 MB (👤'e söylenir).
1. **F01 Adım 9-10:** MPPM Player 2 ile KCC turu ve CharacterController turu (`useKccPrefab` kapat). Kendi hareketin, diğer oyuncu,
   itilince titreme/ışınlanma, kutular. Sonuca göre karar kaydı "kesin" yapılır, deneme kodu kalıcı yere taşınır, diğer yöntem silinir.
2. 3-4 oyuncu (Player 3/4), "Ayrıl" düğmesi ağda. Lobide çıkanın karakteri kaybolur; **İtiş Ringi sırasında** Player 2 "Ayrıl" deyince
   karakteri yerinde kalıp bot gibi oynamalı, sonraki turda da bot olarak doğmalı, lobiye dönünce koltuğu "Bot" olmalı.
3. F02 his testi (10 dk parkur).
4. Oda kuralları: maç sürerken Player 2 kodla katılmayı denesin → "Bu odada maç sürüyor"; lobiye dönünce katılabilsin.

---

## 4. Proje sahibinden beklenenler (👤)

| # | Ne | Ne zaman |
|---|---|---|
| 1 | Bu oturumdaki commit'lerin ve dalların push onayı | İstediğin zaman |
| 2 | Klasörü bir üst seviyeye taşıma (`Desktop\Projects\TasimaBetigi.ps1`, VS Code ve Unity kapalıyken) | İstediğin zaman; ertelendi |
| 3 | İtiş Ringi yerel deneme sahnesi (`Scenes/Minigames/LocalPlay_ItisRingi`) için oynanış geri bildirimi | Ağ karakteri gelmeden de olur |
| 4 | Senkron testlerinde Player 2 penceresinden katılıp oynamak | Sıradaki adım 4 |
| 5 | Bir arkadaşla internet üzerinden bağlantı testi (basit Windows build) | Faz 1 kapanmadan önce |
| 6 | Karakter teması ve oyunun adı | Faz 12'den önce |

---

## 5. Bilinen tuzaklar (kısa)

- **MPPM + Fusion:** sanal oyuncuda "Failed to load NetworkProjectConfigAsset" → F01 "Sık hatalar" tablosundaki çözüm.
- MCP yalnızca ana editöre bağlanır; Player 2'yi 👤 elle kullanır ve ana editör Play modunda olmalıdır.
- Player 2, ana editörde açık olan sahneyi kopyalar ama MCP'nin sonradan yaptığı sahne değişikliklerini kaçırabilir. Test öncesi ana editörde
  DevLobby açık olmalı; Player 2 yanlış sahnedeyse kapatılıp açılır (MPPM penceresinde işaret kaldır/koy).
- Ağ kodu `Kaos.Network` derlemesinde (`Scripts/Network/Fusion/`); Fusion'ın weave listesinde olmalı (`NetworkProjectConfig.fusion` → `AssembliesToWeave`).
- `LobbyScreenTests.StartsInLobby...` (seçili düğme = Ready) Unity arka plandayken ara sıra düşer; tekrar çalıştırınca geçer (kararsız test).
- MCP ile girdi denemesi: `ConnectionManager.InputRequested`'e geçici dinleyici eklenir; zamanlı basışlar `EditorApplication.update` ile verilir.
  MCP ekran görüntüsü (`manage_camera screenshot`) Play modunu duraklatır; sonra `EditorApplication.isPaused = false`.
- Kodla yeni ağ prefab'ı yapınca `Tools > Fusion > Rebuild Prefab Table`. Sahne ağ nesneleri kaydedilince otomatik pişer (SortKey).
- MCP for Unity test/Play sırasında `ProjectSettings/EditorSettings.asset`'te "domain reload kapalı" ayarını açıyor: commit'e katma.
- `PhotonAppSettings.asset` git'e girmez; yeni bilgisayarda Fusion Hub'a App ID yeniden girilir, Fixed Region `eu` yapılır.
