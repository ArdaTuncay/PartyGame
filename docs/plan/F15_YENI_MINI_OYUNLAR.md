# F15 — Yeni, özgün mini oyunlar (tasarım kartları)

> **Durum:** 2026-11-30 — ilk dalga (Yankı, Kalabalık, Gizli Av) proje sahibince seçildi ve **koda geçirildi** (kurallar, ağ, bot, sahne, metinler; denge ve görsel bekliyor). Diğer fikirler (Smaç!, Kaos Zemini,
> Kara Delik, Tahterevalli, Kutuplar, Kaos Kuralları çarpanı) sonraki dalgada.
> **İlke:** Bilindik türlerden (kral tepesi, renk kapma, yarış parkuru) kaçınılır; her oyun tut-fırlat ve "oyuncu fırlatılabilir" özelliğimizi
> kullanır. Her oyun standart iş hattıyla gelir: ① kart → ② kurallar + testler → ③ gri kutu harita → ④ ağ → ⑤ bot → ⑥ denge → ⑦ metin → ⑧-⑩.
> Sayılar (süre, hız, mesafe) **ayar dosyalarında** durur; oynayınca birlikte ayarlanır.

## 1. Yankı (hayatta kalma, elemeli) — `yanki`

**Fikir:** Zaman döngüsü. Her döngüde herkesin son birkaç saniyelik yürüyüşü **hayalet kopya** olarak yeniden oynar; hayalete değen savrulur.
Arena hayaletlerle dolar, kendi hayaletin de seni düşürebilir.

- **Oyuncu:** 2-4 · **Süre:** 90 sn · **Sıralama:** düşme sırasına göre; süre dolunca ayakta kalanlar ortak 1.
- **Harita:** yuvarlak sabit platform (yarıçap 9 m), 3 sütun; platform küçülmez. Düşen (y < -5 m) elenir.
- **Kurallar**
  1. Oyun başından itibaren herkesin konumu sürekli kaydedilir (son 8 sn tutulur).
  2. Her **8 sn'de** bir, ayakta kalan her oyuncu için hayalet doğar: o oyuncunun son 8 sn'lik yolunu başladığı yerden **2 kez** oynar, sonra kaybolur.
  3. Hayalete (yatayda 0,9 m) değen oyuncu hayaletin gittiği yöne savrulur (9 m/sn, hafif yukarı); aynı hayaletten 0,8 sn içinde tekrar savrulmaz.
  4. Hayaletler itilemez, tutulamaz, kimseyi tutmaz; yalnızca savurur. Sahibinin de aynı renginin şeffafıdır.
- **Tut-fırlat:** rakibi hayaletin yoluna fırlatmak ana taktik; hayaletin yolunu önceden tahmin etmek (yol hep son 8 sn'dir).
- **Bot:** İtiş Ringi botu (kenardan uzak durur, yakınındakini tutar). Hayaletleri görmezden gelir; bu bilinen bir zayıflık, denge testinde bakılacak.
- **Ağ:** kayıt ve hayaletler host'ta; hayalet bir NetworkObject (NetworkTransform ile herkeste görünür). Savurma yalnızca host'ta uygulanır.
- **Riskler:** bant genişliği (hayalet sayısı ≤ 2 × oyuncu), kayıt belleği (oyuncu başına 8 sn × 16 örnek/sn).

## 2. Kalabalık (puanlı) — `kalabalik`

**Fikir:** Arenada oyuncularla aynı görünen **NPC kalabalığı** dolaşır. Herkes gri; yalnızca kendi karakterinin üstünde bir işaret görürsün.
Gerçek bir oyuncuyu tutarsan puan alırsın, NPC'yi tutarsan ceza.

- **Oyuncu:** 2-4 · **Süre:** 75 sn · **Sıralama:** puana göre (eşitlik paylaşılır).
- **Harita:** düz kare arena (14×14 m), köşelerde birkaç kutu (saklanma). 12 NPC.
- **Kurallar**
  1. Tüm karakterler (oyuncu, bot, NPC) aynı gri malzemeyle görünür; isim etiketi kapalı. Yalnızca kendi karakterinde yerel bir ok işareti var.
  2. Gerçek bir oyuncuyu **tutan** +2 puan alır; tutulan oyuncu kurtulma kurallarıyla (8 basış) serbest kalır ya da fırlatılır.
  3. NPC'yi tutan −1 puan alır ve 1,5 sn sersemler (puan 0'ın altına inmez).
  4. NPC'ler oyuncular gibi yürür/zıplar (aynı hız, ara sıra zıplama); rastgele hedeflere dolaşır. Tutulan NPC fırlatılabilir (eğlence).
  5. Süre dolunca en çok puanlı birinci; eşit puan paylaşılır.
- **Bot:** oyuncu gibi dolaşan, rastgele kişilere (NPC dahil) yaklaşıp tutmayı deneyen bot; zorluk hata payını belirler (Zor bot gerçek oyuncuları ayırt etmeye çalışır: duran/yönü hep düz olan NPC'leri eler).
- **Ağ:** NPC'ler karakter prefab'ı + host'ta dolaşma beyni (bot altyapısı, oyuncu kimliği 2001+). Puan host'ta; `PlayerGrab` tutma olayı host'a bildirilir.
- **Riskler:** NPC ve oyuncunun gerçekten ayırt edilememesi (yürüyüş farkı), gri görünümün oyuncuyu kendi karakterini bulmakta zorlaması (işaret şart).

## 3. Gizli Av (puanlı) — `gizli_av`

**Fikir:** Her oyuncuya **gizlice** bir hedef verilir (yalnızca sen görürsün). Hedefin arenadan düşerse sen puan alırsın — kim düşürürse düşürsün.
Seni kimin avladığını bilmezsin; kimse sana sürekli yaklaşıyorsa şüphelenirsin.

- **Oyuncu:** 3-4 (2 kişide hedef herkesin rakibi olur; yine oynanır) · **Süre:** 90 sn · **Sıralama:** puana göre.
- **Harita:** yuvarlak sabit platform (yarıçap 8 m, sütunsuz) — düşmek mümkün; düşen elenir.
- **Kurallar**
  1. Başlangıçta her oyuncuya kendisi dışında rastgele bir hedef atanır (zincir: A→B→C→D→A; herkesin bir avcısı vardır).
  2. Hedefin düşünce avcıya **+3 puan**; avcıya sonraki ayakta kalan, hedefin hedefi atanır (zincir kısalır).
  3. Kendini düşüren (zıplayıp kendi giden) avcıya puan vermez; ama düşme sırası sıralamayı da etkiler (elenen ayakta kalanlardan önce sonuncu).
  4. Ayakta kalan her saniye için küçük bonus yok; **hayatta kalan** son kişiye +2 bonus.
  5. Ekranda yalnızca avcının hedefi (üstünde parlayan halka) görünür; seni avlayan kimse bilgisi yok.
- **Tut-fırlat:** hedefi kenara fırlatmak, yanlış hedefe yönelip şüphe çekmemek.
- **Bot:** İtiş Ringi botuna "hedef takip" davranışı (hedefi kenara itmeye çalışır; Kolay bot hedefi ara sıra unutur).
- **Ağ:** hedef bilgisi host'ta; her oyuncuya **yalnızca kendi hedefi** özel mesajla gider (diğerleri bilemez). Puan host'ta.
- **Riskler:** 2 kişide anlamsızlaşma (o durumda mod bir "kim düşürürse" düellosu olur); hedef bilgisinin sızmaması (RPC yalnızca sahibine).

## Ortak çerçeve işleri (F15.1)

- **Puanlı tur:** `MinigameBase.Finish` zaten sıralama kabul ediyor; puanlı oyunlar kendi sıralamasını (`RankingCalculator.FromGroups`) verir. Ek bir çerçeve işi gerekmedi.
- **Oyuncu sayısı:** Gizli Av 3-4 (2'de de çalışır ama önerilmez); `MinigameDefinition.MinPlayers/MaxPlayers` ile. ✅ 2026-11-30: seçici uymayan oyunu atlar (2 kişilik maçta ve düelloda Gizli Av çıkmaz).
- **Lobide oyun listesi:** oda sahibi oyunları açıp kapatır (en az biri açık). ✅ 2026-11-30: kural, ağ ve lobi ekranı hazır.
- Yeni oyunlar **maç listesine** (MatchManager prefab'ı) ve **Build listesine** eklenir; Tanıtım metinleri TR/EN tabloda.

## Uygulama notları (2026-11-30)
- **Yankı:** hayalet = NetworkObject (`YankiGhost`, NetworkTransform); kayıt/savurma host'ta (`YankiRules`). Bot İtiş Ringi botudur (hayaletleri görmez).
- **Gizli Av:** hedef ve puanlar ağ dizisinde herkese gider, her bilgisayar yalnızca kendininkini gösterir (değiştirilmiş istemci okuyabilir; arkadaş oyunu için kabul, ileride özel mesaja çevrilebilir). Bot yalnızca kendi hedefini "rakip" görür.
- **Kalabalık:** NPC = oyuncu karakteri prefab'ı + `CrowdBot` (kimlik 2001+); ortak gri görünüm ve isim etiketi gizleme `MinigameBase.UniformLook/HidesNameTags` ile; tutma olayı `PlayerGrab.CharacterGrabbed`. Kart kuralı "tutulan gerçek oyuncu kurtulma kurallarıyla serbest kalır" aynen geçerli.
- **Çerçeve:** `MinigameHint` (oyun sırasında kısa ipucu satırı), `MinigameBase.IsNpc/CreateNpcBrain`.
