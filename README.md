# PubgClone

Unity 6000.7.1f1 · URP 17.7 · Netcode for GameObjects 3.3.1 · Relay / Lobby / Auth
Mobil (Android, IL2CPP ARM64) battle royale — 20 oyuncu, 1 km ada, 5 zone fazi.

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

## Otomatik test

`Assets/Scripts/Test/AutoTestDriver.cs` — 81 kontrol, tek kosuda ~70 sn.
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
