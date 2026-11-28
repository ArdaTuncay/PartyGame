# Ağ fizik yöntemi (F01 Adım 9) — 2026-11-28

**Durum:** GEÇİCİ KARAR. Proje sahibi elle yapılan ağ testlerini sona bıraktı ("testler en son").
Son testte (120 ms gecikme, 2-4 oyuncu) doğrulanır; sorun çıkarsa CharacterController yoluna dönülür.
**Kayıt:** Claude Code · Vizyonla çelişen bir şey yok (vizyon yöntemi açık bırakıyor).

## Karar

| Ne | Yöntem |
|---|---|
| Oyuncu karakteri | **Photon Simple KCC 2.1.1** (`PlayerCharacterKcc`). Yatay hız ve zıplama kararı bizim test edilmiş `CharacterMotor`'umuzdan; çarpışma, yerçekimi, eşleme ve tahmin düzeltmesi KCC'den. |
| İtme/savrulma | Host karar verir. Yatay savrulma bizim yatay hızımıza yazılır, yukarı savrulma bir sonraki adımda KCC'ye zıplama itkisi olarak verilir (Simple KCC dikey hızı dışarıdan ayarlatmıyor). Savrulurken 0,35 sn girdi kilidi. |
| Bomba, kutu gibi nesneler | **Fusion Physics Addon `NetworkRigidbody`** (2.1'de tek bileşen; eski `NetworkRigidbody3D` yok). Runner'a `RunnerSimulatePhysics` eklenir. |
| Tick hızı | Fusion varsayılanı **64/sn** (planda yazan "60" seçeneği yok; 64 en yakın değer). |

## Neden KCC?
- Photon'un ağ oyunları için önerdiği karakter yöntemi; basamak, rampa ve kenarda kayma işleri hazır.
- Diğer oyuncuların karakterleri istemcide yeniden hesaplanmıyor (yalnızca yumuşatılıyor); 4 oyuncuda daha ucuz ve titremeye daha az açık.
- `NetworkCharacterController` Fusion'ın içinde "basit örnek" olarak duruyor; ileride kendi kodumuzla genişletmek zorunda kalırdık.

## Deneme sonuçları (Tek kişilik mod, MCP ile)
| Test | CharacterController | Simple KCC |
|---|---|---|
| Doğma, zeminde durma | ✅ | ✅ (Ground katmanı çarpışma listesine eklenince) |
| Savrulma (12 m/sn yatay + 4 m/sn yukarı) | 4,08 m | 4,08 m (aynı) |
| Kutu itme | ✅ | ✅ |
| Kutular ağ adımında düşüp üst üste duruyor | ✅ | ✅ |
| 2 oyunculu ağ bağlantısı (Host + Player 2) | — | ✅ bağlandı (proje sahibi: "başarılı") |

## Son testte bakılacaklar (ertelendi)
- 120 ms gecikmede: kendi hareket anında mı, diğerleri akıcı mı, itilen oyuncu titriyor/ışınlanıyor mu, kutular akıcı mı.
- Gerekirse `PlayerSpawner > useKccPrefab` kapatılıp aynı test CharacterController ile yapılır.
- Test bitince: deneme kodu (`Scripts/Network/Fusion/Spike/`) kalıcı yerine taşınır, kullanılmayan yöntem silinir.

## Bilinen tuzaklar
- KCC `CollisionLayerMask` varsayılanı yalnızca Default; **Ground (8) ve Player (9)** eklenmezse karakter zeminden düşer.
- KCC konumu yalnızca ağ adımı içinde değişir (`SetPosition` dışarıdan çağrılınca etkisiz).
- Yeni ağ prefab'ı kodla oluşturulursa `Tools > Fusion > Rebuild Prefab Table` çalıştırılmalı, yoksa "failed to be translated into a prefab id" hatası.
