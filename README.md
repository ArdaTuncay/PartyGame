# KAOS (kod adı)

2-4 oyunculu, **online çok oyunculu**, eğik üstten kameralı **3D parti oyunu**.
Oyuncular oda koduyla buluşur, art arda rastgele mini oyunlar oynar ve sıralamaya göre puan toplar.
Ton: sevimli ama acımasız — bol itiş kakış, tutup fırlatma ve sabotaj.

## Teknoloji

| Konu | Seçim |
|---|---|
| Motor | Unity 6 LTS, URP |
| Ağ | Photon Fusion 2 (Host Mode) |
| Platform | PC / Steam (klavye-fare, gamepad) |
| Dil | Türkçe + İngilizce |

## İlk sürüm (MVP) mini oyunları

- **Sıcak Bomba** — bomba patladığında elinde olmamak.
- **Çöken Zemin** — basılan karolar çöker, en son ayakta kalan kazanır.
- **İtiş Ringi** — küçülen platformda rakipleri aşağı it.

## Belgeler

- [OYUN_VIZYONU.md](OYUN_VIZYONU.md) — ana vizyon belgesi (tüm kararlar burada).
- [docs/plan/](docs/plan/) — yol haritası ve faz planları.
- [docs/kararlar/](docs/kararlar/) — sonradan alınan önemli kararların kaydı.

## Depoyu klonlama

Bu depo büyük dosyalar için **Git LFS** kullanır. Klonlamadan önce:

```bash
git lfs install
git clone https://github.com/ArdaTuncay/PartyGame.git
```

> Photon App ID gibi gizli anahtarlar depoda **yoktur**; her geliştirici kendi yerel ayarına ekler (bkz. faz planları).
