# Karar: Sıcak Bomba'da bomba yalnızca fırlatarak geçer (2026-11-30)

**Neden:** Proje sahibi oynayınca "oyuncular birbirine değince bomba geçmesin, tıklayıp fırlatsın; yerdeki bomba birine ışınlanmasın" dedi.
Bu, `OYUN_VIZYONU.md` Bölüm 7.1'deki "çarparak ya da fırlatarak" kuralını değiştirir; proje sahibi isteğiyle onaylandı.

**Yeni kurallar**
1. Bombayı taşıyan, Tut tuşuyla (bas-bırak) bombayı fırlatır. Oyuncuların birbirine değmesi bombayı **vermez**.
2. Havadaki (fırlatılmış) bombayı, ona değen yakalar. Fırlatan, bekleme süresi (0,5 sn) bitmeden kendi bombasını geri kapamaz.
3. Bomba yere inince kimseye ışınlanmaz. Yerdeki bombayı **yalnızca son atan** alabilir (gidip almalı); başkaları üstünden geçse bile almaz.
4. Bomba yerdeyken ya da havadayken patlarsa **son atan** elenir (eski kural aynen).
5. Yerdeki bombanın "3 sn sonra en yakına geçmesi" kuralı kaldırıldı (`LooseTimeout` ayarı silindi).

**Kod:** `SicakBombaRules` (`Touch` kaldırıldı, `LooseBombTouched(..., landed)`), `SicakBombaMinigame`, `BombBot` (yakın rakibe de fırlatır; son atansa yerdeki bombayı almaya gider).
Tanıtım metni (`minigame.bomb.description/controls`) TR/EN güncellendi.

**Açık nokta:** Gerçek ağ maçında elle denenmedi (kurallar ve bot simülasyonu testlerle doğrulandı) — 👤 "son testler".
