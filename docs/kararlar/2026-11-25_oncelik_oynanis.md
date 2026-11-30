# Karar: Önce oynanış mantığı, arayüz ve güzelleştirme sonra (2026-11-25)

**Karar veren:** proje sahibi · **Kayıt:** Claude Code

## Karar
Şu anki ana amaç **oynanış mantığını oturtmaktır**. Arayüz ve diğer güzelleştirmeler (görsel cila, efektler, animasyon,
ses, menü tasarımı) **oynanış oturduktan sonra** yapılır.

## Uygulamada ne demek?
- Öncelik sırası: mini oyun kuralları (İtiş Ringi, Çöken Zemin, Sıcak Bomba), eleme/sıralama, bot davranışları,
  karakter hareketi/tut-fırlat kuralları, maç akışının oynanışla bağlantısı.
- Arayüz yalnızca oynanışı denemek için **gereken kadar** yapılır (geçici, sade; Faz 4'teki ekranlar gibi).
  Yeni arayüz ekranı, cila, efekt, ses işi başlatılmaz.
- Sahneler oynanışı denemek için yer tutucu şekillerle (küp, silindir) kurulur; görsel tasarım yapılmaz.
- Her oynanış kuralı test edilerek yazılır (EditMode testleri).

## Vizyonla uyumu
Vizyonla çelişmez: yol haritasında arayüz (Faz 9) ve cila (Faz 11) zaten mini oyunlardan (Faz 5-8) sonra gelir.
Bu kayıt, bu sırayı bilinçli bir öncelik olarak sabitler. Çok oyunculu ağ kuralı (vizyon 12: tek oyunculu yazıp
sonradan ağ eklenmez) geçerliliğini korur: oynanış kuralları ağdan bağımsız saf C# olarak yazılır, ağ (Fusion)
gelince host bu kuralları işletir.

## Etkilediği dosyalar
- `GUNCEL_DURUM.md` (sıradaki iş), `docs/plan/00_YOL_HARITASI.md` (not), `docs/plan/INDIRMESIZ_CALISMA.md`.
