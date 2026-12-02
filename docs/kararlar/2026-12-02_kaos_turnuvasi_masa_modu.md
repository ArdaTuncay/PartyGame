# Kaos Turnuvası (masa modu) kapsama alındı (2026-12-02)

**Çelişki:** `OYUN_VIZYONU.md` Bölüm 15 "Tahta oyunu modu" ve "turnuvalar"ı kapsam dışı sayıyordu.
**Karar (proje sahibi):** Aşama B1 olarak masa modu yapılır; vizyon Bölüm 15 güncellendi.
Gerekçe: rakip araştırması, uzun süre oynatan masa modunun parti oyunlarında en büyük satış eklentisi olduğunu gösterdi.

## Proje sahibinin seçtikleri
- **Kazanma: yıldız toplama.** Haritada bir yıldız noktası durur; oradan geçen ya da orada duran oyuncu altın verip yıldız alır.
  Belli tur sayısı (5/10/15) sonunda en çok yıldızı olan kazanır; eşitlikte altın sayılır. Yine eşitse final düellosu (klasik moddaki gibi).
- **Harita: tek harita, dallı yollar.** Önce tek, iyi işlenmiş bir harita (yol ayrımları, ödül/tuzak/olay kareleri, 1-6 zar); sonra yeni haritalar.

## Uygulanan öneriler (oynayınca ayarlanır)
- Mod lobide seçilir: **Klasik** (bugünkü puanlı maç) / **Kaos Turnuvası**. Varsayılan Klasik.
- Bir tur = masa aşaması (herkes sırayla zar atar ve ilerler) + bir mini oyun.
- Başlangıçta 10 altın; yıldız 20 altın. Mini oyun altını: 1. 10, 2. 6, 3. 3, 4. 1 (beraberlikte aynı sıra aynı altın).
- Kareler: Altın (+3), Kayıp (-3), Şans (rastgele ödül), Tuzak (rastgele ceza), Kaos (herkesi etkileyen rastgele olay).
- Yıldız alınınca başka bir aday kareye taşınır. Sıra maç başında rastgele belirlenir ve sabit kalır.
- İnsan oyuncu bekletmesin diye: zar 12 sn, yol seçimi ve yıldız sorusu 10 sn içinde yanıtlanmazsa bot kararı uygulanır.
- Masada karakterler ağ karakteri değildir (fizik yok); kostümlü modeller masa verisine göre yürütülür.
