# OYUN VİZYONU — Kod Adı: KAOS

> Bu dosya projenin **ana vizyon belgesidir**. Claude Code bu belgeyi her oturumda referans alır.
> Buradaki kararlar kesinleşmiştir; değişiklik yalnızca proje sahibinin onayıyla yapılır.
> "Açık Sorular" bölümündeki maddeler henüz karara bağlanmamıştır.

---

## 1. Proje Özeti

KAOS; 2-4 oyunculu, **online çok oyunculu**, **eğik üstten kameralı 3D** bir parti oyunudur.
Machine Party ve Pummel Party'nin mini oyun formatından ilham alır, ama tasarım, karakterler ve içerik tamamen özgündür.

**Temel döngü:** Oyuncular lobide toplanır → tur sayısını seçer → her turda rastgele bir mini oyun oynanır → sıralamaya göre puan dağıtılır → tüm turlar bitince en çok puanı olan oyuncu maçı kazanır.

**Ton:** Sevimli ama acımasız. Çizgi film görünümü, bol itiş kakış, tutup fırlatma ve sabotaj var. Kan ve gerçekçi şiddet yok.

---

## 2. Kesinleşmiş Kararlar

| Konu | Karar |
|---|---|
| GitHub deposu | https://github.com/ArdaTuncay/PartyGame |
| Motor | Unity 6 LTS, URP (Universal Render Pipeline) |
| Platform | PC / Steam (klavye-fare ve gamepad) |
| Oyuncu sayısı | 2-4 |
| Çok oyunculu | Önce online (oda kodu ile), aynı ekranda yerel oyun sonra eklenecek |
| Ağ altyapısı | Photon Fusion 2 |
| Oyun akışı | Art arda mini oyunlar (tahta oyunu yok) |
| Puanlama | Sıralamaya göre: 1. → 3 puan, 2. → 2 puan, 3. → 1 puan, 4. → 0 puan |
| Tur sayısı | Lobide oyuncu seçer: 5 / 10 / 15 tur |
| Botlar | Var; zorluk seviyeli (Kolay / Orta / Zor), her mini oyun için ayrı davranış |
| Karakter farkı | Yok. Herkes eşit; fark yalnızca görünüş (kostüm, renk) |
| Temel kontroller | Koş + Zıpla + Tut + Fırlat |
| Elenen oyuncu | İzleyici olur (kamerayı kalan oyuncular arasında değiştirebilir) |
| İlk sürüm (MVP) | 3 mini oyun: Sıcak Bomba, Çöken Zemin, İtiş Ringi |
| Dil | Türkçe + İngilizce (en baştan çeviri sistemiyle) |
| Gelir modeli | Ücretsiz oyun + kozmetik (kostüm) satışı. Detaylar ileride |
| Karakter teması | Henüz belli değil. Başta basit yer tutucu karakterler kullanılacak |
| Görsel tarz | Chibi oranlı, yumuşak vinil oyuncak hissi, pastel ve doygun renkler |

---

## 3. Maç Akışı (Ekran Ekran)

1. **Ana Menü:** Oyna, Ayarlar, Dil, Çıkış.
2. **Oda Kur / Odaya Katıl:** Oda kuran kişi 6 haneli bir oda kodu alır, diğerleri bu kodla katılır.
3. **Lobi:**
   - Oyuncular karakter rengini/kostümünü seçer.
   - Oda sahibi tur sayısını (5/10/15) ve bot zorluğunu seçer.
   - Boş koltuklar isteğe bağlı olarak botlarla doldurulur.
   - Herkes "Hazır" deyince maç başlar.
4. **Mini Oyun Tanıtımı:** Mini oyunun adı, kısa kural açıklaması ve kontroller gösterilir (yaklaşık 5 saniye). Ardından 3-2-1 geri sayımı.
5. **Mini Oyun:** Oynanır. Elenen oyuncular izleyici moduna geçer.
6. **Tur Sonucu:** Sıralama ve kazanılan puanlar animasyonla gösterilir.
7. **Skor Tablosu:** Genel puan durumu gösterilir.
8. 4-7 arası adımlar tur sayısı kadar tekrar eder. Mini oyunlar rastgele seçilir; tüm mini oyunlar oynanmadan aynısı tekrar gelmez.
9. **Final:** Kürsü ekranı (1., 2., 3.), kutlama animasyonları, konfeti. Ardından "Tekrar Oyna" veya "Lobiye Dön".

**Bağlantı kopması:** Oyunu bırakan oyuncunun yerini aynı puanla bir bot alır.

---

## 4. Puanlama Detayları

- Sıralama mini oyunun kendi kuralına göre belirlenir (ör. son ayakta kalan 1. olur, ilk elenen sonuncu olur).
- 2 veya 3 oyunculu maçlarda da aynı tablo kullanılır (2 oyuncu: 3 ve 2 puan; 3 oyuncu: 3, 2 ve 1 puan).
- **Mini oyun içi beraberlik:** Aynı anda elenen oyuncular aynı sırayı paylaşır ve aynı puanı alır.
- **Maç sonu beraberlik:** Açık soru (bkz. Bölüm 14).

---

## 5. Kamera

- Eğik üstten bakış; kuş bakışı değil. Başlangıç açısı yaklaşık 50-60 derece.
- Tüm canlı oyuncuları ekranda tutan **dinamik kamera**: oyuncular dağılınca uzaklaşır, toplanınca yaklaşır (Cinemachine Target Group).
- Online oyunda her oyuncu kendi ekranında aynı ortak kamerayı görür. Bölünmüş ekran yoktur.
- Önemli anlarda (bomba patlaması, son eleme) kısa kamera sarsıntısı ve ağır çekim.

---

## 6. Karakter Kontrolleri

| Eylem | Klavye | Gamepad |
|---|---|---|
| Hareket | WASD | Sol analog |
| Zıpla | Space | A / Çarpı |
| Tut / Bırak | E veya Sol Tık | X / Kare |
| Fırlat | Tutarken tekrar bas (basılı tutunca güç dolar) | X / Kare |

**Davranış kuralları:**
- Tutma: Yakındaki bir oyuncuyu veya nesneyi (ör. bomba) kavrar. Tutulan oyuncu hızlıca tuşlara basarak kurtulabilir.
- Fırlatma: Tutulan şey bakılan yöne fırlatılır. Fırlatılan oyuncu kısa süre sersemler.
- Sersemleme: Kısa süre kontrol kaybı ve görsel geri bildirim (yıldızlar, sallanma).
- Unity'nin yeni **Input System**'i kullanılacak; tuş atamaları ayarlardan değiştirilebilir olacak.
- Hareket fizik tabanlı ve hafif "kaygan-komik" olacak, ama kontrol hissi asla kaybolmayacak. Oynanış akıcılığı her şeyden önemlidir.

---

## 7. MVP Mini Oyunları

### 7.1 Sıcak Bomba
- **Amaç:** Bomba patladığında elinde olmamak.
- **Kurallar:** Tur başında rastgele bir oyuncunun elinde bomba belirir. Bomba görünmeyen bir süre (10-20 sn) sonra patlar. Bombayı taşıyan oyuncu başka bir oyuncuya çarparak ya da bombayı fırlatarak ondan kurtulur. Patladığında bombayı tutan elenir. Yeni bombayla devam edilir; son kalan kazanır.
- **Sıralama:** İlk elenen sonuncu olur.
- **Harita:** Küçük, engelli bir arena.
- **Ek hissiyat:** Bomba patlamaya yaklaştıkça hızlanan "tik tak" sesi ve kırmızı yanıp sönme.

### 7.2 Çöken Zemin
- **Amaç:** En son ayakta kalmak.
- **Kurallar:** Zemin karolardan oluşur. Üzerine basılan karo titrer ve 1 saniye sonra çöker. Aşağı düşen elenir. İsteğe bağlı olarak birden fazla kat olabilir (üst kattan düşen alt kata iner).
- **Sıralama:** Düşme sırasına göre.
- **Tutma/fırlatma:** Rakibi çökmek üzere olan karoya fırlatmak ana taktiktir.

### 7.3 İtiş Ringi
- **Amaç:** Rakipleri platformdan düşürüp ayakta kalmak.
- **Kurallar:** Yuvarlak bir platform zaman geçtikçe kenarlardan küçülür. Oyuncular tutup fırlatarak birbirini aşağı atar. Düşen elenir.
- **Sıralama:** Düşme sırasına göre.
- **Ek:** İlerleyen sürümlerde platform üzerinde dönen engeller.

### 7.4 Sonraki Mini Oyun Fikirleri (MVP sonrası)
Renk Kapma, Dönen Çubuk, Kral Tepesi, Yumurta Kapma, Mayın Tarlası, Yarış Parkuru, Hazine Kapma, Buz Pisti, vb. Her yeni mini oyun aynı çerçeveye eklenebilecek şekilde tasarlanmalıdır.

---

## 8. Elenme ve İzleyici Modu

- Elenen oyuncunun karakteri komik bir animasyonla ekrandan çıkar.
- Elenen oyuncu izleyici olur: kamerayı ortak görünümle hayatta kalan oyuncular arasında değiştirebilir.
- Ekranda "Elendin — X. sıra" bilgisi gösterilir.

---

## 9. Botlar (Yapay Zekâ)

- 3 zorluk seviyesi: Kolay, Orta, Zor.
- Her mini oyunun kendi bot davranışı vardır (ör. Sıcak Bomba'da bombadan kaç, bomba sendeyse en yakın oyuncuya koş).
- Botlar insan oyuncularla aynı kontrol arayüzünü kullanır (aynı "girdi" sistemi). Böylece hile yapmazlar ve kod tekrarı olmaz.
- Botlar geliştirme sırasında tek başına test yapmak için de kullanılır.

---

## 10. Görsel Tarz ve Asset Stratejisi

- **Hedef tarz:** Chibi oranlar (kafa boyun yaklaşık yarısı), büyük parlak gözler, pembe yanaklar, kostüm başlıklarıyla kimlik kazanan karakterler. Yumuşak vinil oyuncak hissi, pastel ve doygun renkler, yumuşak stüdyo ışığı.
- **Telif kuralı:** Referans görseller yalnızca tarz ilhamıdır. Hiçbir karakter, kostüm veya renk kombinasyonu birebir kopyalanmaz.
- **Başlangıç:** Unity'nin basit şekillerinden yapılmış yer tutucu karakterler ve haritalar. Oynanış önce, görsel sonra.
- **Modüler karakter mimarisi (baştan kurulacak):** Karakter; gövde tabanı + slotlar (başlık, kıyafet, eldiven, ayakkabı, sırt aksesuarı) olarak tasarlanır. Yüz ifadeleri (normal, mutlu, şaşkın, kızgın, sersem, elenmiş) değiştirilebilir dokular veya parçalar olur. Bu yapı ileride kostüm satışının temelidir.
- **Asset ekleme:** Satın alınan Asset Store paketleri veya yarı yarıya tasarlanıp eklenen modeller sonradan yer tutucuların yerine geçer. Kod, görsel modelden bağımsız olmalıdır (görsel değişince oynanış kodu değişmemeli).
- **Görsel kalite araçları (ileride):** Toon shader, kenar çizgisi, post-processing (bloom, renk düzenleme), parçacık efektleri, "oyun hissi" efektleri (ekran sarsıntısı, vuruşta kısa donma, basılıp uzama).

---

## 11. Ses (İleride)

- Başta yer tutucu sesler.
- Sonra: komik karakter sesleri, menü sesleri, mini oyuna özel efektler, neşeli ve enerjik müzik.
- Ses seviyeleri ayarlardan ayrı ayrı kontrol edilir (Genel, Müzik, Efekt).

---

## 12. Teknik Mimari Prensipleri

- **Sürüm kontrolü:** Git + GitHub. Unity'ye uygun `.gitignore`. Büyük dosyalar (modeller, dokular, sesler) için Git LFS. Ayrıntılar Bölüm 12.1'de.
- **Paketler:** URP, Input System, Cinemachine, Localization (TR/EN), Photon Fusion 2, TextMeshPro.
- **Ağ:** Photon Fusion 2. Tutma/fırlatma gibi fizik etkileşimleri olduğu için sunucu yetkili bir mod (Host Mode) tercih edilir. Claude Code bunu kurulumda doğrulayıp gerekçesini açıklamalıdır.
- **Ağ en baştan:** Oyun en baştan çok oyunculu düşünülerek yazılır. Tek oyunculu yazıp sonradan ağ eklemek yapılmayacak, çünkü sonradan eklemek çok zordur.
- **Mini oyun çerçevesi:** Her mini oyun ortak bir yapıdan türetilir. Ortak sözleşme şunları içerir: hazırlık, başlangıç, oyuncu eleme, bitiş koşulu ve sıralama raporu. Mini oyun tanımları (isim, açıklama, harita, süre, kurallar) ScriptableObject ile veriden yönetilir. Yeni mod eklemek mevcut kodu bozmadan yapılabilmelidir.
- **Oyun yöneticisi:** Maç akışı (lobi → tanıtım → oyun → sonuç → skor → final) tek bir durum makinesi (state machine) ile yönetilir.
- **Girdi soyutlaması:** İnsan, bot ve ağ girdileri aynı arayüzden geçer.
- **Yerelleştirme:** Kodun içine doğrudan Türkçe veya İngilizce metin yazılmaz; tüm metinler çeviri tablosundan gelir.
- **Klasör düzeni:** `Assets/_Project/` altında Scripts, Prefabs, Scenes, ScriptableObjects, Art, Audio, UI, Localization.
- **Kod standartları:** C#, anlaşılır İngilizce isimlendirme, kısa ve tek sorumluluklu sınıflar. Önemli yerlerde Türkçe açıklama yorumları.
- **Test:** Her mini oyun botlarla tek başına test edilebilir olmalı. Ağ testleri için iki oyun penceresini aynı anda çalıştırma yöntemi (ParrelSync veya Unity Multiplayer Play Mode) kurulmalı.

### 12.1 Depo ve Commit Kuralları

- **Depo:** https://github.com/ArdaTuncay/PartyGame. Projeye ait her şey (vizyon belgesi, plan dosyaları, Unity projesi, asset'ler) bu depoya eklenir ve commitlenir.
- **Depo düzeni:**
  ```
  PartyGame/
  ├── OYUN_VIZYONU.md        ← bu belge (ana vizyon)
  ├── CLAUDE.md              ← Claude Code için kısa çalışma talimatı (vizyona yönlendirir)
  ├── README.md              ← projenin kısa tanıtımı
  ├── docs/
  │   ├── plan/              ← yol haritası ve faz plan dosyaları
  │   └── kararlar/          ← sonradan alınan önemli kararların kaydı
  ├── .gitignore             ← Unity uyumlu
  ├── .gitattributes         ← Git LFS kuralları
  └── (Unity proje dosyaları: Assets/, Packages/, ProjectSettings/)
  ```
  Unity projesi deponun kök klasöründe oluşturulur (alt klasörde değil). Böylece `.gitignore` doğru çalışır.
- **Asla commitlenmeyecekler:** `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Build/`, `Builds/`, IDE dosyaları, Photon App ID gibi gizli anahtarlar (bunlar yerel bir ayar dosyasında tutulur ve `.gitignore`'a eklenir).
- **Dal (branch) stratejisi:** Yeni başlayan biri için basit tutulur. `main` her zaman çalışan sürümdür. Her faz için bir dal açılır (ör. `faz-01-karakter-hareketi`); faz bitip test edilince `main`'e birleştirilir. Her faz sonunda bir etiket (tag) atılır (ör. `v0.1-faz01`).
- **Commit sıklığı:** Her küçük adım çalışır ve test edilmiş haldeyken commitlenir. Çalışmayan kod `main`'e girmez.
- **Commit mesajları:** Türkçe, kısa ve ne yapıldığını anlatan biçimde. Önek kullanılır:
  - `kurulum:` proje ve araç ayarları
  - `özellik:` yeni oynanış veya sistem
  - `düzeltme:` hata çözümü
  - `plan:` dokümantasyon ve plan dosyaları
  - `görsel:` model, materyal, efekt, arayüz görselleri
  - `ses:` ses ve müzik
  - Örnek: `özellik: karakter zıplama ve yer kontrolü eklendi`
- **Push:** Her çalışma oturumunun sonunda değişiklikler GitHub'a gönderilir (push), böylece iş kaybolmaz.

### 12.2 Araçlar, Skill'ler ve MCP

**Unity resmi plugin'i (Claude Code skill paketi)**
- Kaynak: Unity Technologies, `github.com/unity-technologies/unity-agent-plugin` (Anthropic plugin dizininde "Unity" adıyla).
- Planlama başlamadan önce Claude Code'a kurulur. Kurulum yöntemi plugin'in güncel dokümantasyonundan doğrulanır.
- Fazlara göre kullanılacak skill'ler:

| Skill | Kullanım yeri |
|---|---|
| `new-unity-project` | Faz 0: projenin doğru ayarlarla kurulması |
| `unity-package-management`, `unity-cli` | Faz 0 ve sonrası: paket kurulumu, editörü komut satırından çalıştırma |
| `physics-3d-collision` | Faz 1-3: hareket, zıplama, tut-fırlat, düşme |
| `initialize-ai-navigation` | Faz 8: botların yol bulması (NavMesh) |
| `ui-ugui` / `ui-uitk` | Faz 9: menüler, lobi, skor tablosu (hangisinin kullanılacağı Faz 9 planında gerekçesiyle seçilir) |
| `localization` | Faz 10: Türkçe ve İngilizce |
| `urp-postprocessing`, `validate-urp-render-graph-renderer-feature` | Faz 11: görsel cila, outline gibi efektler |
| `audio-setup-mixers`, `optimize-audio` | Faz 11: ses sistemi |
| `optimize-text-mesh-pro` | Faz 9-13: arayüz metinleri |
| `implement-in-app-purchases` | İleride: kozmetik satışı |

- **Kullanılmayacak:** `setup-multiplayer-services`. Bu skill Unity'nin kendi ağ çözümü içindir; projede ağ altyapısı Photon Fusion 2'dir (Bölüm 2). Vivox, LevelPlay ve 2D'ye özel skill'ler de bu projede gereksizdir.
- **İsteğe bağlı (Faz 13):** `unity-perf` topluluk plugin'i (performans ve kod standartları). Resmi değildir; kurulmadan önce içeriği incelenir.

**MCP for Unity (CoplayDev) — Claude Code'un Unity editörünü doğrudan kontrol etmesi**
- Ücretsiz ve açık kaynak: `github.com/CoplayDev/unity-mcp`.
- Claude Code bununla sahne ve nesne oluşturabilir, script düzenleyebilir, asset yönetebilir, oyunu Play modunda başlatıp test edebilir, konsol hatalarını okuyabilir.
- **Kurulum zamanı:** Faz 0'da, Unity projesi oluşturulup ilk commit atıldıktan hemen sonra. Kurulum adımları (Unity paketi, Python/uv gereksinimi, Claude Code'a kayıt) projenin güncel README'sinden doğrulanır.
- Unity'nin resmi MCP'si Unity AI aboneliği gerektirdiği için kullanılmayacak.

**Çalışma şekline etkisi**
- Editörde yapılabilen işleri (sahne kurma, nesne ekleme, bileşen ayarlama, test etme) Claude Code mümkün olduğunca MCP ile kendisi yapar.
- Proje sahibine yalnızca kendisinin yapması gerekenler adım adım anlatılır: hesap açma, onay verme, oyunu oynayıp hissi değerlendirme, Photon App ID alma vb.
- MCP ile yapılan her işlemden sonra Claude Code ne yaptığını ve editörde nereye bakılırsa görüleceğini kısaca söyler, böylece proje sahibi de öğrenir.
- MCP bağlantısı koparsa veya bir işlem MCP ile yapılamazsa, adım editör tıklama yollarıyla anlatılır.

**Topluluk skill'leri:** İnternetteki rastgele Unity skill'leri kurulmaz. Gerekirse önce içeriği incelenir ve proje sahibinden onay alınır.

---

## 13. Gelir Modeli (İleride)

- Oyun ücretsiz; kostüm ve aksesuar gibi yalnızca görünüşü değiştiren kozmetikler satılır. Satın alınan hiçbir şey oyunda avantaj sağlamaz.
- Steam mikro ödemeleri ileride değerlendirilecek. Kozmetik mimarisi (Bölüm 10) buna hazır kurulacak.
- **Not:** Türkiye'de vergi ve kayıt yükümlülükleri yayın öncesinde bir mali müşavirle netleştirilecek. Bu, geliştirme planını etkilemez.

---

## 14. Açık Sorular (Henüz Karar Verilmedi)

1. Karakter teması ve dünyası (meyve-sebze, hayvan, yemek, oyuncak vb.)
2. Oyunun kalıcı adı
3. Maç sonu beraberlik kuralı (öneri: eşit puanlı oyuncular arasında kısa bir final düellosu)
4. Aynı ekranda yerel oyunun hangi aşamada ekleneceği
5. Kostümlerin nasıl kazanılacağı: oyun içi para, seviye, satın alma
6. Arkadaş daveti ve Steam entegrasyonu zamanlaması
7. Dönen engeller gibi MVP sonrası mini oyun eklemelerinin önceliği

---

## 15. Kapsam Dışı (Şimdilik)

~~Tahta oyunu modu~~ (2026-12-02'de kapsama alındı: "Kaos Turnuvası", bkz. `docs/kararlar/2026-12-02_kaos_turnuvasi_masa_modu.md`), mobil sürüm, karakterlere özel yetenekler, sıralamalı (ranked) eşleştirme, turnuvalar, sohbet sistemi, mod desteği.

---

## 16. Claude Code İçin Çalışma Kuralları

**Proje sahibi hakkında:** Unity ve C# deneyimi yok veya çok az. Haftada 20+ saat ayırabiliyor. Bu yüzden:

1. **Her şeyi Türkçe ve adım adım anlat.** Unity editöründe yapılacak her işlemi menü yoluyla yaz (ör. "Window > Package Manager > Unity Registry > Input System > Install").
2. **Küçük adımlarla ilerle.** Her adımın sonunda proje çalışır durumda olmalı, test yöntemi yazılmalı ve git commit atılmalı.
3. **"Neden" açıkla.** Her teknik karar için 1-2 cümlelik basit gerekçe ver.
4. **Beklenen sonucu tarif et.** "Play'e basınca şunu görmelisin" şeklinde, sahibin doğru gidip gitmediğini anlayacağı kontrol noktaları koy.
5. **Hata çözümü ekle.** Sık karşılaşılabilecek hatalar ve çözümleri adımlara eklensin.
6. **Bu belgeyle çelişen bir şey yapma.** Değişiklik gerekiyorsa önce sor.
7. **Ücretli asset veya servis gerektiren adımları** önceden belirt ve onay al.
8. **Skill ve MCP kullan.** Her fazda ilgili Unity skill'ini kullan (Bölüm 12.2). MCP for Unity kurulduktan sonra editör işlerini mümkün olduğunca kendin yap; ne yaptığını kısaca açıkla.

**Planlama görevi (ilk iş):**
Kod yazmaya başlamadan önce `docs/plan/` klasöründe aşırı detaylı plan dosyaları oluştur:

- `docs/plan/00_YOL_HARITASI.md`: Tüm fazların listesi, sırası, bağımlılıkları ve her fazın "bitti" tanımı.
- Her faz için ayrı dosya (ör. `01_KURULUM.md`, `02_KARAKTER_HAREKETI.md` ...). Her dosyada:
  - Fazın amacı ve sonunda ne elde edileceği
  - Bu fazda kullanılacak skill'ler ve MCP ile yapılacak işler / proje sahibinin elle yapacağı işler ayrımı
  - Numaralı, sıralı adımlar (editör tıklama yolları, oluşturulacak dosyalar, yazılacak kodun açıklaması)
  - Her adımın test yöntemi ve beklenen sonucu
  - Sık hatalar ve çözümleri
  - Commit mesajı önerisi

**Önerilen faz sırası (Claude Code iyileştirebilir, gerekçesini yazmalı):**

| Faz | İçerik |
|---|---|
| 0 | Kurulum: Unity Hub, Unity 6 LTS, deponun kök klasöründe URP projesi (`new-unity-project` skill'i ile), Git LFS, .gitignore/.gitattributes, klasör yapısı, paketler, ilk push, **MCP for Unity kurulumu ve bağlantı testi** |
| 1 | Tek karakter: hareket, zıplama, kamera (çevrimdışı test sahnesi) |
| 2 | Photon Fusion 2 kurulumu: oda kur/katıl, 2-4 karakterin ağda senkron hareketi |
| 3 | Tut ve fırlat mekaniği ile sersemleme (ağ üzerinde) |
| 4 | Mini oyun çerçevesi, maç durum makinesi ve puanlama sistemi |
| 5 | İlk mini oyun: İtiş Ringi |
| 6 | Çöken Zemin |
| 7 | Sıcak Bomba |
| 8 | Botlar ve zorluk seviyeleri |
| 9 | Arayüz: ana menü, lobi, tanıtım, tur sonucu, skor tablosu, final kürsüsü, izleyici modu |
| 10 | Yerelleştirme (TR/EN) ve ayarlar menüsü |
| 11 | Görsel cila: toon shader, efektler, oyun hissi, sesler, yer tutucuların değişimi |
| 12 | Modüler karakter ve kozmetik altyapısı |
| 13 | Test, optimizasyon, Steam'e hazırlık |
