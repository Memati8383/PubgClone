# PUBGClone — Ses, Model ve Animasyon Adayları

**Araştırma tarihi:** 23 Aralık 2026 · **Durum:** yalnızca araştırma; hiçbir ses/model indirilmedi.

**Proje:** Unity 6000.7.1, URP 17.7, Android/ARM64, 20 kişilik battle royale. Bu belge, şu anda placeholder olan görseller ve `GameAudio` içinde prosedürel üretilen sesler için internette bulunmuş, lisansı ve teknik verisi doğrulanmış adayları listeler.

## Nasıl araştırıldı / nasıl okunmalı

- **Sketchfab public search API** (`downloadable=true`, yalnızca **CC0 ve CC-BY**): 638 tekil model adayı tarandı; kısa listede 63 tekil model var. Animasyon araması `animated=true` ile yapıldı.
- **Freesound**: yalnızca `license:"Creative Commons 0"` filtresi; 549 tekil aday + birkaç ek arama. Kısa listeye giren **67 kaydın kendi sayfası tek tek açılıp CC0 bağlantısı doğrulandı**.
- **Elle doğrulanan diğer kaynaklar:** Kenney (CC0), Sonniss GDC (ticari kullanıma açık, atıf yok), OpenGameArt (CC0 / CC-BY), Mixkit (kendi lisansı).
- **Hiçbir model, ses, doku veya önizleme resmi indirilmedi.** JSON dosyaları yalnızca meta veri ve önizleme URL'leri içerir.
- **Yüz:** Sketchfab `faceCount` değeri; üçgen sayısı bunun ~2 katı olabilir. Kabaca mobil hedef: silah ≤10–15k, karakter ≤30k yüz (LOD ile daha da düşük).
- **GLB:** Sketchfab API'nin `archives.glb.size` değeri; doku dahil paket boyutu. 4K/8K dokular mobilde 1K–2K'ya düşürülmeli. `doku yok` = GLB'de doku sayısı 0 (düz malzeme).
- **Anim:** `animationCount`. Bazı modellerde 1 animasyon içinde birden çok hareket bölümü vardır; bunlar Not sütununda yazıyor.
- **Beğeni** ve indirme sayısı yalnızca topluluk sinyali; kalite garantisi değil. Karar öncesi Sketchfab/Freesound önizlemesine bakın.
- Tüm Sketchfab adayları kontrol gününde indirilebilirdi (`isDownloadable=true`) ve CC0/CC-BY lisanslıydı. **CC-BY'de yazar adı + bağlantı zorunlu**, CC0'da zorunlu değil.

## Hızlı karar tablosu

| İhtiyaç | İlk denenecek aday | Neden | Yedek |
|---|---|---|---|
| AR-47 | [Ak47 — wburton](https://sketchfab.com/models/831519a097d84e079fd8bc4b15e5b57d) | 3,35k yüz, **9 animasyon**, 9,27 MB; hem model hem FPS animasyonu | [AK 47 PBR — ErhanMatur](https://sketchfab.com/models/16f2058586d643818871bfb1a90f47a1) (17,9k yüz, 5,88 MB, statik) |
| SMG-9 | [Mp5 — Long Nguyễn](https://sketchfab.com/models/fa9b8914fda34acb9a54fa64e99d5608) + [SMG FPS Animations — Cransh](https://sketchfab.com/models/ca37ea9148dc4fcc9cc632175d311b23) | 1,87k yüz / 0,45 MB model; ayrı 8 animasyonlu SMG paketi | [Animated MP5 — JUST](https://sketchfab.com/models/19278d5f4a334f4abf320bc303ff9be1) (3 anim, 31,2k yüz) |
| BOLT-98 | [Low-Poly Kar98K — TastyTony](https://sketchfab.com/models/d0ffca9b52864541ae5adbafb8d14064) + [FPS animations sniper rifle — Cransh](https://sketchfab.com/models/c15ae8393d824f5b929e3f69691cdd31) | 3,5k yüz / 0,20 MB model; 6 animasyonlu keskin nişancı paketi | [Kar98k Free Model — Danya](https://sketchfab.com/models/e88c90c8e203401fa28e8f4ef03e657f) (10,7k yüz, 645 beğeni) |
| P92 | [Beretta M92 — Lolik123654](https://sketchfab.com/models/b2f1e4ad5d4646859116e9a92c0ffb2b) | P92 ≈ Beretta 92 isim eşleşmesi; 2,2k yüz, 0,17 MB | [Colt M1911 — Ole Gunnar Isager](https://sketchfab.com/models/26adfd631730494ab0fc80c806eada77) (926 beğeni, 1 anim) |
| Karakter / bot | [Tactical Soldier (game ready) low poly](https://sketchfab.com/models/2bfce585144d4403a3ddf76a0e65767a) | 24,1k yüz, **10 savaş animasyonu**, 1K doku, 24,54 MB | [Modern Army Soldier (+24 animasyon)](https://sketchfab.com/models/37566d930fa7404f87847b7fca8dca97) — kapsam çok iyi, doku 128px (görsel kontrol); [Survivor](https://sketchfab.com/models/d13155dadb914e9cb8c2998f638ddc02) 12,9k yüz, 2,84 MB |
| Loot sandığı | [Supply Crate (Open Animation)](https://sketchfab.com/models/c3845d3a4dfa41f683718ef669eabb96) | 570 yüz, 1 açılma animasyonu, 14,14 MB | [Game Ready Loot Crate](https://sketchfab.com/models/1f8f587ee25c4554a8cd10cd66ec2179) (6,56k yüz, 310 beğeni) |
| Konteyner | [Classic Shipping Container](https://sketchfab.com/models/772f4be391a245f699c54e6cf157c58d) | 17,1k yüz, 12,34 MB, 862 beğeni | [Shipping container (low poly)](https://sketchfab.com/models/e3e3d65dd11a4d568892f63f36228ee7) (70 yüz) |
| Ses seti | [Freesound CC0 kısa listesi](#sesler) — özellikle [AK47 loop](https://freesound.org/people/GaryQ/sounds/111045/), [9mm pistol shot](https://freesound.org/people/michorvath/sounds/427592/), [Sniper Shot](https://freesound.org/people/LeMudCrab/sounds/163460/) | 67 doğrulanmış CC0 kayıt; mevcut 9 sentetik sesin tamamı karşılanıyor | [Kenney](https://kenney.nl/assets/category:Audio) (UI/darbe) + [Sonniss](https://sonniss.com/gameaudiogdc) (yüksek kaliteli geniş arşiv) |

> Not: SMG-9 için MP5, BOLT-98 için Kar98k, AR-47 için AK-47/AKM ve P92 için Beretta/M1911 seçildi; bunlar oyunun 4 silahına birebir değil, tür/görünüm benzerliği üzerinden aday. Animasyon paketleri çoğunlukla farklı silah rig'leri için hazır; **retarget/uyarlama işi gerekir**.

## Sesler

Aşağıdaki **67 kaydın tamamı Freesound'da CC0 1.0** ve kendi sayfalarından lisans doğrulaması yapıldı (23.12.2026). Bağlantılar doğrudan ses sayfasına gider; dosya indirilmedi. Süreler kaydın tamamıdır — oyuna genellikle bir bölümünü kesip kullanmak gerekir.

### Silah ateşi

| Ses | Süre | Not |
|---|---:|---|
| [AK47 loop.wav](https://freesound.org/people/GaryQ/sounds/111045/) — GaryQ | 1,63 sn | **AR-47 birincil adayı:** AK-47 atışı, döngüye uygun. |
| [M4 Assault rifle firing.wav](https://freesound.org/people/mnslugger20/sounds/259758/) — mnslugger20 | 11,60 sn | AR alternatifi: M4 kısa seri atışlar (11,6 sn); tek atışlara kesilebilir. |
| [Thompson SMG Shot](https://freesound.org/people/wadaltmon/sounds/258198/) — wadaltmon | 0,23 sn | **SMG-9 birincil adayı:** tek, kısa SMG atışı. |
| [smgshoot2.wav](https://freesound.org/people/tehlordoswag420/sounds/249779/) — tehlordoswag420 | 21,47 sn | SMG alternatifi: çoklu SMG atışı (21,5 sn). |
| [Sniper Shot](https://freesound.org/people/LeMudCrab/sounds/163460/) — LeMudCrab | 0,67 sn | **BOLT-98 birincil adayı:** tek, güçlü tüfek atışı. |
| [Rifle Shots](https://freesound.org/people/bananplyte/sounds/452154/) — bananplyte | 10,00 sn | BOLT-98 alternatifi: gerçek Sako85 av tüfeği kaydı (10 sn). |
| [9mm pistol shot](https://freesound.org/people/michorvath/sounds/427592/) — michorvath | 1,66 sn | **P92 birincil adayı:** 9mm tabanca atışı. |
| [Distant Gunfire](https://freesound.org/people/iainmccurdy/sounds/842326/) — iainmccurdy | 7,64 sn | Uzaktan gelen iki tüfek atışı; 3D mesafe/uzak katman için. |
| [Distant Three Round Burst](https://freesound.org/people/adrilahan/sounds/337242/) — adrilahan | 2,10 sn | Uzak üçlü seri; arka plan çatışma sesi. |

### Şarjör ve silah mekaniği

| Ses | Süre | Not |
|---|---:|---|
| [Assault Rifle Reload](https://freesound.org/people/qubodup/sounds/815879/) — qubodup | 1,87 sn | AR-47 şarjör değişimi (1,87 sn). |
| [mp7 reload sound.mp3](https://freesound.org/people/GFL7/sounds/276962/) — GFL7 | 3,58 sn | SMG-9 şarjör değişimi (MP7 kaydı, 3,58 sn). |
| [Bolt Action Rifle Reload](https://freesound.org/people/AugustSandberg/sounds/508747/) — AugustSandberg | 25,72 sn | BOLT-98 sürgü çekme: 25,7 sn içinde çok sayıda tekrar; en iyi bölüm kesilmeli. |
| [1911 Reload](https://freesound.org/people/nioczkus/sounds/396331/) — nioczkus | 1,01 sn | P92 / tabanca şarjör değişimi; kısa ve net. |
| [A rifle being dry fired once](https://freesound.org/people/ser%C3%B8ut%C5%8Dnin--depriv%C9%99d/sounds/725402/) — serøutōnin--deprivəd | 0,52 sn | Kuru tetik / boş tık sesi. |
| [Holster Pistol](https://freesound.org/people/nioczkus/sounds/388819/) — nioczkus | 1,48 sn | Silah değiştirme / kılıfa alma. |
| [Brass bullet shell casing drop onto concrete, multiple takes](https://freesound.org/people/GrayJoy/sounds/210102/) — GrayJoy | 14,04 sn | Kovan düşmesi: çoklu alım; tek kovan sesi olarak kesilebilir. |

### İsabet, sekme ve kill geri bildirimi

| Ses | Süre | Not |
|---|---:|---|
| [VisceralBulletImpacts.wav](https://freesound.org/people/u1769092/sounds/423301/) — u1769092 | 2,47 sn | Ete isabet: birden çok ıslak darbe + ıslık; tek tek kesilebilir. |
| [body_hit.wav](https://freesound.org/people/insanity54/sounds/276600/) — insanity54 | 0,84 sn | Kısa gövde isabeti; vuruş geri bildirimi alternatifi. |
| [bullet ricochet.wav](https://freesound.org/people/aust_paul/sounds/30932/) — aust_paul | 2,36 sn | Metal sekme: tek dosyada 4 varyasyon. |
| [Single Rock hit dirt 2.wav](https://freesound.org/people/worthahep88/sounds/319229/) — worthahep88 | 1,51 sn | Toprak isabeti (kurşun simülasyonu için kaydedilmiş). |
| [Real Bullet Flyby Sound](https://freesound.org/people/qubodup/sounds/855248/) — qubodup | 0,08 sn | Kurşun geçişi / ıslık; çok kısa (0,08 sn). |
| [Hitmarker Sound Effect.mp3](https://freesound.org/people/aruscio28/sounds/322640/) — aruscio28 | 0,43 sn | Hitmarker (isabet onayı); 7,9 bin indirme ile popüler. |
| [Hitmarker Sound Effect](https://freesound.org/people/User391915396/sounds/570335/) — User391915396 | 0,19 sn | Hitmarker alternatifi; daha kısa (0,19 sn). |
| [Headshot sound](https://freesound.org/people/MadPanCake/sounds/660769/) — MadPanCake | 0,44 sn | Kafa vuruşu vurgusu. |
| [Kill Sound/Impact](https://freesound.org/people/MadPanCake/sounds/660768/) — MadPanCake | 1,59 sn | Kill / ölüm onayı için metalik darbe. |

### Ayak sesleri ve hareket

| Ses | Süre | Not |
|---|---:|---|
| [Footsteps_6_Dirt_shoe.wav](https://freesound.org/people/monte32/sounds/353799/) — monte32 | 6,30 sn | Toprak/çakıl: 6 mono adım, tek tek kesilebilir. |
| [footsteps grass.wav](https://freesound.org/people/Yuval/sounds/206030/) — Yuval | 35,00 sn | Çimen üzerinde yürüme (35 sn). |
| [Footsteps on concrete](https://freesound.org/people/florianreichelt/sounds/459964/) — florianreichelt | 19,84 sn | Beton adımları (19,84 sn). |
| [Footsteps on hollow wood](https://freesound.org/people/florianreichelt/sounds/459970/) — florianreichelt | 26,97 sn | Ahşap zeminde adımlar (26,97 sn). |
| [Hiking Boot Footsteps on Stone](https://freesound.org/people/Fission9/sounds/521590/) — Fission9 | 3,55 sn | Taş zeminde bot adımları: 6 adım, 3,55 sn. |
| [jump_land.wav](https://freesound.org/people/nhill2003/sounds/572459/) — nhill2003 | 0,42 sn | Zıplama inişi (0,42 sn). |
| [BODY FALL - V HVY - DIRT](https://freesound.org/people/leonelmail/sounds/504626/) — leonelmail | 1,63 sn | Ağır gövde düşüşü; ölüm/çöküş. |
| [Jump Landing.wav](https://freesound.org/people/Shamewap/sounds/389678/) — Shamewap | 18,69 sn | Teçhizatla iniş (çanta/teçhizat düşüşü); paraşüt inişi için iyi. |

### Oyuncu, eşya ve sağlık

| Ses | Süre | Not |
|---|---:|---|
| [Voice_AdultMale_PainGrunts_09.wav](https://freesound.org/people/MrFossy/sounds/547209/) — MrFossy | 0,32 sn | Erkek acı iniltisi (0,32 sn). |
| [Male Grunts](https://freesound.org/people/Kodack/sounds/256603/) — Kodack | 7,95 sn | Alternatif acı/çaba iniltileri; birkaç varyasyon (7,95 sn). |
| [Male Death Sound](https://freesound.org/people/Blankened/sounds/554443/) — Blankened | 1,01 sn | Ölüm sesi (1,01 sn). |
| [Wrapping cloth](https://freesound.org/people/ChuckleNutsDev/sounds/718668/) — ChuckleNutsDev | 3,11 sn | Bez sarma / bandaj için kısa ses (3,11 sn). |
| [bandaging.aif](https://freesound.org/people/toefur/sounds/288924/) — toefur | 37,38 sn | Uzun bandaj kaydı (37,4 sn); iyi bölüm kesilmeli. |
| [Pill Bottle Grab](https://freesound.org/people/Rudmer_Rotteveel/sounds/536418/) — Rudmer_Rotteveel | 1,12 sn | İlaç şişesi alma (1,12 sn). |
| [ItemPickup.wav](https://freesound.org/people/nicholasdaryl/sounds/563465/) — nicholasdaryl | 0,37 sn | Eşya toplama (0,37 sn). |
| [inspect item.wav](https://freesound.org/people/niamhd00145229/sounds/422709/) — niamhd00145229 | 1,41 sn | Eşya inceleme / toplama alternatifi (1,41 sn). |
| [Item Equip](https://freesound.org/people/mrickey13/sounds/518850/) — mrickey13 | 0,75 sn | Ekipman kuşanma (0,75 sn). |
| [zipper on backpack - 1](https://freesound.org/people/FOSSarts/sounds/763462/) — FOSSarts | 3,01 sn | Çanta fermuarı (3,01 sn). |

### Ambiyans, zone, paraşüt, araç ve patlama

| Ses | Süre | Not |
|---|---:|---|
| [Looping Gentle Wind Ambience on an Open Desert Plain.wav](https://freesound.org/people/dhallcomposer/sounds/697217/) — dhallcomposer | 41,14 sn | Rüzgâr döngüsü: 41,1 sn açık arazi; mevcut `wind` döngüsünün yerine. |
| [Calm ocean waves](https://freesound.org/people/SamsterBirdies/sounds/578524/) — SamsterBirdies | 179,71 sn | Sakin okyanus dalgaları (179,7 sn); ada kıyısı. |
| [Forest Ambience with Birds](https://freesound.org/people/upkey/sounds/826326/) — upkey | 77,44 sn | Kuşlu orman ambiyansı (77,4 sn). |
| [Birds in the Slovenian Forest (processed)](https://freesound.org/people/GammaGool/sounds/850507/) — GammaGool | 63,49 sn | Alternatif kuşlu orman kaydı (63,5 sn). |
| [Outdoors_Night_CricketsLoop.wav](https://freesound.org/people/MrFossy/sounds/521843/) — MrFossy | 9,77 sn | Gece cırcır böceği döngüsü (9,77 sn). |
| [Low Frequency Humming Noise](https://freesound.org/people/JoeDinesSound/sounds/72091/) — JoeDinesSound | 10,00 sn | Zone için düşük frekanslı uğultu (10 sn). |
| [Foley_Mechanism_Light_Buzz_Short_Loop_Mono_DR05.wav](https://freesound.org/people/Nox_Sound/sounds/553075/) — Nox_Sound | 19,99 sn | Elektrik vızıltısı döngüsü (20 sn); zone sınırı. |
| [Bass Rumble In The Distance](https://freesound.org/people/BrainClaim/sounds/273805/) — BrainClaim | 109,71 sn | Uzak, bas ağırlıklı gümbürtü (109,7 sn); fırtına/zone baskısı. |
| [Parachute Opening 2 Options](https://freesound.org/people/2create/sounds/620310/) — 2create | 4,29 sn | Paraşüt açılması; iki seçenek içeriyor. |
| [Parachute Opening.wav](https://freesound.org/people/EugeneEverett/sounds/596522/) — EugeneEverett | 13,50 sn | Alternatif paraşüt açma (13,5 sn). |
| [Prop Plane](https://freesound.org/people/Mozfoo/sounds/440163/) — Mozfoo | 114,84 sn | Tek motorlu uçak: 114,8 sn, döngüye uygun; airdrop uçağı. |
| [Airplane Propeller Loop](https://freesound.org/people/modusmogulus/sounds/789390/) — modusmogulus | 5,87 sn | Kısa uçak pervanesi döngüsü (5,87 sn). |
| [Door Open Close](https://freesound.org/people/amholma/sounds/344360/) — amholma | 7,02 sn | Kapı açma/kapama (7,02 sn). |
| [Metal Door Slam_SoundSmith.wav](https://freesound.org/people/Lunardrive/sounds/48980/) — Lunardrive | 1,20 sn | Metal kapı çarpması (1,2 sn). |
| [MILITARY ROTOR LOOP](https://freesound.org/people/UnderlinedDesigns/sounds/172667/) — UnderlinedDesigns | 0,91 sn | Askeri helikopter rotor döngüsü (0,91 sn). |
| [Helicopter Loop.flac](https://freesound.org/people/qubodup/sounds/187678/) — qubodup | 5,81 sn | Alternatif helikopter döngüsü (5,81 sn). |
| [car_idle_ext_loop.wav](https://freesound.org/people/AndrewAlexander/sounds/369054/) — AndrewAlexander | 4,34 sn | Araç rölanti döngüsü (4,34 sn); UAZ motoru için. |
| [Explode001](https://freesound.org/people/mitchelk/sounds/136765/) — mitchelk | 4,05 sn | Patlama (4,05 sn); ileride bomba/araç patlaması. |
| [Distant Boom.wav](https://freesound.org/people/Henrythetrain/sounds/142598/) — Henrythetrain | 10,00 sn | Uzaktan patlama (10 sn). |

### UI ve tur sesleri

| Ses | Süre | Not |
|---|---:|---|
| [SFX UI Button Click](https://freesound.org/people/suntemple/sounds/253168/) — suntemple | 0,16 sn | Buton tıklaması (0,16 sn); mevcut sentetik UI sesi yerine. |
| [hint.wav](https://freesound.org/people/dland/sounds/320181/) — dland | 0,27 sn | İki tonlu kısa ipucu (0,27 sn); bildirim. |
| [S001_Countdown_Signal.wav](https://freesound.org/people/P%C3%B3l/sounds/385928/) — Pól | 4,00 sn | Geri sayım sinyali: 3→1 (4 sn). |
| [Warning Beep](https://freesound.org/people/Qvantor/sounds/882941/) — Qvantor | 2,57 sn | Uyarı bipi (2,57 sn); zone uyarısı. |
| [Victory Jingle](https://freesound.org/people/JoanStar/sounds/844831/) — JoanStar | 4,00 sn | Zafer jingle'ı (4 sn). |

### Ses kaynak havuzları (paket/arşiv)

| Kaynak | Lisans | İçerik / not |
|---|---|---|
| [Kenney Interface Sounds](https://kenney.nl/assets/interface-sounds) | CC0 | 100 dosya; tıklama, üzerine gelme, açılma/kapanma. UI için en pratik paket. |
| [Kenney Impact Sounds](https://kenney.nl/assets/impact-sounds) | CC0 | 130 dosya; darbe, düşme, metal/toprak. Hitmarker, loot ve çarpma sesleri için iyi. |
| [Kenney — tüm Audio paketleri](https://kenney.nl/assets/category:Audio) | CC0 | RPG Audio, Sci-Fi Sounds, UI Audio vb. tümü CC0. |
| [Sonniss GameAudioGDC arşivi](https://sonniss.com/gameaudiogdc) | Ticari kullanıma açık, atıf gerekmez | 2015–2024 yıllık dev paketler. 2024: 9 parça / 23,5 GB. Gerçek silah kayıtları, foley, ambiyans için yüksek kalite; seçip kullanmak gerekir. |
| [OpenGameArt — 100 CC0 SFX (rubberduck)](https://opengameart.org/content/100-cc0-sfx) | CC0 | 2,9 MB zip, 100 ses: metal, cam, kapı, darbe, patlama, su. |
| [OpenGameArt — Tactical Weapons And Tactics Sound Pack (XCVG)](https://opengameart.org/content/tactical-weapons-and-tactics-sound-pack) | CC-BY 4.0 / CC-BY 3.0 / OGA-BY 3.0 | 11,5 MB; silah sesleri, acı/ölüm sesleri, düşman sesleri. Jam projesi olduğu için kalite değişken; **atıf zorunlu**, kaynak listesi için paketteki README'ye bakın. |
| [Mixkit Sound Effects](https://mixkit.co/free-sound-effects/) | [Mixkit Sound Effects Free License](https://mixkit.co/license/#sfxFree) | Tek tek seçim yapılmadı; alternatif stok ses kaynağı. |
| [Freesound — CC0 filtresi](https://freesound.org/search/?f=license%3A%22Creative+Commons+0%22) | CC0 | Daha fazla arama için doğrudan filtre bağlantısı. |

## Sketchfab modelleri

Tüm satırlar **indirilebilir** ve **CC0 / CC-BY** lisanslı. Yüz sayıları Sketchfab `faceCount`, boyutlar `archives.glb.size` değeridir. Lisansı NC/ND olanlar ve marka/IP riski taşıyan (PUBG, Fortnite, Halo vb.) modeller kısa listeye alınmadı.

### AR-47 — taarruz tüfeği

Öneri: **Ak47 (wburton)** animasyonlu, hafif birincil aday; statik kalite isterseniz **AK 47 PBR (ErhanMatur)**.

| Model | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | Beğeni | Not |
|---|---|---|---:|---:|---:|---:|---|
| [AK 47 PBR](https://sketchfab.com/models/16f2058586d643818871bfb1a90f47a1) | ErhanMatur | CC-BY | 17.896 | 0 | 5.88 MB (2048px) | 167 | Dengeli birincil aday: 17,9k yüz, 5,88 MB, 2K doku; statik (anim yok). |
| [Ak47](https://sketchfab.com/models/831519a097d84e079fd8bc4b15e5b57d) | wburton | CC-BY | 3.352 | 9 | 9.27 MB (2048px) | 372 | Animasyonlu birincil aday: 3,35k yüz, 9 anim, 9,27 MB; model + FPS animasyonu birlikte. |
| [AKM · Free Lowpoly](https://sketchfab.com/models/409c8845a8034f92b860fdff752dc2dc) | Vlasov Daniil | CC-BY | 18.742 | 0 | 27.04 MB (4096px) | 570 | Yüksek beğeni (570); 18,7k yüz, 27 MB / 4K doku — doku küçültülmeli. |
| [Otter-Chan](https://sketchfab.com/models/3b3800d3fe4143c882dde553f9005666) | AKM | CC-BY | 21.154 | 1 | 1.79 MB (1024px) | 294 | Hafif alternatif: 21,2k yüz, 1,79 MB / 1K doku, 1 anim. |

### SMG-9 — hafif makineli tüfek

Öneri: model için **Mp5 (Long Nguyễn)** veya **low-poly HK MP5K**, animasyon için **SMG FPS Animations (Cransh)**. Hazır animasyonlu isteyen **Animated MP5 (JUST)** seçebilir.

| Model | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | Beğeni | Not |
|---|---|---|---:|---:|---:|---:|---|
| [Animated MP5](https://sketchfab.com/models/19278d5f4a334f4abf320bc303ff9be1) | JUST | CC-BY | 31.239 | 3 | 12.25 MB (2048px) | 198 | Animasyonlu birincil aday: 3 anim (Take, Shoot, Reload), 31,2k yüz, 12,25 MB / 2K. |
| [MP5 submachinegun](https://sketchfab.com/models/2a9ce66fe96643fc8f20927401e5054c) | Michael Karel | CC-BY | 7.746 | 0 | 50.25 MB (4096px) | 416 | Kaliteli statik model: 7,7k yüz, 416 beğeni; 50,25 MB / 4K doku. |
| [low-poly HK MP5K](https://sketchfab.com/models/1489b9c24a80450bb0eb35446033852a) | D_U | CC-BY | 13.911 | 0 | 1.07 MB (doku yok) | 114 | Hafif alternatif: 13,9k yüz, 1,07 MB; GLB'de doku yok (malzeme renkleri). |
| [Mp5](https://sketchfab.com/models/fa9b8914fda34acb9a54fa64e99d5608) | Long Nguyễn | CC-BY | 1.865 | 0 | 0.45 MB (512px) | 170 | Ultra hafif: 1,87k yüz, 0,45 MB / 512 doku; 170 beğeni. |

### BOLT-98 — sürgülü keskin nişancı tüfeği

Öneri: model için **Low-Poly Kar98K** (ultra hafif) veya **Kar98k Free Model (Danya)**; animasyon için **FPS animations sniper rifle (Cransh)** veya BURNER paketi.

| Model | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | Beğeni | Not |
|---|---|---|---:|---:|---:|---:|---|
| [Kar98k Free Model](https://sketchfab.com/models/e88c90c8e203401fa28e8f4ef03e657f) | Danya | CC-BY | 10.699 | 0 | 56.88 MB (2048px) | 645 | Birincil aday: 10,7k yüz, 645 beğeni; 56,88 MB / 2K doku (boyut yüksek). |
| [Low-Poly Kar98K](https://sketchfab.com/models/d0ffca9b52864541ae5adbafb8d14064) | TastyTony | CC-BY | 3.500 | 0 | 0.2 MB (doku yok) | 165 | Ultra hafif: 3,5k yüz, 0,20 MB; dokusuz/düz — prototip ve düşük donanım için. |
| [Kar98k (Mauser Karabiner 98k) bolt action rifle](https://sketchfab.com/models/d2e0c38707c742d88ed4bd85df4ec8bf) | rivetech | CC-BY | 19.537 | 0 | 31.83 MB (4096px) | 172 | Detaylı alternatif: 19,5k yüz, 31,83 MB / 4K doku. |
| [Mosin Nagant M91](https://sketchfab.com/models/55c00242c4024307a761a89167e39a7c) | Doink | CC-BY | 9.142 | 0 | 48.07 MB (4096px) | 318 | Alternatif tüfek (Mosin-Nagant): 9,1k yüz, 318 beğeni; 48,07 MB / 4K doku. |

### P92 — tabanca

Öneri: adaş model **Beretta M92** (görsel olarak önizlemede doğrulanmalı); kalite/animasyon için **Colt M1911 (Ole Gunnar Isager)**.

| Model | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | Beğeni | Not |
|---|---|---|---:|---:|---:|---:|---|
| [Beretta M92](https://sketchfab.com/models/b2f1e4ad5d4646859116e9a92c0ffb2b) | Lolik123654 | CC-BY | 2.213 | 0 | 0.17 MB (512px) | 33 | İsim eşleşmesi (P92 ≈ Beretta 92): 2,2k yüz, 0,17 MB / 512 doku; düşük beğeni, görsel kontrol şart. |
| [Colt M1911](https://sketchfab.com/models/26adfd631730494ab0fc80c806eada77) | Ole Gunnar Isager | CC-BY | 2.059 | 1 | 11.08 MB (2048px) | 926 | Beğenilen alternatif (926): 2,06k yüz, 1 anim, 11,08 MB / 2K. |
| [Low-Poly M1911](https://sketchfab.com/models/117f542d21954ae0a59afaedadcff338) | TastyTony | CC-BY | 2.822 | 0 | 0.39 MB (doku yok) | 344 | Hafif alternatif: 2,8k yüz, 0,39 MB. |

### Oyuncu ve bot karakteri

Öneri: **Tactical Soldier (game ready) low poly** dengeli birincil aday. **Modern Army Soldier** animasyon kapsamıyla öne çıkar ama 128px doku / 1,16k yüz ile görsel olarak çok düşük; önce görsel kontrol. **Survivor** hafif, silahsız durumlar için iyi.

| Model | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | Beğeni | Not |
|---|---|---|---:|---:|---:|---:|---|
| [Modern Army Soldier with +24 pro Animations](https://sketchfab.com/models/37566d930fa7404f87847b7fca8dca97) | abdlilah ben | CC-BY | 1.164 | 23 | 4.29 MB (128px) | 20 | En kapsamlı animasyon seti: 23 anim — idle/walk/run/jump/shoot/reload/death, çömelme, yüzüstü sürünme ve geçişler. 1,16k yüz, 128px doku, 4,29 MB. |
| [Tactical Soldier (game ready) low poly](https://sketchfab.com/models/2bfce585144d4403a3ddf76a0e65767a) | MissingTray1151 | CC-BY | 24.061 | 10 | 24.54 MB (1024px) | 3 | Dengeli birincil aday: 24,1k yüz, 10 anim (ateş, çömelme, yürüme, yüzüstü, el bombası atma, zıplama, ölümler), 24,54 MB / 1K doku. |
| [Military tactical suit (LowPolyGameReady)](https://sketchfab.com/models/ef698ce36b1545a78ce592dd3db4c7ed) | DanlyVostok | CC-BY | 31.771 | 1 | 126.47 MB (4096px) | 837 | Yüksek kaliteli görsel (837 beğeni): 31,8k yüz, 1 anim, 126,47 MB / 4K; doku küçültme ve animasyon incelemesi gerekir. |
| [Survivor · Antoni Galmés Oliver](https://sketchfab.com/models/d13155dadb914e9cb8c2998f638ddc02) | agalmes1 | CC-BY | 12.899 | 1 | 2.84 MB (1024px) | 57 | Hafif: 12,9k yüz, 2,84 MB / 1K. Açıklamaya göre Idle (korkmuş), Walk, Run, Jump, Fall seti; silahsız/lobi/paraşüt için iyi. |
| [Russian Soldier](https://sketchfab.com/models/e9aa211b67264dc086af1d2f4d4e3d84) | doctortex | CC-BY | 15.570 | 0 | 29.52 MB (2048px) | 416 | Statik aday: 15,6k yüz, 29,52 MB / 2K, 416 beğeni; animasyon listelenmiyor. |

### Loot sandığı

Öneri: açılma animasyonu için **Supply Crate (Open Animation)**; statik ve kaliteli görünüm için **Game Ready Loot Crate**.

| Model | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | Beğeni | Not |
|---|---|---|---:|---:|---:|---:|---|
| [Game Ready Loot Crate - Free Asset](https://sketchfab.com/models/1f8f587ee25c4554a8cd10cd66ec2179) | Tom F | CC-BY | 6.556 | 0 | 4.68 MB (2048px) | 310 | Birincil statik aday: 6,56k yüz, 4,68 MB / 2K, 310 beğeni. |
| [Military Crates](https://sketchfab.com/models/4c9619e4336f4cbe9390d4c679e04fc2) | LuddePudde | CC-BY | 9.120 | 0 | 9.48 MB (2048px) | 293 | Birkaç sandık içeriyor: 9,12k yüz, 9,48 MB / 2K, 293 beğeni. |
| [Military Supply Crate](https://sketchfab.com/models/00814d950f8f40c9b5e1153201cb8186) | MaX3Dd | CC-BY | 386 | 0 | 0.55 MB (512px) | 92 | Ultra hafif: 386 yüz, 0,55 MB / 512 doku. |
| [Supply Crate (Open Animation)](https://sketchfab.com/models/c3845d3a4dfa41f683718ef669eabb96) | Smokahontas | CC-BY | 570 | 1 | 14.14 MB (2048px) | 36 | Açılma animasyonlu: 570 yüz, 1 anim, 14,14 MB / 2K; `lootBoxModel` için. |

### Konteyner

Öneri: **Classic Shipping Container** kaliteli birincil aday; uzak LOD için 70 ve 12 yüzlü sürümler var.

| Model | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | Beğeni | Not |
|---|---|---|---:|---:|---:|---:|---|
| [Classic Shipping Container (Free/Gameready)](https://sketchfab.com/models/772f4be391a245f699c54e6cf157c58d) | Sebastian Webster | CC-BY | 17.110 | 0 | 12.34 MB (2048px) | 862 | Birincil: 17,1k yüz, 12,34 MB / 2K, 862 beğeni. |
| [Sea cargo container - LegendaryGameDev](https://sketchfab.com/models/dec32c3dcc984ee79f914ebcd51bed44) | RienceCG | CC-BY | 6.946 | 0 | 51.28 MB (4096px) | 398 | Alternatif: 6,95k yüz, 51,28 MB / 4K, 398 beğeni. |
| [Shipping container (low poly)](https://sketchfab.com/models/e3e3d65dd11a4d568892f63f36228ee7) | ehsan.avard | CC-BY | 70 | 0 | 2.23 MB (2048px) | 80 | Çok hafif: 70 yüz, 2,23 MB / 2K. |
| [Low Poly Cargo Container](https://sketchfab.com/models/27a114c8a5a7476fb28c54a0177ee6c7) | yxungsauce2 | CC-BY | 12 | 0 | 0.3 MB (1024px) | 285 | Ultra hafif: 12 yüz, 0,30 MB / 1K; uzak LOD. |

### Ekipman ve loot parçaları

Mevcut kask/yelek/çanta/medkit/mermi kutusu için doğrudan kullanılabilir. `Combat Vest` 8K doku ile geliyor, mutlaka küçültün.

| Model | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | Beğeni | Not |
|---|---|---|---:|---:|---:|---:|---|
| [PBR Tactical Helmet](https://sketchfab.com/models/ad5de2de22af429cbcaf2a96e3520b80) | Simon Coenen | CC-BY | 8.407 | 0 | 47.32 MB (4096px) | 979 | PBR kask: 8,4k yüz, 47,32 MB / 4K; 979 beğeni. |
| [Tactical Helmet with Headset (Game-Ready)](https://sketchfab.com/models/82adf376164f4d99a4e0b2949930e2ad) | Exactly | CC-BY | 19.147 | 0 | 6.97 MB (4096px) | 393 | Kulaklıklı taktik kask: 19,1k yüz, 6,97 MB / 4K. |
| [Combat Vest](https://sketchfab.com/models/ce92c014efd140deb6e918b3c59bf539) | csheffield | CC-BY | 13.682 | 0 | 90.67 MB (8192px) | 841 | Savaş yeleği: 13,7k yüz, 90,67 MB / 8K; 841 beğeni. |
| [Vest Armor Holster LowPoly GameReady Pack](https://sketchfab.com/models/7c41d35e505c4057abe60f89537408bd) | 00amza | CC-BY | 18.196 | 0 | 3.36 MB (1024px) | 315 | Yelek/kılıf düşük poligon paketi: 18,2k yüz, 3,36 MB / 1K. |
| [Military Tactical Backpack](https://sketchfab.com/models/9fa2da2c42234b58896e8d23393cac24) | Liam3D | CC-BY | 1.474 | 0 | 37.11 MB (4096px) | 661 | Taktik sırt çantası: 1,47k yüz, 37,11 MB / 4K; 661 beğeni. |
| [Medkit](https://sketchfab.com/models/e5bbfa708fce411fb6ffbd18d50c971f) | Brandon Baldwin | CC-BY | 2.346 | 0 | 4.66 MB (2048px) | 135 | Medkit: 2,35k yüz, 4,66 MB / 2K. |
| [10mm Ammo Box](https://sketchfab.com/models/d6f4264eb14b4ee88c1ecd0252129fd1) | VladIG_CG | CC-BY | 2.911 | 0 | 11.54 MB (2048px) | 310 | 10mm mermi kutusu: 2,9k yüz, 11,54 MB / 2K. |
| [M67 Fragmentation Grenade](https://sketchfab.com/models/05e2a29118c3408eaa574bcec6997aba) | Vextin | CC-BY | 1.610 | 0 | 4.18 MB (2048px) | 69 | M67 el bombası: 1,61k yüz, 4,18 MB / 2K. |

### Araç, paraşüt ve airdrop uçağı

Projede şu an araç yok; ileride eklenecekse UAZ, C-17 ve paraşüt modelleri hazır. Sadece model; ayrı tekerlek/rotor animasyonu yok.

| Model | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | Beğeni | Not |
|---|---|---|---:|---:|---:|---:|---|
| [UAZ 001 УАЗ](https://sketchfab.com/models/09016f12adde42e996c29209635e2b92) | hawol | CC-BY | 10.618 | 0 | 45.77 MB (4096px) | 376 | UAZ 001: 10,6k yüz, 45,77 MB / 4K, 376 beğeni. |
| [Uaz](https://sketchfab.com/models/eec0c0fa0435408599bb30e65c1bdcaa) | ghost3 | CC-BY | 19.961 | 0 | 8.67 MB (2048px) | 282 | Uaz: 20k yüz, 8,67 MB / 2K, 282 beğeni — mobil için daha dengeli. |
| [Uaz 452](https://sketchfab.com/models/4f45aa2e9180437b9687b3d567069ca9) | Sergey Egelsky | CC-BY | 7.970 | 0 | 5.76 MB (2048px) | 339 | UAZ 452: 7,97k yüz, 5,76 MB / 2K; minibüs tarzı. |
| [Army Parachute](https://sketchfab.com/models/af52e08feebc4d94a244692212ac25bb) | amaraklov | CC-BY | 17.790 | 0 | 48.6 MB (4096px) | 130 | Army Parachute: 17,8k yüz, 48,6 MB / 4K. |
| [C17 Plane Game-Ready](https://sketchfab.com/models/549bce95137c4304b771a2b046420c6f) | HaVe | CC-BY | 39.100 | 0 | 3.58 MB (2048px) | 141 | C-17 kargo uçağı: 39,1k yüz, 3,58 MB / 2K; airdrop uçağı. |

### Çevre (ağaç, taş, çadır, gözetleme kulesi)

Mevcut `IslandGenerator` / `BuildingFactory` çoğunlukla primitive; bu modeller adayı çeşitlendirmek için. Ağaçlar için LOD/billboard gerekir.

| Model | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | Beğeni | Not |
|---|---|---|---:|---:|---:|---:|---|
| [Tree Animate](https://sketchfab.com/models/f0f9eb5e6c104bbb8e1f41c97019e6f2) | Node_λrt | CC-BY | 18.671 | 1 | 8.5 MB (1024px) | 1.947 | Tree Animate: 18,7k yüz, 1 anim, 8,5 MB / 1K; 1947 beğeni. |
| [Stylized Bush](https://sketchfab.com/models/9d9ce79d3ae040619e96d5b22c7de1a6) | Daniel | CC-BY | 988 | 0 | 0.56 MB (1024px) | 1.248 | Stylized Bush: 988 yüz, 0,56 MB / 1K; 1248 beğeni. |
| [Low Poly Tree Pack](https://sketchfab.com/models/ea6e844754da494a9c38501b4fff92ad) | louieoliva | CC-BY | 8.816 | 0 | 0.66 MB (doku yok) | 442 | Low Poly Tree Pack: 8,8k yüz, 0,66 MB; dokusuz stilize. |
| [Coniferous Forest Assets Pack](https://sketchfab.com/models/240ce9cf0ad3474f809a59f9446e63cd) | Dari | CC-BY | 58.390 | 0 | 34.86 MB (2048px) | 710 | Coniferous Forest Assets Pack: 58,4k yüz, 34,86 MB / 2K; 710 beğeni. |
| [Maple tree](https://sketchfab.com/models/4b27adcf92f644bdabf8ecc6c5bef399) | atrodler | CC-BY | 12.533 | 0 | 4.63 MB (512px) | 982 | Maple tree: 12,5k yüz, 4,63 MB / 512, 982 beğeni. |
| [Tent_Military](https://sketchfab.com/models/e06d68ead08a4c44bfd5f826ecca4987) | Mehdi Shahsavan | CC-BY | 38.544 | 0 | 9.34 MB (2048px) | 363 | Tent_Military: 38,5k yüz, 9,34 MB / 2K. |
| [Watchtower](https://sketchfab.com/models/bda39e79dbfa4976b1791b6b1f58259c) | Mehdi Shahsavan | CC-BY | 2.106 | 0 | 8.46 MB (2048px) | 310 | Watchtower: 2,1k yüz, 8,46 MB / 2K. |
| [Western Stylised Rock](https://sketchfab.com/models/24c821bbe0a1469ba66b9d5894546d9a) | pixelgrapher | CC-BY | 2.300 | 0 | 13.6 MB (2048px) | 549 | Western Stylised Rock: 2,3k yüz, 13,6 MB / 2K; 549 beğeni. |

## Animasyonlar (Sketchfab)

Animasyon araması yalnızca indirilebilir + CC0/CC-BY + animasyonlu sonuçlarla yapıldı. **FPS silah paketleri** genellikle kollar + silah birlikte gelir ve 4K dokuludur; projede ayrı bir kollar yoksa sadece silah modelini kendi rig'inize bağlamanız ya da paketin rig'ini kullanmanız gerekir. **BURNER** paketleri tek animasyon içinde bölümler barındırır (açıklamadaki sırayla).

### Silah / FPS animasyon paketleri

| Paket | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | İçerik / not |
|---|---|---|---:|---:|---:|---|
| [M4 - FPS Weapon Animations Pack (v.1)](https://sketchfab.com/models/662fc74dda2646cfb48fc610705768ef) | BarcodeGames | CC-BY | 14.814 | 5 | 10.99 MB (2048px) | 5 anim: Draw, Fire (single), Reload, Reload Empty, Holster. 14,8k yüz, 10,99 MB / 2K. |
| [SMG FPS Animations](https://sketchfab.com/models/ca37ea9148dc4fcc9cc632175d311b23) | Cransh | CC-BY | 29.282 | 8 | 130.68 MB (4096px) | 8 anim; SMG + FPS kollar; 29,3k yüz, 130,68 MB / 4K. Yazar: model eNse7en, kollar DJMaesen. |
| [FPS animations sniper rifle](https://sketchfab.com/models/c15ae8393d824f5b929e3f69691cdd31) | Cransh | CC-BY | 34.812 | 6 | 104.97 MB (4096px) | 6 anim; keskin nişancı + FPS kollar; 34,8k yüz, 104,97 MB / 4K. |
| [FPS pistol animations](https://sketchfab.com/models/0d7a343dcb6f401197a73c91aee93f6d) | Cransh | CC-BY | 32.670 | 5 | 109.24 MB (4096px) | 5 anim; tabanca + FPS kollar; 32,7k yüz, 109,24 MB / 4K. |
| [Animated FPS hands (rifle animation pack)](https://sketchfab.com/models/5f2d0ed780a94724b36ab505f7564057) | Cransh | CC-BY | 26.702 | 8 | 104.12 MB (4096px) | 8 anim; tüfek + FPS kollar; 26,7k yüz, 104,12 MB / 4K. Yazar tüfekte vertex sorunu olduğunu not ediyor. |
| [Animated Rifle](https://sketchfab.com/models/fabbdb28933b4209a49405a6d7842490) | JUST | CC-BY | 25.578 | 5 | 8.72 MB (2048px) | 5 anim: Take, Shoot, Reload, Idle, Watch (+ Hide). 25,6k yüz, 8,72 MB / 2K. |
| [SNIPER FPS ANIMATION](https://sketchfab.com/models/f5174e499bff4d96b528c891b08c2015) | BURNER | CC-BY | 21.840 | 1 | 54.84 MB (4096px) | Tek animasyon içinde 7 bölüm: UP, INSPECTION, RELOAD, FIRE, CHAMBER, RELOAD2, DOWN. 21,8k yüz, 54,84 MB / 4K. |
| [AKM FPS ANIMATION](https://sketchfab.com/models/a0e1e52051294bebb8a716df9e69434d) | BURNER | CC-BY | 75.848 | 1 | 88.63 MB (4096px) | Tek animasyon içinde 7 bölüm: UP, INSPECTION, RELOAD, SHOOT, NO AMMO, RELOAD 2, DOWN. 75,8k yüz, 88,63 MB / 4K. |
| [HK 416 A7 FPS ANIMATION](https://sketchfab.com/models/9c05037d7d114ff28a82d8a83003b2bd) | BURNER | CC-BY | 36.220 | 1 | 65.56 MB (4096px) | Tek animasyon içinde: UP, INSPECTION, RELOAD, RELOAD 2, SHOOT, NO AMMO, DOWN. 36,2k yüz, 65,56 MB / 4K. |
| [FPS Character Animation Pack Ak-47](https://sketchfab.com/models/b95778a564094fc3a49d1d6a3b6a30ab) | Cristian David Duque Camacho | CC-BY | 46.785 | 11 | 115.92 MB (4096px) | Tam FPS karakter rigi, 11 anim; 46,8k yüz, 115,92 MB / 4K. |
| [FPS Character Animation Pack Pistol](https://sketchfab.com/models/e2815a5bea3a4e3895b3c29a2586e671) | Cristian David Duque Camacho | CC-BY | 26.484 | 11 | 50.93 MB (4096px) | Tam FPS karakter rigi, 11 anim; 26,5k yüz, 50,93 MB / 4K. |
| [Rifle Animated](https://sketchfab.com/models/55e18a2851ba4a23a207015decdbe260) | DJMaesen | CC-BY | 14.696 | 1 | 26.98 MB (2048px) | Tek animasyon, kare aralıkları: 0-9 fire, 9-100 reload, 101-111 hide, 11-149 ready, 150-165 melee; 14,7k yüz, 26,98 MB / 2K. |

### Karakter animasyonları

| Karakter | Yaratıcı | Lisans | Yüz | Anim | GLB | Animasyon kapsamı |
|---|---|---|---:|---:|---:|---|
| [Modern Army Soldier with +24 pro Animations](https://sketchfab.com/models/37566d930fa7404f87847b7fca8dca97) | abdlilah ben | CC-BY | 1.164 | 23 | 4.29 MB | 23 anim: idle, walk, run, jump, shoot, reload, death; çömelme ve yüzüstü varyantları; otur-kalk/geçişler. 1,16k yüz, 128px doku. |
| [Tactical Soldier (game ready) low poly](https://sketchfab.com/models/2bfce585144d4403a3ddf76a0e65767a) | MissingTray1151 | CC-BY | 24.061 | 10 | 24.54 MB | 10 savaş animasyonu: ateş, çömelme, yürüme, yüzüstü, el bombası atma, zıplama, birden çok ölüm. 24,1k yüz, 1K doku. |
| [Survivor · Antoni Galmés Oliver](https://sketchfab.com/models/d13155dadb914e9cb8c2998f638ddc02) | agalmes1 | CC-BY | 12.899 | 1 | 2.84 MB | Açıklamaya göre Idle (korkmuş), Walk, Run, Jump, Fall. 12,9k yüz, 1K doku. |
| [Stylized Soldier Rigged](https://sketchfab.com/models/fba4a9304cf340558f7e5a0a42962bc1) | speedinfected | CC-BY | 33.482 | 2 | 8.68 MB | 2 anim; stilize asker; 33,5k yüz, 8,68 MB / 2K. |
| [FREE 3D Enemy Soldier - Walk Animation](https://sketchfab.com/models/df8e34831848465e96cffc8a88ecbaa8) | TechLabID | CC-BY | 7.758 | 1 | 2.44 MB | 1 anim (Walk, Mixamo üretimi); 7,8k yüz, 2,44 MB / 1K; açıklamaya göre FBX + GLB + OBJ. |

**Yorum:** Bu proje için en değerli iki karakter adayı `Modern Army Soldier with +24 pro Animations` (animasyon kapsamı ve mobil boyut) ile `Tactical Soldier (game ready) low poly` (doku/yüz dengesi). İlki 128px doku ile görsel olarak zayıf kalabilir; ikisini de indirmeden Sketchfab önizlemesinden karşılaştırın. Mevcut oyunda el bombası ve yüzüstü sürünme animasyonları var mı kontrol edilmeli; `Tactical Soldier` bunları da kapsıyor.

### Alternatif: Mixamo (Sketchfab dışı)

Adobe Mixamo (mixamo.com), hazır insan rig'lerine yürüme, koşma, çömelme, nişan alma, ölme gibi çok sayıda hazır animasyon sunar. Bu proje için özellikle insan karakter animasyonlarını hızlıca çoğaltmak adına yedek plan olarak düşünülebilir; lisans/kullanım koşulları indirme öncesinde kontrol edilmeli. Bu araştırmada Mixamo'dan hiçbir dosya indirilmedi.

## Projeye entegrasyon notları

- **Model yuvaları** (`Assets/Scripts/Visual/VisualConfig.cs`): `weaponAr47Model`, `weaponSmg9Model`, `weaponBolt98Model`, `weaponPistolModel`, `playerModel`, `botModel`, `lootBoxModel`, `containerModel`. Yalnızca bu 8 yuva için öneri yukarıda; ekipman/araç/çevre ekstra fikirlerdir.
- **Animasyon altyapısı yok:** `CharacterVisual` yalnızca `PlaceholderArt` ile ilkel gövde kuruyor; mevcut kodda Animator.Controller okuma/atama yok. Animasyonlu karakter kullanmak için model + rig + Animator Controller eklenmeli ve `CharacterVisual`/`PlayerCamera` tarafında entegrasyon yapılmalı. Bu araştırma kod değiştirmedi.
- **Silah görselleri:** `PlaceholderArt.BuildWeaponVisual` yalnızca bir GameObject prefab'ı örnekliyor ve gövde + namlu için primitive kuruyor. FPS animasyonlu bir silah için namlu/Muzzle noktası, şarjör ve el konumları ayrıca eşlenmeli. Ateş eden modelin namlusu `+Z`'ye bakacak şekilde yerleştirilmeli (`Muzzle` child'ı korunmalı).
- **Unity içe aktarma:** Sketchfab indirmeleri GLB/glTF, FBX, OBJ ve/veya `.blend` olabilir. GLB/glTF için Unity'de glTFast gibi bir paket gerekir; ya da Blender'da FBX'e çevrilir. `source` arşivi `.blend` ise doğrudan Unity'ye atılmaz. Import sonrası ölçek/eksen ve URP materyal dönüşümü kontrol edilmeli.
- **Mobil bütçe:** 4K/8K dokulu modellerin (ör. Combat Vest 8K, Cransh paketleri 4K) dokuları 1024–2048'e küçültülmeli; gereksiz kanallar (metallic/roughness/normal) birleştirilmeli. 8K doku Android'de çoğu cihazda uygun değildir.
- **Ses entegrasyonu:** `GameAudio` şu an 9 sesi çalışma anında sentezliyor: `gunshot` (AR/SMG), `gunshotBolt`, `footstep`, `hit`, `reload`, `ui`, `zoneWarning`, `wind` (2D döngü), `zoneHum` (2D döngü). 3D tek atışlar 10 slotluk havuzdan, 2D UI ise ayrı kaynaktan çalıyor. Gerçek dosyalara geçerken bu 9 slota karşılık gelenleri seçip kalanları (hitmarker, headshot, kill, ekipman, medkit, ambiyans, paraşüt, araç) yeni çağrılar olarak eklemek gerekir.
- **Ses formatı:** 3D sesler **mono**, 44.1/48 kHz, 16-bit WAV/OGG olmalı (Unity ikisini de destekler). Döngülerde baş/son kesme noktası ve crossfade ayarlanmalı; aksi halde tık sesi oluşur. Ses seviyelerini normalize edip (ör. -1 dBFS tepe) mobil için 128–192 kbps OGG'ye çevirmek boyutu küçültür.
- **Atıf:** CC-BY model/sesler için oyun içi krediler (Ayarlar → Krediler) ve depoda `CREDITS.md` gerekir. Biçim: model/ses adı — yaratıcı — bağlantı — lisans. CC0 için zorunlu değil ama kayıt için tutmak iyi fikir. Lisans bilgileri indirme anında değişebilir; **indirme günü** model/ses sayfasından tekrar doğrulanmalı.
- **Kaçınılması gerekenler:** CC-BY-NC / CC-BY-ND lisanslı içerikler, kaynağı belirsiz 'PUBG/Fortnite/Halo' ripleri, 100k+ yüzlü modeller. Bazı modellerin başlığında 'CC0' yazsa da Sketchfab lisans etiketi CC-BY olabilir; etiket esastır.
- **Yasal not:** Bu belge yatırım/hukuk tavsiyesi değildir; ticari sürüm öncesi lisans metinlerini ve gerekirse bir hukukçu görüşünü kontrol edin. Silah/asker modelleri genel amaçlıdır, marka veya gerçek kişi temsili içermemesi için başlık/açıklama kontrol edilmelidir.

## Ek dosyalar (bu araştırmanın ham verisi)

- [sketchfab_candidates.json](asset-research/sketchfab_candidates.json) — 638 tekil model; ad, yaratıcı, lisans, yüz, animasyon, GLB boyutu, açıklama, etiketler, sorgu kaynağı, önizleme URL'si.
- [freesound_candidates.json](asset-research/freesound_candidates.json) — 549 tekil CC0 ses; başlık, yaratıcı, süre, indirme sayısı, açıklama, etiketler, sorgu kaynağı.
- [freesound_extra.json](asset-research/freesound_extra.json) — kısa listeye ek aramalarla giren 8 CC0 sesin doğrulanmış meta verisi.
- [sketchfab_search.py](asset-research/sketchfab_search.py), [freesound_search.py](asset-research/freesound_search.py), [build_report.py](asset-research/build_report.py) — yeniden üretmek için betikler.

**Araştırma yöntemi sınırı:** Model/seslerin görsel/işitsel kalitesi yalnızca meta veri, açıklama ve kullanıcı sayıları üzerinden değerlendirildi; hiçbiri indirilip incelenmedi. Kesin karar için her adayın kendi sayfasındaki önizlemeye bakılmalı.
