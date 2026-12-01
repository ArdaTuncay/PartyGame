# 01 — ANA PLAN: Yayına kadar tüm iş (KAOS)

> **Hazırlanma:** 2026-11-28 · **Amaç:** Oyunu "çalışan prototip"ten **Steam'de binlerce oyuncuya satılan ürüne** taşıyan işlerin tamamı.
> **Kural:** Proje bu plana sadık kalır. Bir iş plana yoksa önce buraya eklenir (proje sahibinin onayıyla), sonra yapılır.
> **Diğer dosyalarla ilişki:**
> - `OYUN_VIZYONU.md` → oyunun **ne** olduğu (değişmez kararlar).
> - **Bu dosya** → yayına kadar **tüm kapsam**, katmanlar, ağırlıklar ve ilerleme yüzdesi.
> - `DEVAM_PLANI.md` → **şu an** neredeyiz, sıradaki 3-5 adım.
> - `F00`...`F23` dosyaları → her fazın ayrıntılı adımları (tıklama yolları, testler, sık hatalar). F14-F23 dosyaları o faza gelince yazılır.

**İşaretler:** ✅ bitti · 🔶 kısmen · ⬜ başlanmadı · 👤 proje sahibinin işi · 💰 para gerektirir (önce onay) · ❓ karar bekliyor

---

## 0. Planın yapısı (4 katman)

```
AŞAMA (A-H)          → büyük hedef; sonunda bir "kilometre taşı" (M1-M8) vardır
 └─ FAZ (F00-F23)     → bir dal + bir etiket; kendi "bitti" tanımı ve ağırlığı vardır
     └─ İŞ PAKETİ     → fazın içindeki konu (ör. F06.2 "Ağ sürümü")
         └─ GÖREV     → tek oturumda bitebilen, test edilip commitlenen iş (☐ / ☑)
```

- **Faz numaraları değişmedi** (eski dallar, etiketler ve dosyalar bozulmasın diye). Yeni fazlar F14-F23 olarak eklendi;
  **çalışma sırası numara sırası değil, Bölüm 2'deki sıradır** (ör. F14 "Kimlik" F11 "Görsel cila"dan önce gelir).
- **Yüzde hesabı:** Her fazın bir **ağırlığı** var (toplam 100). Faz ilerlemesi = biten görev / toplam görev.
  **Genel ilerleme = Σ (faz ağırlığı × faz ilerlemesi).** Bir faz bitince ya da büyük bir iş paketi kapanınca Bölüm 1 güncellenir.

---

## 1. İlerleme panosu (2026-11-28)

| Aşama | Faz | Ağırlık | İlerleme | Katkı |
|---|---|---:|---:|---:|
| **A Temel** | F00 Kurulum | 3 | %100 | 3,0 |
| | F01 Photon Fusion (ağ) | 5 | %90 | 4,5 |
| **B Çekirdek oynanış** | F02 Karakter hissi | 4 | %80 | 3,2 |
| | F03 Tut-fırlat | 4 | %85 | 3,4 |
| | F04 Maç çerçevesi | 5 | %90 | 4,5 |
| **C MVP içerik** | F05 İtiş Ringi | 3 | %85 | 2,6 |
| | F06 Çöken Zemin | 3 | %80 | 2,4 |
| | F07 Sıcak Bomba | 3 | %80 | 2,4 |
| | F08 Botlar | 4 | %70 | 2,8 |
| **D Oynanabilir kabuk** | F09 Arayüz | 6 | %20 | 1,2 |
| | F10 Yerelleştirme + ayarlar | 3 | %15 | 0,5 |
| **E Kimlik ve görsel** | F14 Kimlik, sanat yönü, asset planı 🆕 | 3 | %0 | 0 |
| | F11 Görsel/ses cila | 8 | %0 | 0 |
| | F12 Modüler karakter | 5 | %0 | 0 |
| **F İçerik ve deneyim** | F15 Yeni mini oyunlar 🆕 | 10 | %0 | 0 |
| | F16 İlerleme ve kayıt 🆕 | 4 | %0 | 0 |
| | F17 Eğitim ve erişilebilirlik 🆕 | 3 | %0 | 0 |
| | F18 Yerel oyun + Remote Play 🆕 | 3 | %5 | 0,2 |
| **G Ticari hazırlık** | F19 Online altyapı ölçekleme 🆕 | 4 | %0 | 0 |
| | F20 Steamworks entegrasyonu 🆕 | 3 | %0 | 0 |
| | F21 Pazarlama ve topluluk 🆕 | 4 | %0 | 0 |
| | F22 Hukuk, mali, ticari 🆕 | 2 | %0 | 0 |
| **H Kalite ve yayın** | F13 Test, optimizasyon, yayın adayı | 6 | %0 | 0 |
| | F23 Yayın günü ve sonrası 🆕 | 2 | %0 | 0 |
| | **TOPLAM** | **100** | | **≈ %30** |

- **MVP'ye (F00-F10, ağırlık 43) göre:** 30,5 / 43 ≈ **%71** (2026-11-28: F06/F07 ağda, ağ lobisi, oda kuralları, bot yol bulma, tanıtım metinleri, tut-fırlat uç durumları).
- **Steam'de ticari yayına göre:** **≈ %30**. Bu, önceki "%30-35" tahmininden düşük. Nedeni ilerlemenin gerilemesi değil,
  yayın kapsamının büyümesi: yeni mini oyunlar, Steam özellikleri, pazarlama ve hukuk işleri plana eklendi.

---

## 2. Çalışma sırası ve kilometre taşları

```
A Temel ─► B Çekirdek ─► C MVP içerik ─► D Kabuk ══► M2 MVP (iç alfa)
                                                    │
                     E Kimlik + görsel (F14→F11→F12) ══► M3 Görsel dilim ──► Steam sayfası açılır (F21 başlar)
                                                    │
         F İçerik (F15, F16, F17, F18) + G (F19, F20) ══► M4 Beta (içerik tamam) ──► M5 Demo / Next Fest
                                                    │
                                H Kalite (F13) ══► M6 Yayın adayı ══► M7 YAYIN ──► M8 Yayın sonrası (F23)
Paralel izler: F22 Hukuk (M3'ten itibaren) · F21 Pazarlama (M3'ten itibaren, sürekli)
```

| Taş | Adı | Etiket | Hangi fazlar bitmiş olmalı | Çıkış kapısı (hepsi ✅ olmadan geçilmez) |
|---|---|---|---|---|
| **M1** | Ağ çekirdeği | `v0.4` | F00-F04 | 2-4 oyuncu, 120 ms gecikmede akıcı; tut-fırlat iki ekranda aynı; boş arenayla tam maç döngüsü; `main`'e birleşmiş |
| **M2** | **MVP / iç alfa** | `v0.10` | F05-F10 | 3 mini oyun online + botlu, TR/EN, menüden finale gamepad ile; arkadaşla internet üzerinden 1 saat sorunsuz |
| **M3** | Görsel dilim | `v0.12` | F14, F11, F12 | 3 mini oyun son görsel kalitede; oyunun adı/logosu belli; mağaza için ekran görüntüsü alınabilir |
| **M4** | Beta (içerik tamam) | `v0.18` | F15-F19 | Yayındaki tüm mini oyunlar var; ilerleme, eğitim, erişilebilirlik, hızlı eşleşme çalışıyor |
| **M5** | Demo / Next Fest | `v0.20-demo` | F20 + F13'ün demo kısmı | Steam demosu yayında; çökme oranı düşük; geri bildirim toplanıyor |
| **M6** | Yayın adayı | `v1.0-rc1` | F13, F21, F22 | Kritik hata yok; 60 FPS; Steam incelemesi geçti; yasal metinler hazır |
| **M7** | **YAYIN** | `v1.0` | — | Mağaza "Yayınla" düğmesi 👤 |
| **M8** | Yayın sonrası | `v1.x` | F23 | İlk 30 günün yamaları, ilk içerik güncellemesi |

---

## 3. Açık kararlar (❓ proje sahibinin)

Bunlar planın bazı kısımlarını değiştirir. Karar verilince `docs/kararlar/` altına tarihli kayıt yazılır.

| # | Karar | Seçenekler / önerim | Ne zamana kadar | Etkilediği faz |
|---|---|---|---|---|
| K1 | **Gelir modeli** — ⏸️ **ERTELENDİ (2026-11-28, 👤):** "Öncelik oyunu tam profesyonel çıkarmak; yayında ne yapacağımız en son kararlaştırılır." Şimdilik vizyon geçerli: *ücretsiz + kozmetik*. Kod **iki yola da açık** kurulur: kozmetik kilidi `IUnlockProvider` arkasında, satış kodu F20.5'e kadar yazılmaz. Seçenekler: ücretsiz + kozmetik / ücretli + isteğe bağlı kozmetik | **F22 başında** (M6'dan önce; mali müşavir görüşmesiyle birlikte) | F16, F20.5, F22 |
| K2 | Oyunun adı + karakter teması | Vizyon 14.1-14.2 | F14 başında | F12, F14, F21 |
| K3 | Yayındaki mini oyun sayısı | Önerim **10-12** (3 tanesi tam satış için az) | F15 başında | F15 |
| K4 | Kostümler nasıl kazanılır | Seviye ile / oyun içi para ile / satın alma ile (K1'e bağlı) | F16 başında | F12, F16 |
| K5 | Yerel oyun yayından önce mi? | Önerim **evet**: Steam "Remote Play Together" ile tek kopya oyunu arkadaşlar internetten birlikte oynayabilir. Parti oyunları için büyük artı | F18 başında | F18 |
| K6 | Ek diller | Yayında TR + EN; sonra DE, FR, ES, PT-BR, RU, ZH… (çeviri 💰) | F21 başında | F10, F21 |
| K7 | Erken Erişim mi, tam yayın mı | Erken Erişim: daha erken gelir ve geri bildirim, ama ilk izlenim riski var | M4 | F21, F23 |
| K8 | Steam Deck desteği | Önerim evet (gamepad zaten var) | F17 | F13, F17 |
| K9 | Hızlı eşleşme (açık oda) | Önerim evet: oda kodu yalnızca arkadaş grupları için yeterli | F19 başında | F19 |
| K10 | Çökme raporu ve analitik aracı | Gizliliğe uygun, ücretsiz katmanı olan bir araç (KVKK/GDPR uyumlu, oyuncu onaylı) | F19 | F19, F22 |
| K11 | Toplam bütçe | Asset, ses, Steam 100 USD, Photon planı, çeviri, fragman, hukuk → Bölüm 6 | F14 | hepsi |

---

## 4. Tüm aşamalar, fazlar, iş paketleri ve görevler

### AŞAMA A — TEMEL (ağırlık 8)

#### F00 Kurulum ✅ (3)
Bitti (2026-11-24, `v0.0-faz00`).

#### F01 Photon Fusion — ağ 🔶 %90 (5)
**Bitti tanımı:** 2-4 pencerede aynı odaya kodla girilir, herkes birbirini akıcı görür, host çıkınca herkes menüye döner.
- **F01.1 Ağ temeli** ✅: oda kur/katıl (6 haneli kod), ağ girdisi, ağ karakteri, KCC + NetworkRigidbody (geçici karar), "Ayrıl" düğmesi.
- **F01.2 Son testler** (👤 en sona bırakıldı)
  - ☐ MPPM 2 oyuncu: KCC turu ve CharacterController turu, 120 ms + %1 kayıp
  - ☐ 3-4 oyuncu; "Ayrıl" ağda; host çıkınca herkes menüye dönüyor
  - ☐ Ağ fizik kararını "kesin" yap → deneme (`Spike`) kodunu kalıcı klasöre taşı → seçilmeyen yöntemi sil
- **F01.3 Gerçek internet testi**
  - ☐ Basit Windows build → arkadaşla farklı evlerden oda kur/katıl (👤)
- **F01.4 Dal düzeni ve kapanış**
  - ☐ Zincir dalların (`faz-01` → … → `faz-08` → `faz-01b-fusion`) `main`'e nasıl birleşeceğine karar (önerim: tek PR, sonra her faz için ayrı etiket)
  - ☐ PR → `main`, etiket `v0.1-faz01` (👤 onay)

### AŞAMA B — ÇEKİRDEK OYNANIŞ (ağırlık 13) → **M1**

#### F02 Karakter hissi 🔶 %80 (4)
- **F02.1** ✅ KCC gövdesi, Cinemachine eğik kamera, `CharacterVisual` (öne eğilme)
- **F02.2 His ayarı**
  - ☐ Test parkurunda 10 dk oyna → hız, ivme, kayganlık, zıplama yüksekliği ve havada kontrol sayılarını ayarla (👤 yorum)
  - ☐ 120 ms gecikmede his korunuyor mu
  - ☑ Ayar değerleri ScriptableObject'lerde: `DefaultMovement` (hareket, zıplama, savrulma kilidi) ve `DefaultGrabThrow`
    (tutma, fırlatma, taşıma yüksekliği, taşırken hız, kurtulma itişi); kod değişmeden Inspector'dan ayarlanır
- **F02.3 Temizlik**
  - ☐ Kullanılmayan CharacterController karakterini ve `SpikePusher`'ı kaldır (F01.2 kararından sonra)

#### F03 Tut-fırlat 🔶 %85 (4)
- **F03.1** ✅ `GrabbableProp`, oyuncu tut/fırlat/kurtul, uçuş, sersemleme, güç halkası
- **F03.2 Gecikmeye dayanıklılık**
  - ☐ Gecikme telafili tutma (`LagCompensation` + Hitbox): yüksek ping'deki oyuncu "tuttum sandım ama tutmadım" yaşamasın
  - ☐ 2-4 oyunculu gecikme testi
- **F03.3 Uç durumlar**
  - ☑ İki oyuncu aynı anda birbirini tutarsa: host sırayla işler, ilk işlenen tutar; tutulan tutmaya başlayamaz
  - ☑ Fırlatılan oyuncu duvara/engele çarparsa: duvara doğru hız silinir, duvar boyunca kayar (`ThrowMath.RemoveBlocked`)
  - ☑ Tutan oyuncu tutarken düşer ya da elenirse: karakter kalkınca tutulan serbest kalır (ortak yok → Normal)
  - ☑ Tutulan oyuncu ring dışına taşınırsa: tutanın başında taşınır; tutan düşerse ikisi aynı adımda elenir, kenarda bırakılan düşer
  - ☑ Her durum için EditMode testi (GrabRulesTests, 358/358; ağda deneme son testlerde 👤)

#### F04 Maç çerçevesi 🔶 %90 (5)
- **F04.1** ✅ `MatchManager`, `MinigameBase`, Boş Arena, puanlama, final düellosu, bot girdisi, kopunca bot devralma
- **F04.2 Ağ lobisi** (F04 Adım 7)
  - ☑ Oda sahibi tur sayısını (5/10/15) ve bot zorluğunu seçer, isteğe bağlı botla doldurur; istekler host'a gider (RPC)
  - ☑ Herkes "Hazır" deyince maç başlar; `LobbyScreen` ağa bağlandı (`NetworkLobbyView/Presenter`), geçici "Maçı Başlat" kaldırıldı
    (istemciden istek gönderme 2 oyunculu testte denenecek 👤)
- **F04.3 Maç kuralları**
  - ☑ Mini oyun rastgele seçilir; hepsi oynanmadan aynısı tekrar gelmez (`MinigameSelector` torbası; maç listesinde 3 oyun)
  - ☑ Maç sürerken odaya katılımı kapat (host `SessionInfo.IsOpen`; "Bu odada maç sürüyor" mesajı); oda doluysa (4) "oda dolu" mesajı
  - ☑ Sürüm uyumsuzluğu: Photon `AppVersion` = oyun sürümü (`Application.version`); farklı sürüm odayı bulamaz, mesajda sürüm ipucu
    (iki kural da gerçek Photon odasında 2 oyuncuyla son testlerde denenecek 👤)
- **F04.4 Testler** (👤 son testler)
  - ☐ 2 oyunculu MPPM: kopunca bot devralma, host ayrılması

### AŞAMA C — MVP İÇERİK (ağırlık 13)

> **Her mini oyun için standart iş hattı (F15'te de aynı):** ① tasarım kartı → ② kurallar + EditMode testleri → ③ gri kutu harita →
> ④ ağ sürümü → ⑤ bot beyni → ⑥ oyun testi + denge → ⑦ tanıtım metni (TR/EN) → ⑧ görsel (F11) → ⑨ ses (F11) → ⑩ önizleme sahnesini sil.

#### F05 İtiş Ringi 🔶 %85 (3)
- ✅ ①-⑤, elenme yazısı, izleyici Target Group
- ☐ ⑥ Denge: ring küçülme hızı, tur süresi, ani ölüm (karar #2, 👤 oyna ve yorum yap)
- ☑ ⑦ Tanıtım kartı metni (TR/EN; ani ölüm ve kurtulma eklendi) · ☑ ⑩ önizleme ve yerel deneme sahneleri silindi (2026-11-30; testler gerçek sahneye taşındı)

#### F06 Çöken Zemin 🔶 %80 (3)
- ✅ ① ② ③ (yerel), Kolay/Orta/Zor `FloorBot`
- **F06.4 Ağ sürümü**
  - ☑ Karo durumları ağda tek dizi olarak eşlenir (karo başına titreme tick'i, `[Networked] NetworkArray<int>`)
  - ☑ `CokenZeminMinigame : MinigameBase`, ağ sahnesi, Build listesi, maç listesine ekleme (eski sahne testler için `CokenZemin_Preview`)
  - ☑ Titreme → 1 sn → çökme herkeste aynı anda (tick'ten hesaplanır; tek kişilik MCP testi geçti, 2 oyunculu test son testlerde 👤)
- ☑ **F06.5** `FloorBot`'u ağ karakterine bağla (üst kattan düşen alt katta devam ediyor, en alttan düşen eleniyor)
- ☐ **F06.6** Oyun testi: rakibi çökecek karoya fırlatma taktiği çalışıyor mu; tur süresi (karar #3); çok katlı olsun mu (❓)
- ☑ ⑦ tanıtım metni (TR/EN; titreyen karoya fırlatma taktiği eklendi) · ☑ ⑩ (önizleme silindi)

#### F07 Sıcak Bomba 🔶 %80 (3)
- ✅ ① ② (yerel), `BombBot`
- **F07.3** ☑ Küçük, engelli arena (gri kutu, 4 sütun; duvarların çarpışması görünmez biçimde 6 m, fırlatılan arenadan çıkmasın)
- **F07.4 Ağ sürümü**
  - ☑ Bomba ağda; gizli süre yalnızca host'ta (ağa yalnızca tutan, serbest bomba konumu, 0-3 tehlike gider).
    Not: bomba ayrı NetworkObject/NetworkRigidbody değil, `SicakBombaMinigame`'in ağ durumu; fırlatılınca basit yay çizer.
  - ☑ Aktarım: çarpma ve fırlatma (taşıyanın Tut tuşu fırlatır, taşıyan %10 hızlı); patlayınca eleme, yeni bomba, son kalan kazanır
  - ☑ Hızlanan kırmızı yanıp sönme · ☐ yer tutucu "tik tak" sesi (F11 ses işiyle)
- ☑ **F07.5** `BombBot`'u ağ karakterine bağla · ☐ ⑥ oyun testi · ☑ ⑦ tanıtım metni (TR/EN; Tut tuşunun iki işi, yerden kapma) · ☑ ⑩ (önizleme silindi)

#### F08 Botlar 🔶 %50 (4)
- ✅ Zorluk seviyeleri, otomatik bot maçları, üç mini oyunun botları ağda
- ☑ **F08.1** NavMesh pişirme (AI Navigation) ve engel dolaşma: Sıcak Bomba arenasında `NavMeshSurface` (Humanoid), host `NavMesh.CalculatePath`
  ile bir sonraki köşeyi `BombBot`'a verir (bot NavMeshAgent kullanmaz). Ölçüm: 57 bot-saniyede sütun dibinde takılma 0,5 sn.
  (İtiş Ringi'nde engel yok; Çöken Zemin `FloorBot` karo ızgarasını kendisi okur.)
- ☐ **F08.2** 3 oyun × 3 zorluk ayarı: Kolay yeni başlayana keyifli, Zor deneyimliyi zorlasın
- ☑ **F08.3** Bot isimleri çeviri tablosundan (`match.bot_name` "Bot {0}"); insan gibi hatalar zorlukta hazır (tepki gecikmesi + sapma,
  nişan hatası, hata olasılığı). Komik bot isimleri tema kararına bağlı → F14.
- ☐ **F08.4** 1 insan + 3 bot, 15 turluk tam maç sorunsuz (2026-11-28 MCP ile başlatıldı, sonucu beklenmedi; son testlerde 👤)

### AŞAMA D — OYNANABİLİR KABUK (ağırlık 9) → **M2 MVP**

#### F09 Arayüz 🔶 %20 (6)
Bu fazda ekranlar **işlevsel** yapılır. Görsel kaplama F11.7'de gelir.
- ☑ F09.1 Ekran yöneticisi (`ScreenStack` + `UIScreen` + `UIScreenManager`: aç, geri = Esc/B, kök), `UITheme` (renk/boyut tek yerde),
  ortak prefab'lar `UI/Common/` (UIPanel, UIButton, UITitle, UIBodyText; `UIThemed` ile boyanır). İlk ekranlar F09.3'te bağlanır.
- ☑ F09.2 Türkçe destekli font: **Nunito Bold** (OFL 1.1, `docs/lisanslar.md`) + **sabit atlas** (140 karakter: ASCII, Türkçe, işaretler,
  çeviri tablolarının tüm karakterleri); TMP varsayılanı Nunito, yedek LiberationSans; mevcut ekranlar Nunito'ya geçti
- ☑ F09.3 Ana menü (Oda Kur, Odaya Katıl kod ekranı, Botlarla Oyna, Çıkış) `UIScreenManager` ile; geliştirici menüsünün yerine (`UI/MainMenu`, `MainMenuConnector`, sahne `DevLobby`)
- ☑ F09.4 Lobi: renkli oyuncu kartları (hazır = yeşil), oda kodu + Kopyala, sahip ayarları (tur, bot), hazır durumu (`LobbyScreen`; ağda 2 oyunculu görsel deneme 👤)
- ☑ F09.5 Mini oyun tanıtımı (ad, kural, kontrol, kalan süre şeridi) + 3-2-1 (sayı büyük gelip iner, oyun başlarken "Başla!") · ☑ F09.6 Tur sonucu (satırlar sondan başa gelir, puan sayar) + skor tablosu (eski sıra → puan sayar → yeni sıraya geçer; `ListAnimation`, `MatchFlowScreens`) — **derleme/test 👤 editörde doğrulanmadı**
- ☑ F09.7 Final kürsüsü: ilk üç sıra yükselen renkli bloklar (ad + puan), kazananın üstünde konfeti yağmuru, 4. sıra listede; Tekrar Oyna / Lobiye Dön altında (`FinalPodium`). **Karar:** ayrı sahne yerine aynı tuvalde koddan kurulan arayüz (ağ sahne geçişi karmaşıklaşmasın, iki tuval kopyası değişmesin)
- ☑ F09.8 İzleyici modu: Sol/Sağ (LB/RB) oyuncu değiştirir, Yukarı ortak görünüm (`SpectatorSelector`, `SpectatorTargetGroup`, girdi eylemleri `Spectate*`); "İzleniyor: X" + tuş ipucu ekranda. MCP ile denendi (kamera bota geçti); gerçek tuşla 👤
- ☑ F09.9 Oyun içi HUD: karakter başında oyuncu renginde isim etiketi (`PlayerNameTag`), sol üstte kalan süre (son 10 sn kırmızı + atar; `MinigameBase.RemainingSeconds` ağda herkeste aynı), güç halkası zaten vardı
- ☑ F09.10 Duraklatma menüsü (`PauseMenu` + `PauseMenuFlow`): Esc/B → Devam / Odadan Çık; "Ayrıl" düğmesi ve menü çıkmadan önce onay sorar (host'a "oda kapanır" uyarısı); oyun durmaz
- ☑ F09.11 Hata penceresi (`MessageDialog`, "Bir sorun var" + "Tamam"): oda bulunamadı/sürüm farklı (Photon ikisini ayırmaz, mesaj ikisini birden söyler), oda dolu, maç sürüyor, bağlantı koptu, host ayrıldı
- 🔶 F09.12 Gamepad turu: ilk seçili düğmeler ve gezinme otomatik denetlendi (menü, kod ekranı, lobi, final, duraklatma, hata penceresi) · 👤 gerçek gamepad ile tam tur · **bilinen boşluk:** "Odaya Katıl" kod girişi klavye ister (gamepad için sayı seçici ileride)

#### F10 Yerelleştirme + ayarlar 🔶 %15 (3)
- ✅ Localization paketi ve TR/EN tablo iskeleti (Faz 0)
- ☑ F10.1 Koda gömülü metin taraması: sahne/prefab/kodda oyuncuya görünen gömülü metin kalmadı; tüm yeni metinler tablolarda. Tablo testleri (anahtar var mı, her dilde dolu mu) + PlayMode testi her dilde tüm maç ekranlarında çevrilmemiş anahtar var mı diye bakar. (Smart String adlı yer tutucu {place} yerine {0} kullanılıyor; adlandırma gerekirse sonra)
- ☑ F10.2 Dil seçimi (Ayarlar'da Dil: Türkçe/English) + ilk açılışta sistem diline göre otomatik (Türkçe sistem → TR, diğerleri EN; `LanguageSelector`, `GameSettings`)
- ☑ F10.3 Ayar kayıt sistemi (`SettingsData` + `SettingsStore`, `persistentDataPath/settings.json`, atomik yazma, bozuk dosyada varsayılan)
- ☑ F10.4 Ayarlar ekranı (`SettingsMenu`; ana menüde Ayarlar düğmesi + duraklatma menüsünde): genel/müzik/efekt ses (şimdilik yalnızca genel ses uygulanır, müzik/efekt ayrımı F11 ses sistemiyle), tam ekran, V-Sync, kalite, çözünürlük
- ☑ F10.5 Tuş atama (klavye: hareket 4 yön, zıpla, tut; gamepad: zıpla, tut; varsayılana dön). Ayar dosyasına yazılır, oyuncunun girdisi anında güncellenir · 👤 gerçek tuşla atama denemesi (otomatik test edilemedi)
- 🔶 F10.6 **MVP kontrolü:** iki dilde tüm ekranlar otomatik denetlendi (PlayMode) · 👤 iki dilde gerçek tam maç (1 insan + 3 bot; 4 insan MPPM) → etiket `v0.10` = **M2** (etiket/birleştirme onayınla)

### AŞAMA E — KİMLİK VE GÖRSEL (ağırlık 16) → **M3 Görsel dilim**

#### F14 Kimlik, sanat yönü, asset planı 🆕 ⬜ (3)
Görsel işe başlamadan önce "neyi, nereden, kaça" alacağımızı belirler. Böylece para ve zaman boşa gitmez.
- **F14.1 Kimlik** (👤)
  - ☐ Karakter teması (K2) ve oyunun adı
  - ☐ Ad kontrolü: Steam'de aynı adda oyun var mı, marka sicilinde (TÜRKPATENT/EUIPO) kayıtlı mı, alan adı ve sosyal medya adları boş mu
  - ☐ Logo: önce geçici, M3'te son hali (kendin / tasarımcı 💰)
- **F14.2 Sanat yönü belgesi** (`docs/kararlar/sanat_yonu.md`)
  - ☐ Renk paleti (pastel + doygun), oyuncu renkleri (renk körü dostu, bkz. F17), ışık, malzeme ("vinil oyuncak")
  - ☐ Şekil dili, ölçek kuralları (karakter boyu, kapı/engel boyu), poligon ve doku bütçesi
  - ☐ Hedef görüntü panosu (`docs/referans/`): yalnızca ilham, kopyalama yok
- **F14.3 Asset stratejisi**
  - ☐ Parça listesi: karakter gövdesi, kostüm parçaları, 3 harita dekoru, efektler, arayüz simgeleri, sesler, müzik
  - ☐ Her parça için kaynak kararı: satın al (Asset Store 💰) / yaptır (tasarımcı 💰) / kendimiz yapalım
  - ☐ Asset Store aday listesi: fiyat, lisans, **URP uyumu**, stile uyum. Tutarlı görünüm için olabildiğince **tek stil ailesinden** alınır
  - ☐ **Lisans defteri** `docs/lisanslar.md`: her asset/font/ses için kaynak, lisans türü, fiyat, tarih. Ticari satışta şart
  - ☐ Bütçe tablosu (K11) 👤 onayı → alımlar 👤 yapar

#### F11 Görsel/ses cila 🔶 %70 (8)
Oynanış kodu değişmez; görsel katman ayrıdır.
- **F11.1 Görüntü altyapısı**
  - ☐ Toon shader (karakter + çevre), kenar çizgisi (renderer feature), post-processing profilleri
  - ☑ `PC_RPAsset` Volume Profile düzeltmesi (HATIRLATMALAR #5): yeni `KaosPostFX` profili (hafif parlama, nötr ton eşleme, biraz canlı renk, hafif köşe kararması) PC ve Mobile URP ayarlarına bağlandı (2026-12-01)
  - 🔶 Işık ve ortam (2026-12-01): tüm sahnelerde pastel gökyüzü (`PastelSky`, Unity'nin yerleşik Procedural gökyüzü), üç renkli ortam ışığı, uzağı yumuşatan sis, sıcak beyaz yumuşak gölgeli güneş; kameralarda efektler açık · ☐ ışık pişirme, gölge kalitesi ayarı (F13 performans ile)
- **F11.2 Asset'leri yerleştirme**
  - ☐ Satın alınan paketleri içe aktarma, URP'ye çevirme (`migrate-birp-to-urp`), ortak materyal
  - 🔶 (2026-12-01) geçici KayKit Platformer (CC0) dekoru tüm arenalarda: duvarlı arenalarda platform zemini + korkuluk + köşe bayrakları, Sıcak Bomba'da renkli sütunlar ve gerçek bomba modeli, yuvarlak arenalara pastel zemin, hepsinin çevresinde uzakta süzülen renkli platformlar; çarpışmalar hiç değişmedi (yalnızca görüntü, `Decor_KayKit` nesnesi) · ☐ gökyüzü/ışık (F11.1), İtiş Ringi ve Çöken Zemin karolarının kendi görünümü
- **F11.3 Oyun hissi**
  - ☑ (2026-12-01) Ekran sarsıntısı (`ShakeModel` + Cinemachine eklentisi `ScreenShakeExtension`): fırlatılınca, yere çarpınca, tutulunca, fırlatınca ve elenince; kendi karakterin belirgin, yakındakiler hafif; "Hareketi azalt" açıksa kapalı · vuruşta kısa donma (yalnızca animasyon, 0,08 sn) · basılıp uzama zaten vardı (`CharacterVisual`: zıplama/iniş)
  - ☐ Önemli anlarda görsel ağır çekim (`Time.timeScale` kullanılmaz, ağ bozulur)
- **F11.4 Efektler:** ☑ (2026-12-01) `VfxService` (dosyasız, koddan parçacık sistemleri): zıplama/iniş tozu, çarpma yıldızları, tutma parıltısı, elenme parçacıkları (oyuncu renginde), Sıcak Bomba patlaması (ateş + duman + sarsıntı), Çöken Zemin karo çöküş tozu; Hareketi azalt açıksa parçacık yarıya iner · konfeti zaten vardı (final kürsüsü)
- **F11.5 Animasyon:** 🔶 (2026-12-01) geçici KayKit karakterleri (CC0) oyunda: koltuğa göre model (şövalye, büyücü, hırsız, barbar; Kalabalık'ta herkes kapüşonlu ve gri), ayak altında oyuncu rengi halkası; animasyonlar: durma/yürüme/koşma karışımı, havada, tutulunca yatık, fırlatılınca darbe, sersemleme, fırlatma (`CharacterModelView`, `CharacterAnimationRules`, `KaosCharacter.controller`) · ☑ (2026-12-01) tutarken kollar öne (yalnızca kol katmanı, `ArmsMask`), tur birincisi sonuç ekranında sevinç dansı (`Cheering`) · ☑ karakter F12 kostüm sistemiyle (KAOS + KayKit teması, karar 2026-12-01) · ☐ elenme animasyonu (karakter hemen kalkıyor; yerine parçacık var)
- **F11.6 Ses**
  - ☑ (2026-12-01) Ses düzeyleri: genel ses `AudioListener`'da, müzik ve efekt `AudioService` kaynaklarında (kodla Audio Mixer dosyası güvenilir kurulamadığı için mixer yerine; kaydırıcılar anında etkiler)
  - ☑ (2026-12-01) Kenney CC0 efektleri (arayüz, zıplama/iniş, tutma/fırlatma, çarpma, sersemleme, elenme, 3-2-1/Başla, tur sonu, zafer, bomba tik-tak/patlama, karo, satın alma, ödül) + 5 CC0 müzik (menü, lobi, maçta oyuna göre 3 parça; `MatchAudio` seçer); lisanslar `docs/lisanslar.md`
  - ☑ Efektler mono + açılışta çözülür, müzik akışla (Vorbis); konumlu efektler kameraya uzaklıkla kısılır
  - ☐ Mini oyuna özel sesler (Yankı, Kara Delik, Kutuplar...) ve ayak sesi
- **F11.7 Arayüz görsel kaplaması:** ☑ (2026-12-01) ana menü yeniden düzenlendi (üst üste binmiş 6 düğme hatası düzeltildi, sol sütun + gamepad gezinmesi) ve sağda kostümlü karakterlerle 3B sahne (`MenuDiorama`) · ☑ kostüm dolabı ekranı (3B önizlemeli) · ☑ ödül bildirimi (+XP · +altın, seviye, açılan kostüm) · ☐ panel/simge stili, ekran geçiş animasyonları
- **F11.8 Kontrol:** ☐ 60 FPS korunuyor · ☐ 👤 "vizyondaki tarza yakın" onayı

#### F12 Modüler karakter 🔶 %85 (5)
- ☑ F12.1 Model kuralları: KayKit Rig_Medium iskeleti ortak; el yuvaları `handslot.r/l`; başlık/sırt parçaları ad sonekinden tanınır (`_Hat`, `_Helmet`, `_Cape`...)
- ☑ F12.2 Veri yapıları (`CosmeticItem`, `CosmeticCatalog` → `Resources/CosmeticCatalog`, `CharacterLoadout` 5 yuva × 6 bit tek tamsayı)
- ☑ F12.3 Takma sistemi (`CharacterAppearance`): başka karakterin başlık/pelerini kemik adlarıyla aktarılır; el nesneleri yuvaya takılır; çarpışma kutuları silinir
- ☐ F12.4 Yüz ifadeleri: KayKit modellerinde yüz iskeleti/doku seti yok; kalıcı karakter (F14) gelince
- ☑ F12.5 Ağda eşleme: `MatchManager` oyuncu kimliği → kostüm paketi (NetworkDictionary); herkes kendi kostümünü yollar, host yalnızca katalog sınırına çeker; botlara rastgele kostüm. Geç katılan sözlüğü hazır alır (2 bilgisayarlı deneme 👤)
- ☑ F12.6 Kostüm dolabı: ana menü ve duraklatma menüsünde (lobide de değiştirilebilir), dönen 3B önizleme, yerel kayıt (profil v2)
- ☑ F12.7 Kilitler (karar 2026-12-01 #5): ücretsiz, seviye, oyun içi altın (tur/maç kazandırır, yalnızca botlarla yarısı), mağaza (`Premium`, 'Yakında'; Steam ile F20.5)
- ☑ F12.8 Başlangıç seti: 41 parça (6 karakter, 6 başlık, 8 sırt, 10 sağ el, 11 sol el); fiyat/seviye dengesi oyuncu geri bildirimiyle ayarlanacak 👤

### AŞAMA F — İÇERİK VE OYUNCU DENEYİMİ (ağırlık 20) → **M4 Beta**

#### F15 Yeni mini oyunlar 🆕 ⬜ (10)
Satılan bir parti oyununun en önemli değeri **çeşitliliktir**. Hedef: K3 kararına göre toplam 10-12 mini oyun.
- **F15.1 Çerçeveyi genişletme**
  - ☑ Elemeli olmayan, **puanlı** mini oyun desteği (Gizli Av, Kalabalık; `RankingCalculator.FromGroups`, ek çerçeve gerekmedi)
  - ☑ Oyuncu sayısına uygunluk (2026-11-30): seçici turun oyuncu sayısına uymayan oyunu atlar (`MinigameDefinition.MinPlayers/MaxPlayers`,
    `MatchFlow.MinigameFilter`, `MinigameSelector.Next(allowed)`; atlanan torbada kalır). Gizli Av artık 3-4 → 2 kişilik düelloda çıkmaz.
    Seçim ağırlığı yapılmadı (torba zaten eşit dağıtıyor; gerekirse sonra)
  - ☑ Lobide mini oyun listesi ayarı (2026-11-30): kural + ağ hazır (`LobbyState.TrySetMinigameEnabled`, son açık oyun kapatılamaz;
    `MatchManager.RPC_ToggleMinigame`, `[Networked] LobbyDisabledMinigames`); `LobbyScreen` düğmeleri koddan kurar;
    lobide "Oyunlar (açık/toplam)" + 3 sütunlu düğme ızgarası (MatchManager prefab'ı). MCP ile denendi (2 oyun kapatıldı → 4/6, gri)
- **İlk dalga (2026-11-30, proje sahibi seçti; kartlar `F15_YENI_MINI_OYUNLAR.md`):** ☑ **Yankı** (hayalet kopyalar; ①-⑤ + ⑦; sahne `Yanki`), ☑ **Gizli Av** (gizli hedef, puanlı; ①-⑤ + ⑦; sahne `GizliAv`), ☑ **Kalabalık** (NPC kalabalığı, puanlı; ①-⑤ + ⑦; sahne `Kalabalik`) — üçü de maç listesinde, bot beyinli, TR/EN metinli, EditMode testli; ağda tek kişilik+bot MCP denemesi yapıldı · ☐ ⑥ denge (süreler, hız, puanlar) 👤 oyna ve yorum yap · ☐ ⑧-⑩ görsel/ses/önizleme.
  **İkinci dalga (2026-11-30, "hepsini kur"):** ☑ **Smaç!**, ☑ **Kaos Zemini**, ☑ **Kara Delik**, ☑ **Tahterevalli**, ☑ **Kutuplar** (her biri ①-⑤ + ⑦; kartlar `F15_YENI_MINI_OYUNLAR.md`; maç listesinde toplam 11 oyun) ve ☑ **Kaos Kuralları çarpanı** (lobide aç/kapa; Hızlı/Ağır/Çifte Puan turları). Hepsi bot beyinli, TR/EN metinli, EditMode testli, tek kişilik+bot MCP denemesinden geçti · ☐ ⑥ denge 👤 oyna ve yorum yap (özellikle bot isabeti: Smaç!/Kara Delik, tur süreleri çok kısa) · ☐ ⑧-⑩ görsel/ses/önizleme.
- **F15.2 Aday havuzu** (vizyon 7.4): Renk Kapma, Dönen Çubuk, Kral Tepesi, Yumurta Kapma, Mayın Tarlası, Yarış Parkuru, Hazine Kapma, Buz Pisti
  - ☐ Her aday için tasarım kartı (amaç, kural, sıralama, tut-fırlat nasıl kullanılıyor, harita) → 👤 seçer
  - ☐ Çeşitlilik kontrolü: eleme / puan / yarış / hayatta kalma türleri dengeli mi
- **F15.3-F15.11 Her yeni mini oyun = bir iş paketi**, standart iş hattıyla (①-⑩, Aşama C başı)
- **F15.12** İtiş Ringi'ne dönen engeller (vizyon 7.3 "Ek")
- **F15.13** Tüm oyunların birlikte dengesi: tur süreleri benzer mi, herhangi bir oyun hep aynı kişiyi mi kazandırıyor

#### F16 İlerleme ve kayıt 🆕 🔶 %80 (4)
- ☑ F16.1 Oyuncu profili + kayıt dosyası (2026-11-30): `ProfileData` (sürüm numaralı JSON, `profile.json`), `ProfileStore` (atomik yazma, `.bak` yedek, bozuk dosya `.bozuk` olarak kenara alınır, yedekten okur), `ProfileService`
- ☑ F16.2 Seviye/XP: `ProgressRules` (100 seviye; seviye başına +50 XP pahalılaşır; tur ve maç XP'si; yalnızca botlara karşı yarım XP), `ProfileRecorder` her turda ve finalde bu bilgisayarın oyuncusunu kaydeder (host'tan XP gelmez, yalnızca görünüş açar)
- 🔶 F16.3 Kostüm açma: `IUnlockProvider` + `LevelUnlockProvider` + `AllUnlockedProvider` hazır; hangi öğenin hangi seviyede açılacağı K4 kararı ve F12 kostümleriyle gelir
- ☑ F16.4 Kişisel istatistikler: Ayarlar'ın en üstündeki "Profil · Seviye N" sayfası (seviye, XP, maç/tur sayısı ve galibiyet, en uzun seri, en iyi 5 mini oyun). Seviye atlama bildirimi ve güzel arayüz F11.7'de
- ☐ F16.5 Steam Cloud ile yedekleme (F20 ile birlikte; dosya zaten tek ve sürümlü)

#### F17 Eğitim ve erişilebilirlik 🆕 🔶 %85 (3)
- ☑ F17.1 Antrenman (2026-11-30): ana menüde "Antrenman" → tek başına, maçsız `Antrenman` sahnesi (`TrainingSession`, `TrainingCourse`, `TrainingProgress`): kukla + 2 kutu + parlayan hedef halka;
  görev listesi: hareket et, zıpla, tut, fırlat, kuklayı halkaya fırlat (sırasız); bitince profile `tutorialDone`. MCP ile baştan sona denendi. **Eksik:** "kurtul" görevi (biri seni tutunca basarak kurtul) ve ilk açılışta otomatik önerme (👤 karar: zorunlu mu, öneri mi?)
- ☑ F17.2 Kontrol adları cihaza göre (`ControlGlyphs`): tanıtımdaki "Hareket: {0}. Zıpla: {1}. Tut: {2}" klavye tuşlarını (tuş atamasına uyar) ya da Xbox (A/X) / PlayStation (Çarpı/Kare) adlarını yazar; son kullanılan cihaz izlenir. Simge resimleri F11.7'de
- ☑ F17.3 Renk körü dostu renkler (Ayarlar > Erişilebilirlik): Okabe-Ito paleti (`PlayerPalette`) karakter, isim etiketi, lobi, podyum, Yankı hayaleti; renge ek olarak isim etiketinde koltuk numarası "[2]"
- ☑ F17.4 Hareketi azalt (yanıp sönme ve konfeti kapanır; sarsıntı F11.3'te bu ayara bağlanacak) + arayüz boyutu %80-150 (`UiScaleApplier`)
- ☑ F17.5 Hareketsizlik uyarısı: oyun sürerken 8 sn girdi yoksa kendi ekranında "Hareketsiz görünüyorsun, hareket et!" (ayardan kapatılır; bot, kilit, tutulma ve sersemlik sayılmaz)
- ☐ F17.6 Steam Deck uyumu (K8): okunabilir yazı, performans

#### F18 Yerel oyun + Remote Play Together 🆕 🔶 %65 (3)
- ✅ Girdi baştan oyuncu başına kuruldu
- ☑ F18.1 Aynı bilgisayarda 2-4 oyuncu (2026-11-30): ana menüde "Yerel Oyun"; lobide gamepad **A** (klavye **Space**) ile koltuğa oturulur, **Start** (klavye **Enter**) maçı başlatır
  (A/Space arayüz onayı olduğu için ayrı tuş; lobide seçili düğme boşaltılır). `LocalSeats` (koltuk kuralları, testli), `LocalDeviceInput` (cihazdan doğrudan girdi: sol çubuk/yön tuşları, A zıpla, X tut; klavye WASD/oklar, Space, E), `LocalPlayers`
- ☑ F18.2 Yerel maç: tek runner (Single); ek oyuncular (kimlik 2-4) girdi sahibi olmadan doğar, girdisini host cihazdan okur (botların yolu); lobide otomatik hazır; kamera tüm karakterleri kadrajlar (`SpectatorTargetGroup`).
  MCP'de sanal gamepad'lerle 3 oyunculu maç baştan sona denendi. **Eksik:** gerçek gamepad'lerle 👤 denemesi, tuş atama yerel oyuncularda varsayılan düzen, oyuncu ayrılınca koltuk boşalması (gamepad çıkarılınca girdi kesilir, karakter bot olmaz)
- ☐ F18.3 Karışık maç (yerel + online) yapılacak mı (❓; ek yerel oyuncu mekanizması host modunda da çalışır, yalnızca menüden açılmıyor)
- ☐ F18.4 Steam Remote Play Together testi (F20'den sonra)

### AŞAMA G — TİCARİ HAZIRLIK (ağırlık 13)

#### F19 Online altyapı ölçekleme 🆕 ⬜ (4)
Binlerce oyuncu = arkadaşı olmayanlar da oynayabilmeli, sistem kalabalığı kaldırabilmeli.
- **F19.1 Eşleşme**
  - ☑ Hızlı oyun (2026-11-30): ana menüde "Hızlı Oyun" → Photon `AutoHostOrClient`: açık oda varsa katılır, yoksa yeni açık oda kurar (lobi botlarla dolu gelir, sonradan gelen katılabilir). Kodlu arkadaş odaları artık görünmez (`IsVisible=false`), hızlı oyun oraya düşmez. Tek başına denendi (bölge `tr`'ye düştü, oda görünür); **iki bilgisayarın birbirini bulması 👤 MPPM testinde**
  - ☑ Bölge: Ayarlar'da "Hızlı oyun bölgesi" (Otomatik / Avrupa / Türkiye / ABD...). Kodlu odalar proje ayarındaki sabit bölgede (`eu`) kalır; bu seçim yalnızca hızlı oyunu etkiler
  - 🔶 Oda sahibi oyuncu atabilir ✅ (lobide insan oyuncu kartında "Çıkar"; çıkarılana "Oda sahibi seni odadan çıkardı" yazar; 2 oyunculu deneme 👤) · ☐ oyuncu adı küfür filtresi: oyuncular henüz özel ad girmiyor (Oyuncu N); Steam adı gelince (F20.4) yapılır
- **F19.2 Bağlantı dayanıklılığı**
  - ☐ Kopan oyuncu aynı maça geri dönebilir (bot ona yerini bırakır). **Tasarım (2026-12-01, uygulanmadı):** (1) cihaz başına kalıcı kimlik (PlayerPrefs GUID) Fusion `ConnectionToken` olarak gönderilir; (2) maç sırasında oda açık kalır, host `OnConnectRequest`'te yalnızca çıkmış oyuncunun jetonunu kabul eder, diğerlerine "maç sürüyor" der; (3) ağda "bağlantı numarası → oyuncu kimliği" eşlemesi (NetworkDictionary) tutulur, puan/koltuk/ekran/ilerleme her yerde bu kimliği kullanır (bugün `PlayerRef.PlayerId` doğrudan kullanılıyor: MatchManager, PlayerSpawner, sunucular, ProfileRecorder, LobbyView); (4) dönen oyuncuya botun oynattığı karakter `AssignInputAuthority` ile verilir. Büyük ve ağın her yerine dokunan bir değişiklik; 2 bilgisayarlı testle birlikte yapılmalı.
  - ☑ Host göçü kararı (2026-12-01 #4): yapılmaz; host çıkınca oda kapanır, diğerleri "Oda sahibi ayrıldı" mesajıyla menüye döner (zaten çalışıyordu)
- **F19.3 Kapasite ve maliyet** 💰
  - ☐ Photon CCU hesabı (aynı anda bağlı oyuncu): ücretsiz 100 CCU binlerce oyuncuya yetmez; güncel fiyatlar o gün doğrulanır
  - ☐ Bant genişliği ölçümü (oyuncu başına saatte kaç MB) → aylık maliyet tahmini
- **F19.4 Gözlem** (K10)
  - 🔶 Yerel hata günlüğü (2026-12-01, `ErrorLog`): her hata/istisna sürüm ve zamanla `%USERPROFILE%/AppData/LocalLow/KAOS Studio/KAOS/logs/errors.txt` dosyasına yazılır, internete bir şey gitmez · ☐ otomatik rapor servisi (K10, yayın öncesi)
  - ☐ Anonim, izinli analitik: hangi mini oyun ne kadar oynanıyor, maçlar nerede bırakılıyor
- **F19.5 Güvenlik:** ☑ kozmetik ve ilerleme host'tan gelmez (profil her oyuncunun kendi dosyasında; host kostüm paketini yalnızca katalog sınırına çeker; lobi istekleri gönderen kimliğiyle doğrulanıyor) · ☐ App ID: istemci oyunlarında App ID gizlenemez (Photon'da normaldir); korunma Photon panelinden (izinli bölgeler, CCU sınırı) yapılır 👤 · ☐ Mağaza kostümleri gelince sahiplik Steam'den doğrulanmalı (şu an elle düzenlenmiş profil kilitli parçayı kuşanamaz ama satın alınmış sayılabilir; altın tek oyunculu, avantaj vermez)

#### F20 Steamworks entegrasyonu 🆕 ⬜ (3)
(Eski F13 adım 6-7 buraya taşındı.)
- ☐ F20.1 Kütüphane seçimi (Steamworks.NET / Facepunch, gerekçeli karar kaydı) + başlatma + overlay
- ☐ F20.2 Arkadaş daveti → Photon odasına doğrudan katılma; Rich Presence ("Lobide", "Çöken Zemin oynuyor")
- ☐ F20.3 Başarımlar: 20-30 başarımlık liste tasarımı + kodlama
- ☐ F20.4 Steam Cloud (F16), Steam Input (gamepad'ler), Steam adı → oyuncu adı
- ☐ F20.5 Mağaza içi kozmetik (yalnızca K1 kozmetik satışı içerirse) 💰
- ☐ F20.6 Steam dalları (`beta`, `demo`) ve yükleme betiği

#### F21 Pazarlama ve topluluk 🆕 ⬜ (4) — M3'ten itibaren paralel
Steam'de görünürlük **istek listesine (wishlist)** bağlıdır. Sayfa yayından aylar önce açılmalıdır.
- **F21.1 Steam mağaza sayfası** ("Yakında")
  - ☐ Kapsül görselleri (tüm boyutlar), logo, ekran görüntüleri, kısa ve uzun açıklama (TR/EN), etiketler
  - ☐ Fragman (30-60 sn, ilk 5 saniyede kaos ve gülme anı) 💰 isteğe bağlı
  - ☐ Steam Direct ücreti (100 USD) ve Steamworks hesabı 💰 👤
- **F21.2 Topluluk**
  - ☐ Discord sunucusu, oyunun sosyal medya hesapları
  - ☐ Düzenli kısa klipler (komik fırlatma anları; parti oyunları kısa videoda iyi yayılır)
- **F21.3 Yayıncılar ve basın:** ☐ basın kiti · ☐ yayıncı/YouTuber listesi · ☐ anahtar dağıtımı
- **F21.4 Demo ve festival:** ☐ 2-3 mini oyunluk demo · ☐ Steam Next Fest başvurusu (M5)
- **F21.5 Yayın takvimi:** ☐ duyuru tarihleri, yayın günü, ilk indirim
- **F21.6 Ek diller** (K6) 💰

#### F22 Hukuk, mali, ticari 🆕 ⬜ (2) — M3'ten itibaren paralel
- ☐ F22.1 Mali müşavir: şirket/şahıs kaydı, Steam gelirinin vergilendirmesi, Steamworks vergi formu (vizyon 13) 👤
- ☐ F22.2 Fiyat ve bölgesel fiyatlandırma (K1)
- ☐ F22.3 Son kullanıcı sözleşmesi (EULA) + gizlilik politikası (KVKK/GDPR; analitik ve çökme raporu varsa şart)
- ☐ F22.4 Lisans denetimi: `docs/lisanslar.md` eksiksiz mi; font, müzik, asset ticari kullanıma uygun mu
- ☐ F22.5 Steam içerik/yaş anketi; marka tescili kararı (K2 sonrası)
- ☐ F22.6 Unity lisans koşulu: Unity Personal'ın gelir sınırı o gün kontrol edilir

### AŞAMA H — KALİTE VE YAYIN (ağırlık 8) → **M5, M6, M7, M8**

#### F13 Test, optimizasyon, yayın adayı ⬜ (6)
- **F13.1 Teknik borç**
  - ☐ **Unity yamasını yükselt** (HATIRLATMALAR #1, güvenlik; yayın build'inden önce şart) 👤 onay, ~10-15 GB
  - 🔶 Kullanılmayan deneme kodu, sahne ve asset temizliği: ✅ 3 önizleme sahnesi + 2 yerel deneme sahnesi + 5 DevTools betiği silindi (2026-11-30) · ☐ `Spike` klasörü ve CharacterController karakteri F01.2 kararından sonra
- **F13.2 Test**
  - ☐ Test matrisi: tüm mini oyunlar × 2/3/4 oyuncu × bot zorlukları × iki dil × klavye/gamepad
  - ☐ Otomatik testleri genişletme (EditMode + PlayMode)
  - ☐ Hata takibi: GitHub Issues etiketleri (`hata`, `kritik`, `his`)
- **F13.3 Performans**
  - ☐ Hedef: orta seviye PC'de 60 FPS, 4 oyuncu, 150 ms gecikmede oynanabilir
  - ☐ Bellek ve uzun oturum (2 saat oyunda yavaşlama olmuyor) · ☐ en düşük sistem gereksinimi ölçümü
- **F13.4 Oyun testleri**
  - ☐ Kapalı alfa (arkadaş grubu, M2 sonrası) → geri bildirim → Issues
  - ☐ Steam Playtest / açık beta (M4 sonrası)
- **F13.5 Build:** ☐ Windows IL2CPP build profili, sürüm numarası, simge, açılış ekranı
- **F13.6 Yayın adayı:** ☐ Steam build ve mağaza incelemesi (birkaç gün sürer) → `v1.0-rc1` = **M6**

#### F23 Yayın günü ve sonrası 🆕 ⬜ (2)
- ☐ F23.1 Yayın günü kontrol listesi (build, mağaza, fiyat, Discord duyurusu, sosyal medya)
- ☐ F23.2 Hızlı yama süreci: kritik hata 24-48 saatte düzeltilir
- ☐ F23.3 Oyuncu incelemelerine yanıt, Discord desteği
- ☐ F23.4 Yayın sonrası yol haritası: yeni mini oyunlar, sezonluk kostümler, etkinlikler, indirim takvimi
- ☐ F23.5 Metrik takibi: satış, iade oranı, eşzamanlı oyuncu, ortalama oyun süresi

---

## 5. Her fazda tekrarlanan işler (kalite kuralları)

| Kural | Ne demek |
|---|---|
| Test | Her görevden sonra derleme temiz, EditMode/PlayMode testleri geçiyor, MCP ile Play denemesi |
| Commit | Her çalışan görevden sonra commit önerisi (👤 onay); faz sonunda PR + etiket |
| Metin | Oyuncunun gördüğü her yazı çeviri tablosundan gelir |
| Lisans | Projeye giren her dış dosya `docs/lisanslar.md`'ye yazılır |
| Performans | Yeni içerik 60 FPS bütçesini aşmamalı |
| Görsel/kod ayrımı | Görsel değişince oynanış kodu değişmez |
| Plan güncelleme | Görev bitince ☐ → ☑; faz ilerleyince Bölüm 1; sıradaki adım `DEVAM_PLANI.md` |
| İndirme/para | Her indirme ve ödeme önce 👤 onayı |

---

## 6. Bütçe kalemleri (💰, tutarlar F14'te netleşir)

| Kalem | Zorunlu mu | Not |
|---|---|---|
| Steam Direct ücreti | Evet | Uygulama başına 100 USD (demo ayrı ücretsiz) |
| Photon ücretli plan | Yayında evet | Ücretsiz 100 CCU geliştirme ve küçük testlere yeter |
| 3D karakter/harita asset'leri | Büyük olasılıkla | Asset Store paketleri ya da tasarımcı |
| Ses efekti ve müzik | Evet (ücretsiz kaynak da olabilir) | Ticari ve yayıncı dostu lisans |
| Logo / kapsül görselleri | Önerilir | Mağaza sayfası satışı doğrudan etkiler |
| Fragman | İsteğe bağlı | Kendimiz de yapabiliriz |
| Çeviri (ek diller) | İsteğe bağlı | K6 |
| Mali müşavir / hukuk | Evet | Vizyon Bölüm 13 |

---

## 7. Kalan iş tahmini

Haftada 20+ saat ve oturum başına birkaç saat varsayımıyla, kaba tahmin:

| Aşama | Kalan oturum |
|---|---|
| A-B (M1'e kadar) | 4-6 |
| C-D (M2 MVP'ye kadar) | 14-20 |
| E (M3) | 12-18 |
| F (M4) | 25-40 (yeni mini oyun başına 2-4 oturum) |
| G (paralel) | 10-15 |
| H (yayına kadar) | 8-12 |

Bu tahmin her kilometre taşında yeniden yapılır. En büyük belirsizlik mini oyun sayısı (K3) ve asset kaynağıdır (F14).
