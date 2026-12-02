# Karar: Mini oyun tanıtımı sadeleşti (2026-12-03)

**İstek (proje sahibi):** "Bu ekranı da kaldır, çok kötü duruyor; sadece oyun modu yazsın ekranda."

**Uygulama:** `MatchFlowScreens.compactIntro = true` (varsayılan).
- Tanıtımda yalnızca mini oyunun adı görünür: ekranın ortasında, büyük, kalın konturlu Bungee.
- Gizlenenler: kutunun zemini ve gölgesi, "Tur 1 / 5" yazısı, kural açıklaması, kontroller, süre şeridi.
  Yazılar arkada doldurulmaya devam eder; istenirse `compactIntro` kapatılarak eski görünüme dönülür.
- Kaos Kuralı bilgisi kaybolmaz: oyun sırasında üstteki durum yazısında görünür.
- Tanıtım süresi değişmedi (MatchFlowSettings).

**Etkisi:** Yeni oyuncu kuralı tanıtımdan okuyamaz. Oyun içi ipucu (`MinigameHint`) ve antrenman bunu karşılar;
gerekirse ileride kısa bir tek satır ipucu eklenebilir (proje sahibine sorulur).

Testler: `MatchFlowScreensTests` sade tanıtıma göre güncellendi (yalnızca ad görünür).
