# PubgClone

Unity 6000.7.1f1 · URP 17.7 · Netcode for GameObjects 3.3.1 · Relay / Lobby / Auth
Mobil (Android, IL2CPP ARM64) battle royale — 20 oyuncu, 600 m ada, 5 zone fazi.

## Sahne

`Assets/Scenes/Match.unity` — tek sahne. Icinde:

| Obje | Ne yapar |
|---|---|
| `Network` | NetworkManager + UnityTransport + NetBootstrap + MatchDirector + ZoneController + ProjectileSystem + LootSpawner + IslandGenerator |
| `Main Camera` | Local player'in kamerası (PlayerCamera tarafindan surulur) |
| `Sun` | Directional light |

UI tamamen kod ile kurulur (`GameUI` — `RuntimeInitializeOnLoadMethod`), sahnede Canvas yok.

## Kontroller

| Tus | Islev |
|---|---|
| WASD | Hareket |
| Fare | Bakis |
| Sol tik | Ates |
| Sag tik | ADS |
| Shift | Kos |
| C | Comel (basili tut) |
| Z | Yat (toggle) |
| Q / E | Egil |
| Space | Zipla |
| R | Sarjor |
| F | Al / etkilesim |
| V | TPP <-> FPP |
| H | Ilac |
| G | Silah degistir |

Mobil: sol-alt joystick, sag-alt ates + buton seti, sag yarim ekran bakis alani.
Tum girdi `InputHub` uzerinden gecer; klavye/fare ile dokunmatik ayni yuzeye yazar.

## Moduller

```
Assets/Scripts/
  Core/      GameInfo (katmanlar, sabitler), ItemDefs (silah/item tablosu),
             CombatTypes (hasar kurallari), InputHub, HudSignals
  Player/    PlayerMotor, PlayerCamera, PlayerInventory, PlayerLocalDriver
  Combat/    ProjectileSystem, WeaponController, Hitbox
  Loot/      LootSpawner, LootPickup, PlayerInteractor
  World/     IslandGenerator (1 km ada, 5 POI, ~250 yapi), BuildingFactory
  Zone/      ZoneController (5 faz)
  Net/       NetBootstrap (Relay/Lobby), MatchDirector, PlayerNet
  Bots/      BotBrain
  UI/        GameUI + paneller + MobileControls
  Visual/    VisualConfig (model yuvalari), PlaceholderArt, CharacterVisual
  Audio/     GameAudio (prosedurel ses uretimi, asset yok)
Assets/Editor/PubgBootstrap.cs   — katmanlar, prefab, sahne kurulumu
```

## Yeniden kurulum

Sahneyi/prefab'i sifirdan uretmek icin:

```
npx unity-mcp-cli compile
npx unity-mcp-cli exec 'PubgClone.EditorTools.PubgBootstrap.Run(); "ok"'
```

## Model degistirme

`VisualConfig` (`VisualConfig.Load()` → `Resources/VisualConfig.asset`, yoksa bos instance):

- `weaponAr47Model`, `weaponSmg9Model`, `weaponBolt98Model`, `weaponPistolModel`
- `playerModel`, `botModel`, `lootBoxModel`, `containerModel`

Slot bos ise primitive placeholder kullanilir. Model koymak icin `Assets/Resources/VisualConfig.asset`
olustur, alanlari doldur — kod degismez.

## Kararlar

- 4 silah: AR-47, SMG-9, BOLT-98, P92 (3 ana + tabanca)
- Projectile balistik (mermi ucusu + dusus, segment raycast)
- Kask + yelek L1-L3, bolge carpani (kafa 2.0x, uzuv 0.75x)
- Solo / Duo / Squad(4), 20 kisi, eksik dolunca bot
- Zone: 5 faz, 300/150/70/32/8 m, hasar 0.6 → 10 sn
- Loot: 400+ nokta, deterministik (seed), server "alindi" seti tutar
- Netcode: server-yetkili can/zirh, client-simule mermi, owner-yetkili hareket
- Hasar RPC'si: gonderici sahipligi + takim kontrolu + silah sahipligi dogrulanir; bomba tavani 120
- Iyilesme HealSeconds boyunca surer; sirt cantasi mermi tavanini 300 -> 500 cikarir
- UAZ: surucu client simulasyonu, MatchDirector.Vehicle NetworkVariable'lari ile replike
- Bot loot'u, olum sandigi ve silah takasi DropLootEverywhereRpc/LootTakenEverywhereRpc ile herkese yayinlanir
- Zone geri sayimi lobi bitene kadar calismaz

## Otomatik test

`Assets/Scripts/Test/AutoTestDriver.cs` — 113 kontrol, tek kosuda ~75 sn.
Editor menusu: **PubgClone/Auto Test** ya da:

```
npx unity-mcp-cli exec 'PubgClone.EditorTools.AutoTest.Run(); "started"'
```

Sonuc: `Logs/autotest.txt` (PASS/FAIL satirlari + toplam). Test gercek maci oynar:
hareket, kamera, envanter, balistik, zirh, zone, botlar, UI, mac sonu.

Kapsanan basliklar: A mac kurulumu (11) · B dunya (11) · C hareket (8) ·
D kamera (5) · E envanter/loot (13) · F savas (8) · G zone (9) · H botlar (5) ·
I UI (7) · J mac sonu (4).

## Cevrimici test (Relay + Lobby)

Iki proses gerekir:

```
# 1) Host — editor (menude PubgClone/Auto Test degil, asagidaki exec)
npx unity-mcp-cli exec 'UnityEngine.PlayerPrefs.SetInt(PubgClone.OnlineProbe.FlagKey,1); UnityEngine.PlayerPrefs.Save(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Match.unity"); UnityEditor.EditorApplication.isPlaying = true; "host"'

# 2) Istemci — ayri proses (Windows build)
builds/Windows/PubgClone.exe -onlineclient <KOD> -batchmode -nographics -logFile client.log
```

Kod `Logs/relay_code.txt` dosyasina yazilir. Sonuclar:
host -> `Logs/onlinetest.txt`, istemci -> `Builds/Windows/Logs/onlinetest.txt`.

Kapsam: anonim giris, Relay allocation + katilim kodu, Lobby kaydi ve oda listesinde
gorunme, istemci baglantisi, iki insan + botlar, istemcide deterministik ada + loot,
oyuncunun zeminde dogmasi.

Not: `ProjectSettings.asset` icinde `cloudEnabled: 1` olmali; `Assets/Resources/DefaultLit.mat`
URP/Lit shader'ini oyuncu build'ine tasir (yoksa build'de `Shader.Find` null doner).

## Ucus ve iniş

`Assets/Scripts/Net/FlightController.cs` — sunucu ada uzerinden bir hat secer (80 m/s, 190 m),
her istemci ayni (Start, End, Elapsed) degerlerinden ayni ucak konumunu hesaplar; ucus icin
ayri transform paketi gitmez.

`Assets/Scripts/Player/PlayerFlight.cs` — dort durum: 0 ucak, 1 serbest dusus, 2 parasut, 3 yer.
Sahip (owner) kendi govdesini surer; sunucu sadece durumu yazar ve gecisleri dogrular
(ucak -> serbest -> parasut -> yer, atlanamaz). Zipla butonu ucaktan atlatir, ancak ada
uzerinde olmak sart. 85 m'de parasut otomatik acilir (6 m/s).

## Minimap

`Assets/Scripts/UI/MinimapPanel.cs` — sol ust 190x190; `SampleHeight` ile 96x96 doku bir kez
uretilir, zone halkasi, POI isimleri, oyuncu oku (yaw) ve zone disi uyarisi + yon oku.

## Ekran goruntuleri

Hepsi `Builds/Windows/PubgClone.exe -autoshot <klasor>` ile oyunun kendisi tarafindan cekildi
(`Assets/Scripts/Test/AutoShot.cs` — menuden inise kadar bir solo mac oynar, tam kare alir).

| | |
|---|---|
| ![menu](docs/screenshots/01-menu.png) **1. Ana menu** — isim, mod, Oda Kur / Odaya Katil / Yerel Mac | ![plane](docs/screenshots/02-plane.png) **2. Ucak** — 190 m, ada altinda, ucus hatti 80 m/s |
| ![freefall](docs/screenshots/03-freefall.png) **3. Serbest dusus** — 55 m/s terminal, Z/F tusuyla atlama | ![chute](docs/screenshots/04-chute.png) **4. Parasut** — 85 m'de otomatik, 6 m/s inis |
| ![ground](docs/screenshots/05-ground.png) **5. Inis** — ada, yapilar, HUD | ![armed](docs/screenshots/06-armed.png) **6. Silahli HUD** — AR-47, KASK L2 / YELEK L2, 27/90 |
| ![hud](docs/screenshots/07-hud.png) **7. Mac ortasi** — kalan oyuncu, zone sayaci, kill feed | ![lobby](docs/screenshots/08-lobby.png) **8. Lobi** — katilim kodu, oda bilgisi, oda listesi |
| ![settings](docs/screenshots/09-settings.png) **9. Ayarlar** — hassasiyet, jiroskop, kamera, FPS panosu | ![credits](docs/screenshots/10-credits.png) **10. Krediler** — model ve ses kaynak listesi |
| ![results](docs/screenshots/11-results.png) **11. Sonuc** — sira, KILL / SURE / KALAN / TOPLAM kartlari | ![scoreboard](docs/screenshots/12-scoreboard.png) **12. Skorboard** — oyuncu, kill, can, bot etiketi |
| ![airdrop](docs/screenshots/13-airdrop.png) **13. Airdrop** — oyuncunun yanina inen kirmizi sandik | ![zone](docs/screenshots/14-zone.png) **14. Zone disi** — kirmizi vinyet + ZONE DISI uyarisi |

## Modelleri ekleme

Dosyalari su klasorlere at (glTFast 6.22 kurulu, `.glb` dogrudan import edilir):

```
Assets/Art/Weapons/ak47.glb
Assets/Art/Weapons/mp5.glb
Assets/Art/Weapons/fps_sniper.glb        (BOLT-98)
Assets/Art/Weapons/beretta_m92.glb
Assets/Art/Characters/tactical_soldier.glb
Assets/Art/Props/supply_crate.glb
Assets/Art/Props/container_lowpoly.glb
Assets/Art/Props/c17_plane.glb
```

Ya da token ile: `set SKETCHFAB_TOKEN=... && python docs/asset-research/sketchfab_download.py`

Sonra `Assets/Resources/VisualConfig.asset` icindeki 8 yuva doldurulur:
`weaponAr47Model`, `weaponSmg9Model`, `weaponBolt98Model`, `weaponPistolModel`,
`playerModel`, `botModel`, `lootBoxModel`, `containerModel`.
Yuva bos kalirsa primitive placeholder kullanilir.

## Ses

`Assets/Resources/Audio/` — 25 CC0 kayit (Freesound), 44.1 kHz mono WAV. `GameAudio` once
dosyaya bakar, dosya yoksa eski senteze duser. Yeni cagrilar: `PlayGunshot(pos, vol, weaponId)`,
`PlayReload(pos, weaponId)`, `PlayFootstep(pos, vol, surface)`, `PlayHitmarker`,
`PlayHeadshot`, `PlayKillConfirm`, `PlayParachute`, `PlayPickup`, `PlayLand`, `PlayBodyFall`,
`SetPlaneVolume`. Kaynak listesi: `CREDITS.md`.

## Bilinen gorsel notlar

- Player build'de iki shader tugla: `Assets/Resources/DefaultLit.mat` (URP/Lit) ve
  `DefaultTerrain.mat` (URP/Terrain/Lit). Resources'ta olmazlarsa `Shader.Find` null doner
  ve ada magenta cikar. Terrain icin ayrica prosedurel `TerrainLayer` gerekir, yoksa beyaz olur.
- Karakterde animasyon yok (`CharacterVisual` primitives); animasyonlu model icin Animator
  katmani ayri is.

## Model import (Art/ -> Prefabs/Art -> VisualConfig)

`Assets/Art/` altina atilan ham Sketchfab dosyalari (GLB/FBX/OBJ) `PubgClone/Wire Art`
menusu ile oyuna alinir (`Assets/Editor/ArtWiring.cs`):

- materyalleri URP/Lit'e cevirir (kanal kopyalama dahil),
- hedef boyuta olcekleme yapar, uzun ekseni +Z namlu yapar, tabani y=0'a indirir,
- `Muzzle` child'i ekler, collider/rigidbody'leri siler,
- `Assets/Prefabs/Art/*.prefab` olarak kaydeder,
- `Assets/Resources/VisualConfig.asset` yuvalarini doldurur.

Su an bagli: AR47 (ak47-animated.fbx), Bolt98 (Kar98k 13 OBJ parcasi birlestirildi),
P92 (arms@beretta.fbx), LootCrate (Open Lid.fbx), Soldier (soldier.glb, 23 klip +
`Soldier.controller`, `SoldierAnimator` motor durumuna gore klip secer).

Kar98k ayri OBJ parcalari olarak geldi (`model_0..12.obj`); ArtWiring hepsini tek
kok altinda birlestirir.

## Ekran goruntuleri (guncel)

`docs/screenshots/` — oyunun kendi `-autoshot` turu (masaustu build, 1600x900, 14 kare):
01-menu, 02-plane, 03-freefall, 04-chute, 05-ground, 06-armed, 07-hud, 08-lobby,
09-settings, 10-credits, 11-results, 12-scoreboard, 13-airdrop, 14-zone.

`docs/screenshots/mobile/` — telefonda (Xiaomi 2201116TG, 2400x1080) alinan kareler:
`menu.png` yeni PUBG tarzi ana menu (istatistik kartinda TOPLAM MAC 1 gorunuyor).
