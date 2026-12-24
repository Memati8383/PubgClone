# PubgClone

Unity 6000.7.1f1 · URP 17.7 · Netcode for GameObjects 3.3.1 · Relay / Lobby / Authentication

Tek sahneden çalışan, mobil öncelikli (Android IL2CPP ARM64) 20 kişilik battle royale prototipi.
600 × 600 m prosedürel ada, 5 POI, 5 zone fazı, balistik mermi, zırhlı hitbox modeli, loot,
botlar, airdrop, UAZ, paraşütlü iniş ve tamamen kodla inşa edilen Türkçe arayüz.

---

## Özellikler

- **20 oyuncu** — Solo / Duo / Squad(4). Eksik koltuklar botlarla dolar.
- **Prosedürel ada** — seed ile deterministik; istemci ve sunucu aynı haritayı kendi başına üretir.
- **5 POI** — Askeri Üs, Liman, Köy, Fabrika, Tepe. Her POI'de enterable bina, prop ve loot.
- **Uçak / serbest düşüş / paraşüt** — sunucunun seçtiği hat, 80 m/s uçuş, 85 m'de otomatik paraşüt.
- **4 silah** — AR-47, SMG-9, BOLT-98, P92. Balistik mermi, sekmeli geri tepme, şarjör, reload.
- **Hitbox + zırh** — Kask/Yelek L1–L3; kafa 2.0×, uzuv 0.75×; zırh absorpsiyonu ve aşınması.
- **Loot ekonomisi** — 400+ loot noktası; silah, mermi, medikal, bomba, zırh ve sırt çantası (mermi tavanı 300 → 500).
- **Zone** — 5 faz: 312 → 180 → 90 → 42 → 19 → 5 m; artan hasar 0.6 → 10 DPS.
- **Botlar** — düşman görme, ateş, loot toplama, geri çekilme, zone'a dönme, silah seçme.
- **Airdrop** — 90 s sonra ilk sandık, 120 s aralıkla; BOLT-98 + L3 kask + L3 yelek.
- **UAZ** — POI başına bir araç; sürücü client simülasyonu, yakıt tüketimi, replike durum.
- **Revive** — Duo/Squad'da 2.5 m içindeki düşmüş takım arkadaşını kaldırma.
- **Arayüz** — Ana menü, lobi, HUD, skorboard, ayarlar, krediler, sonuç ekranı; tek canvas, kodla kurulur.
- **Minimap** — 96² yükseklik dokusu, zoom, POI etiketleri, zone halkası, takım noktaları, uçuş rotası.
- **Animasyon** — silahlı ve çömelme hareketleri 2D directional blend tree, silahsız hareket 1D hız blend'i; hız ve yön parametrelerinden sürülür.
- **Ses** — 25 CC0 kayıt + runtime sentez fallback'i; 3D havuz, uzak silah katmanı, loop'lar.
- **Test** — 113 otomatik uçtan uca kontrol, 11 online kontrol, 59 PlayBot kontrolü.

---

## Sahne

`Assets/Scenes/Match.unity` — tek sahne. İçinde:

| Obje | Ne yapar |
|---|---|
| `Network` | `NetworkManager` + `UnityTransport` + `NetBootstrap` |
| `NetworkSystems` | `MatchDirector`, `ZoneController`, `FlightController`, `ProjectileSystem`, `LootSpawner`, `IslandGenerator` |
| `Main Camera` | Local oyuncunun kamerası (`PlayerCamera` sürer), `AudioListener` |
| `Sun` | Directional light |

UI sahnede yoktur: `GameUI` `RuntimeInitializeOnLoadMethod` ile kendini kurar.
Oyuncu prefabı: `Assets/Prefabs/Player.prefab` (CharacterController, NetworkObject,
NetworkTransform owner-authority, tüm gameplay bileşenleri ve 3 hitbox).

---

## Kontroller

### Masaüstü

| Tuş | İşlev |
|---|---|
| W A S D | Hareket |
| Fare | Bakış |
| Sol tık | Ateş |
| Sağ tık | ADS / nişan |
| Shift | Koşma |
| C (basılı) | Çömelme |
| Z | Yatma (toggle) |
| Q / E | Sağa / sola eğilme |
| Space | Zıplama · uçaktan atlama |
| R | Şarjör değiştir |
| F | Etkileşim (loot, araç, revive, airdrop) |
| V | TPP ↔ FPP |
| H | En iyi ilacı kullan |
| G | Silah değiştir |
| 4 | Bomba at |
| Tab | Skorboard |
| F3 | FPS/MS/OBJ panosu |

### Mobil

- Sol alt: sanal joystick.
- Sağ yarı: bakış alanı + dokunmatik dünya tıklaması (loot veya araç).
- Sağ alt: ateş, nişan, şarjör, zıpla, şifa, bomba, silah, bakış.
- Sol üst küme: çömel, yat, sola eğil, sağa eğil, koş.

Tüm girdi `InputHub` üzerinden akar; klavye, fare ve dokunmatik aynı yüzeye yazar.
Masaüstü build'de mobil katman otomatik gizlenir.

---

## Mimari

```
Assets/Scripts/
  Core/
    GameInfo.cs          Katmanlar, sabitler (20 oyuncu, 600 m, 5 faz), maske çözümü
    CombatTypes.cs       HitZone, ArmorTier, DamageInfo, DamageRules
    ItemDefs.cs          Silah/eşya tablosu (tek gerçeklik kaynağı)
    InputHub.cs          Klavye + fare + dokunmatik tek girdi yüzeyi
    HudSignals.cs        HUD ile gameplay arasında statik event hub
  Player/
    PlayerMotor.cs       Karakter kontrolü, duruşlar, su, adım sesi
    PlayerCamera.cs      TPP/FPP, ADS, eğilme, recoil, gyro, kamera çarpışması
    PlayerLocalDriver.cs Frame sırası: girdi → kamera → görünürlük → hareket
    PlayerInventory.cs   Server-yetkili 2 slot, mermi, med, zırh, sırt çantası
    PlayerFlight.cs      Uçak / serbest düşüş / paraşüt / yer
    PlayerRevive.cs      Takım arkadaşı kaldırma etkileşimi
    DeathCamera.cs       Ölüm sonrası katil kamerası
  Combat/
    WeaponController.cs  Ateş, reload, recoil, ADS, silah görseli (local + remote)
    ProjectileSystem.cs  Havuzlanmış balistik mermi, segment raycast, hit tespiti
    Hitbox.cs            Hasar alabilir collider (Head/Torso/Legs)
    GrenadeSim.cs        Bomba fiziği, fünye, alan hasarı
    MiniPuff.cs          Impact efekti
  Loot/
    LootSpawner.cs       Deterministik loot, catalog, dropped crate yayını
    PlayerInteractor.cs  En yakın loot etkileşimi
  World/
    IslandGenerator.cs   Terrain, POI, spawn, waypoint, loot noktaları, okyanus
    BuildingFactory.cs   Tek mesh'e birleştirilmiş kapı/pencere boşluklu binalar
    IslandDressing.cs    Birleştirilmiş bitki/prop mesh'leri (collider'sız)
    ProceduralTextures.cs Çim ve beton dokuları
    VehicleUaz.cs        Sürücü simülasyonu + uzak lerp
  Zone/
    ZoneController.cs    5 fazlı blue zone, sunucu zaman çizelgesi
  Net/
    NetBootstrap.cs      Auth, Relay, Lobby, reconnect
    MatchDirector.cs     Maç yaşam döngüsü, spawn, airdrop, skor, sonuç
    MatchDirector.Vehicle.cs  Araç NetworkVariable ve RPC'leri
    PlayerNet.cs         Can, zırh, deploy, hasar doğrulama, ses yayını
    FlightController.cs  Deterministik uçak rotası
  Bots/
    BotBrain.cs          Sunucu taraflı bot AI (5 durum)
  UI/
    GameUI.cs            Canvas, ekran geçişleri, reconnect overlay
    UIBuild.cs           Kodla UI yardımcıları (sprite, kart, buton, toggle)
    MainMenuPanel.cs     Ana menü, mod, istatistik, isim
    LobbyPanel.cs        Oda kodu, oda listesi, host başlat
    HudPanel.cs          Can, silah, meds, kill feed, skorboard, zone, perf
    MinimapPanel.cs      Minimap + tam harita
    MobileControls.cs    Joystick, look pad, aksiyon butonları
    SettingsPanel.cs     Hassasiyet, gyro, FPS, kamera, krediler
    ResultsPanel.cs      Maç sonu sonuç kartları
  Visual/
    VisualConfig.cs      26 model yuvası (Resources/VisualConfig.asset)
    PlaceholderArt.cs    Model yoksa primitive silah/karakter
    CharacterVisual.cs   Karakter görseli + FPP gizleme
    PlaneVisual.cs       Prosedürel kargo uçağı
    ParachuteVisual.cs   Paraşüt açılma animasyonu
    CinematicIntro.cs    Lobi kapanış kamerası
    SoldierAnimator.cs / LocomotionAnimator.cs / MeshyAnimator.cs  Rig bazlı animasyon
                                     (MeshyAnimator = CharacterCh15Blend parametre sürücüsü)
  Audio/
    GameAudio.cs         Havuzlu 3D ses, uzak silah katmanı, sentez fallback
Assets/Editor/
  PubgBootstrap.cs       Katmanlar, prefab, sahne, materyaller, Android/Windows build
  ArtWiring.cs           GLB/FBX → prefab → VisualConfig
  PackWiring.cs / ProRifleWiring.cs / SeaWiring.cs / UnarmedOptimize.cs
  AutoTest.cs / PlayBotEditor.cs / AnimTest.cs
```

---

## Oyun döngüsü

1. `GameUI` açılır, ana menü gösterilir.
2. Host `Oda Kur` / `Maç Bul` (oda tarayıcısı) / `Yerel Maç` seçer.
3. `MatchDirector.BeginMatchServer` ada + loot + zone'u kurar, lobi sayacını başlatır.
4. Lobi ekranı oda kodunu, oyuncu sayısını ve oda listesini gösterir; host `BAŞLA` ile sayacı atlar (yoksa 30 s sonra kendiliğinden kapanır).
5. Uçak rotası seçilir, herkes `ModePlane`'e geçer, sinematik oynar.
6. Zıpla → serbest düşüş → 85 m'de paraşüt → zemine iniş.
7. Loot, çatışma, araç, airdrop, zone.
8. Tek oyuncu kalınca `MatchOver` → sonuç ekranı + maç istatistikleri kaydı.

---

## Ağ ve yetki modeli

- **Sunucu-yetkili sayılar:** can, zırh, envanter, mermi, med, skor, zone, airdrop, araç durumu.
- **İstemci-simüle mermi:** atıcı kendi mermisini uçurur; isabet edince sunucuya hasar isteği yollar.
  Sunucu silah sahipliğini, takım ilişkisini ve atış hızını doğrular; hasarı **item tablosu + hit zone** üzerinden
  yeniden hesaplar (client'ın gönderdiği float hasar miktarına güvenilmez).
- **Bomba:** yön client'tan, başlangıç noktası sunucudaki gövde konumundan alınır.
- **Araç:** yalnızca sürücü gövdesini sahiplenen client state/exit RPC'si gönderebilir.
- **Loot:** client sadece loot id bildirir; item ve miktar sunucudaki katalogdan çözülür.
- **Dünya:** seed ile her istemcide deterministik üretilir; loot ve uçak rotası ek paket gerektirmez.
- **Ses:** silah ve adım sesleri RPC ile yayınlanır; 120 m içi 3D ses, dışı ayrı uzak katman.
- **Takımlar:** Duo/Squad'da insanlar sırayla 1, 2… takım kimliği alır; botlar 100+ aralığında kalır.

---

## Yeniden kurulum ve build

```bash
npx unity-mcp-cli compile
npx unity-mcp-cli exec 'PubgClone.EditorTools.PubgBootstrap.Run(); "ok"'
```

Menüden build:

- **PubgClone/Build Android** → `Builds/PubgClone.apk`
- **PubgClone/Build Android Dev** → `Builds/PubgClone_dev.apk`
- **PubgClone/Build Windows Client** → `Builds/Windows/PubgClone.exe`

Gereksinim: `ProjectSettings.asset` içinde `cloudEnabled: 1`; `Assets/Resources/DefaultLit.mat` ve
`DefaultTerrain.mat` player build'ine shader'ları taşır.

---

## Otomatik test

`Assets/Scripts/Test/AutoTestDriver.cs` — gerçek bir maçı oynar, tek koşuda ~75 s, 113 kontrol.

```bash
npx unity-mcp-cli exec 'PubgClone.EditorTools.AutoTest.Run(); "started"'
```

Sonuç: `Logs/autotest.txt`.

Kapsam: maç kurulumu, dünya determinizmi, hareket, kamera, envanter, loot güvenliği,
hasar tavanı, savaş, zone, botlar, UI geçişleri, mobil ateş, revive kuralı, airdrop,
araç, yüzme, animasyon durumları, maç sonu.

Diğer testler:

- **PlayBot** — menüden inip oynayan otopilot; `Logs/playbot.txt` (59 kontrol).
- **OnlineProbe** — Relay + Lobby ile iki proses; `Logs/onlinetest.txt` (11 kontrol).

### Çevrimiçi test

```bash
# 1) Host — editör
npx unity-mcp-cli exec 'UnityEngine.PlayerPrefs.SetInt(PubgClone.OnlineProbe.FlagKey,1); UnityEngine.PlayerPrefs.Save(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Match.unity"); UnityEditor.EditorApplication.isPlaying = true; "host"'

# 2) İstemci — Windows build
Builds/Windows/PubgClone.exe -onlineclient <KOD> -batchmode -nographics -logFile client.log
```

Katılım kodu `Logs/relay_code.txt` dosyasına yazılır.

---

## Model ve asset değiştirme

Model dosyalarını `Assets/Art/` altına koyup **PubgClone/Wire Art** menüsünü çalıştır:
materyaller URP/Lit'e çevrilir, hedef boyuta ölçeklenir, uzun ekseni +Z namlu olur,
taban y = 0'a indirilir, `Muzzle` child'ı eklenir, collider/rigidbody'ler silinir,
`Assets/Prefabs/Art/*.prefab` olarak kaydedilir ve `Assets/Resources/VisualConfig.asset`
yuvaları doldurulur.

`VisualConfig` yuvaları: 4 silah, `playerModel`, `botModel`, `lootBoxModel`,
`containerModel`, loot eşya modelleri (`itemBandageModel`, `itemAmmoBoxModel`,
`itemMedBagModel`, `itemBackpackModel`, `itemVestModel`, `itemHelmetModel`),
çevre prop'ları (`tentModel`, `watchtowerModel`, `barrelModel`, `rockModel`,
`bushModel`, `treeModel`, `treeModelB`, `treeModelC`), `planeModel`, `vehicleUazModel`,
`parachuteModel`, `seaModel`. Yuva boşsa primitive placeholder kullanılır.

Animasyon: `SoldierAnimator`, `LocomotionAnimator`, `MeshyAnimator` state adına göre klip oynatır.
Yeni klip seti için ilgili controller'daki state adlarını eşleştir.

---

## Ses

`Assets/Resources/Audio/` — 25 CC0 kayıt (Freesound, 44.1 kHz mono WAV). `GameAudio` önce dosyaya bakar,
yoksa kendi senteziyle üretir. Çağrılar: `PlayGunshot(pos, vol, weaponId)`, `PlayReload`,
`PlayFootstep`, `PlayHitmarker`, `PlayHeadshot`, `PlayKillConfirm`, `PlayParachute`,
`PlayPickup`, `PlayLand`, `PlayBodyFall`, `SetPlaneVolume`. Kaynak listesi: `CREDITS.md`.

---

## Ekran görüntüleri

`docs/screenshots/` — oyunun kendi `-autoshot` turu (1600×900):

| | |
|---|---|
| ![menu](docs/screenshots/01-menu.png) 1. Ana menü | ![plane](docs/screenshots/02-plane.png) 2. Uçak |
| ![freefall](docs/screenshots/03-freefall.png) 3. Serbest düşüş | ![chute](docs/screenshots/04-chute.png) 4. Paraşüt |
| ![ground](docs/screenshots/05-ground.png) 5. İniş | ![armed](docs/screenshots/06-armed.png) 6. Silahlı HUD |
| ![hud](docs/screenshots/07-hud.png) 7. Maç ortası | ![lobby](docs/screenshots/08-lobby.png) 8. Lobi |
| ![settings](docs/screenshots/09-settings.png) 9. Ayarlar | ![credits](docs/screenshots/10-credits.png) 10. Krediler |
| ![results](docs/screenshots/11-results.png) 11. Sonuç | ![scoreboard](docs/screenshots/12-scoreboard.png) 12. Skorboard |
| ![airdrop](docs/screenshots/13-airdrop.png) 13. Airdrop | ![zone](docs/screenshots/14-zone.png) 14. Zone dışı |

Mobil kareler: `docs/screenshots/mobile/`.

---

## Bilinen notlar ve sınırlar

- Karakter animasyonları rig'e göre üç ayrı sürücüde; Ch15 kontrolcüsü blend tree (Armed/Crouch 2D directional, Unarmed 1D hız), diğer iki rig klip bazlı.
- Bot yönlendirmesi NavMesh kullanmaz: düz hedef + sıkışma sayacı.
- Hareket owner-authoritative (NetworkTransform), sunucu hız doğrulaması yok.
- Yerçekimi/bomba ve mermi fiziği deterministik ama sunucu tarafı mermi doğrulaması yok
  (istemci-simüle mermi modeli); hasar miktarı ve silah sahipliği sunucuda doğrulanır.
- Prosedürel dokular CPU'da üretilir; maç başlangıcında bir kere maliyetlidir.
- Lobi 30 s sayacı host `BAŞLA` ile atlanabilir.

---

## Lisans / kaynaklar

Üçüncü taraf model ve ses kaynakları `CREDITS.md` içinde listelenmiştir.
