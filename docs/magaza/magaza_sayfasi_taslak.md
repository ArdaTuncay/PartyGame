# Hurly Burly — Steam mağaza sayfası taslağı ve Next Fest kontrol listesi (2026-12-02)

> Aşama D'nin kodla yapılamayan kısmı için hazırlık. Metinler taslaktır; proje sahibi düzenler.
> Sayı ve özellikler oyunun bugünkü hâline göredir (11 mini oyun, Kaos Turnuvası, takımlar, özel kurallar, görevler, sezonlar).

## 1. Kısa açıklama (Steam: en fazla 300 karakter)

**TR:** Kapıp fırlat, it, düşür! Hurly Burly 2-4 kişilik kaotik bir parti oyunu: 11 fizik dolu mini oyun, zar atıp yıldız topladığın
Kaos Turnuvası masa modu, 2v2 takımlar ve arkadaşlarınla aynı ekranda ya da internetten oynanan kahkaha dolu maçlar.

**EN:** Grab, throw, shove! Hurly Burly is a chaotic 2-4 player party game: 11 physics-packed minigames, the Chaos Tournament
board mode where you roll dice and collect stars, 2v2 teams, and laugh-out-loud matches on one screen or online.

## 2. Uzun açıklama — madde başlıkları

- **Tut, fırlat, kaos çıkar:** Her mini oyunda rakibini yakalayıp fırlatabilirsin. Ringden at, çöken zemine bırak, bombayı yapıştır.
- **11 mini oyun:** İtiş Ringi, Çöken Zemin, Sıcak Bomba, Yankı, Gizli Av, Kalabalık, Smaç!, Kaos Zemini, Kara Delik, Tahterevalli, Kutuplar.
- **Kaos Turnuvası:** Dallı bir adada zar at, Şans/Tuzak/Kaos karelerinde talihin dönsün; mini oyunlardan altın kazan, yıldızı kap.
- **Takım modu (2v2) ve özel kurallar:** Düşük yerçekimi, hızlı tur, uzun maç... Oda sahibi kuralları seçer.
- **Yerel ve online:** Aynı ekranda 4 gamepad, ya da oda koduyla arkadaşlarınla internetten. Boş koltuklara 3 zorlukta bot.
- **Yayıncı dostu:** İzleyicilerin Twitch sohbetinden bir sonraki turun Kaos Kuralı'nı oylar; her turun sonunda "Maçın Anı" ağır çekim tekrarı.
- **Kozmetik, avantaj değil:** Seviye, altın ve sezon görevleriyle kostüm aç. Kostümler yalnızca görünüştür.

## 3. Etiketler (öneri, Steam'in hazır listesinden)

Party Game · Local Multiplayer · Online Co-Op/PvP · Physics · Funny · Casual · Colorful · Cute · Board Game · Minigames ·
Controller · Family Friendly · Split Screen (değil: tek ekran) → "Shared/Split Screen PvP" · Remote Play Together

## 4. Ekran görüntüsü listesi (en az 5, 1920×1080)

1. Kaos Turnuvası masası, kostümlü dört piyon ve yıldız (üstten görünüm).
2. İtiş Ringi: birini ringden fırlatma anı (sersem yıldızları görünsün).
3. Sıcak Bomba: patlamadan hemen önce, kırmızı yanıp sönen bomba.
4. Lobi: Kurallar penceresi + takım renkleri.
5. Final kürsüsü, konfeti ve Maçın Yıldızları.
6. Kostüm dolabı (sezon parçalarıyla).
7. Sonuç ekranı köşesinde "Maçın Anı" tekrarı.

## 5. Fragman (30-60 sn) çekim sırası

0-5 sn en komik fırlatma (sesli "ağğğh") · 5-20 sn hızlı mini oyun kesmeleri · 20-35 sn Kaos Turnuvası (zar, KAOS! olayı, yıldız) ·
35-45 sn takım modu ve Twitch oylaması · 45-55 sn final kürsüsü · son 5 sn logo + "İstek listene ekle".
Kayıt için: Maçın Anı tekrarı ve bot maçları (`MatchManager.DebugAutoPlayHost`) çekimi kolaylaştırır.

## 6. Demo (Steam Next Fest) — kodda hazır olanlar

- Derleme: Unity'de **KAOS > Derleme > Windows Demo** (çıktı `Build/Windows/Demo/HurlyBurlyDemo.exe`, git'e girmez).
- Demoda 4 mini oyun açık (İtiş Ringi, Çöken Zemin, Sıcak Bomba, Smaç!), maç en fazla 5 tur, Kaos Turnuvası da 5 tur.
  Kilitli oyunlar lobide "Tam sürüm" etiketiyle görünür. Maç sonunda tam sürüm tanıtımı çıkar.
- Mağaza sayfası açılınca adresini `GameEdition.StoreUrl`'e yaz: maç sonunda "İstek listene ekle" düğmesi görünür.
- Ana menünün sağ altında sürüm ve "DEMO" yazısı.

## 7. Senin yapman gerekenler (kod dışı, sırasıyla)

1. Steamworks hesabı ve Steam Direct ücreti (100 USD) — 💰 onayınla.
2. Mağaza sayfası: bu metinler + görseller (kapsül görselleri: 920×430, 462×174, 1232×706, 748×896, 231×87).
3. Sayfa "Yakında" olarak yayınlanınca: adresi `GameEdition.StoreUrl`'e yazdırmak için bana söyle.
4. Next Fest başvurusu (festival tarihinden ~2 ay önce), demo derlemesini Steam'e yükleme (F20.6).
5. Steamworks.NET kurulumu (F20.1) ve Remote Play Together testi — indirme ve Steam uygulama kimliği gerekir; o zaman ayrıca sorarım.
