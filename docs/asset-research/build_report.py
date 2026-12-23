"""Build the Turkish shortlist report from the verified metadata JSON files.

Read-only over the JSON data. Writes docs/ASSET_RESEARCH.md.
"""
import json
from pathlib import Path
from urllib.parse import quote

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
OUT = ROOT / "docs" / "ASSET_RESEARCH.md"

sf = json.loads((HERE / "sketchfab_candidates.json").read_text(encoding="utf-8"))
fs = json.loads((HERE / "freesound_candidates.json").read_text(encoding="utf-8"))
SF = {m["uid"]: m for m in sf["models"]}
FS = {s["id"]: s for s in fs["sounds"]}

# Freesound results that came from the small supplementary search and were verified by page.
FS_EXTRA = {
    "322640": {"title": "Hitmarker Sound Effect.mp3", "author": "aruscio28", "duration": 0.43},
    "570335": {"title": "Hitmarker Sound Effect", "author": "User391915396", "duration": 0.19},
    "660769": {"title": "Headshot sound", "author": "MadPanCake", "duration": 0.44},
    "660768": {"title": "Kill Sound/Impact", "author": "MadPanCake", "duration": 1.59},
    "826326": {"title": "Forest Ambience with Birds", "author": "upkey", "duration": 77.44},
    "850507": {"title": "Birds in the Slovenian Forest (processed)", "author": "GammaGool", "duration": 63.49},
    "521843": {"title": "Outdoors_Night_CricketsLoop.wav", "author": "MrFossy", "duration": 9.77},
    "385928": {"title": "S001_Countdown_Signal.wav", "author": "Pól", "duration": 4.0},
}
for k, v in FS_EXTRA.items():
    FS.setdefault(k, v)

SOUND_GROUPS = [
    ("Silah ateşi", [
        ("111045", "**AR-47 birincil adayı:** AK-47 atışı, döngüye uygun."),
        ("259758", "AR alternatifi: M4 kısa seri atışlar (11,6 sn); tek atışlara kesilebilir."),
        ("258198", "**SMG-9 birincil adayı:** tek, kısa SMG atışı."),
        ("249779", "SMG alternatifi: çoklu SMG atışı (21,5 sn)."),
        ("163460", "**BOLT-98 birincil adayı:** tek, güçlü tüfek atışı."),
        ("452154", "BOLT-98 alternatifi: gerçek Sako85 av tüfeği kaydı (10 sn)."),
        ("427592", "**P92 birincil adayı:** 9mm tabanca atışı."),
        ("842326", "Uzaktan gelen iki tüfek atışı; 3D mesafe/uzak katman için."),
        ("337242", "Uzak üçlü seri; arka plan çatışma sesi."),
    ]),
    ("Şarjör ve silah mekaniği", [
        ("815879", "AR-47 şarjör değişimi (1,87 sn)."),
        ("276962", "SMG-9 şarjör değişimi (MP7 kaydı, 3,58 sn)."),
        ("508747", "BOLT-98 sürgü çekme: 25,7 sn içinde çok sayıda tekrar; en iyi bölüm kesilmeli."),
        ("396331", "P92 / tabanca şarjör değişimi; kısa ve net."),
        ("725402", "Kuru tetik / boş tık sesi."),
        ("388819", "Silah değiştirme / kılıfa alma."),
        ("210102", "Kovan düşmesi: çoklu alım; tek kovan sesi olarak kesilebilir."),
    ]),
    ("İsabet, sekme ve kill geri bildirimi", [
        ("423301", "Ete isabet: birden çok ıslak darbe + ıslık; tek tek kesilebilir."),
        ("276600", "Kısa gövde isabeti; vuruş geri bildirimi alternatifi."),
        ("30932", "Metal sekme: tek dosyada 4 varyasyon."),
        ("319229", "Toprak isabeti (kurşun simülasyonu için kaydedilmiş)."),
        ("855248", "Kurşun geçişi / ıslık; çok kısa (0,08 sn)."),
        ("322640", "Hitmarker (isabet onayı); 7,9 bin indirme ile popüler."),
        ("570335", "Hitmarker alternatifi; daha kısa (0,19 sn)."),
        ("660769", "Kafa vuruşu vurgusu."),
        ("660768", "Kill / ölüm onayı için metalik darbe."),
    ]),
    ("Ayak sesleri ve hareket", [
        ("353799", "Toprak/çakıl: 6 mono adım, tek tek kesilebilir."),
        ("206030", "Çimen üzerinde yürüme (35 sn)."),
        ("459964", "Beton adımları (19,84 sn)."),
        ("459970", "Ahşap zeminde adımlar (26,97 sn)."),
        ("521590", "Taş zeminde bot adımları: 6 adım, 3,55 sn."),
        ("572459", "Zıplama inişi (0,42 sn)."),
        ("504626", "Ağır gövde düşüşü; ölüm/çöküş."),
        ("389678", "Teçhizatla iniş (çanta/teçhizat düşüşü); paraşüt inişi için iyi."),
    ]),
    ("Oyuncu, eşya ve sağlık", [
        ("547209", "Erkek acı iniltisi (0,32 sn)."),
        ("256603", "Alternatif acı/çaba iniltileri; birkaç varyasyon (7,95 sn)."),
        ("554443", "Ölüm sesi (1,01 sn)."),
        ("718668", "Bez sarma / bandaj için kısa ses (3,11 sn)."),
        ("288924", "Uzun bandaj kaydı (37,4 sn); iyi bölüm kesilmeli."),
        ("536418", "İlaç şişesi alma (1,12 sn)."),
        ("563465", "Eşya toplama (0,37 sn)."),
        ("422709", "Eşya inceleme / toplama alternatifi (1,41 sn)."),
        ("518850", "Ekipman kuşanma (0,75 sn)."),
        ("763462", "Çanta fermuarı (3,01 sn)."),
    ]),
    ("Ambiyans, zone, paraşüt, araç ve patlama", [
        ("697217", "Rüzgâr döngüsü: 41,1 sn açık arazi; mevcut `wind` döngüsünün yerine."),
        ("578524", "Sakin okyanus dalgaları (179,7 sn); ada kıyısı."),
        ("826326", "Kuşlu orman ambiyansı (77,4 sn)."),
        ("850507", "Alternatif kuşlu orman kaydı (63,5 sn)."),
        ("521843", "Gece cırcır böceği döngüsü (9,77 sn)."),
        ("72091", "Zone için düşük frekanslı uğultu (10 sn)."),
        ("553075", "Elektrik vızıltısı döngüsü (20 sn); zone sınırı."),
        ("273805", "Uzak, bas ağırlıklı gümbürtü (109,7 sn); fırtına/zone baskısı."),
        ("620310", "Paraşüt açılması; iki seçenek içeriyor."),
        ("596522", "Alternatif paraşüt açma (13,5 sn)."),
        ("440163", "Tek motorlu uçak: 114,8 sn, döngüye uygun; airdrop uçağı."),
        ("789390", "Kısa uçak pervanesi döngüsü (5,87 sn)."),
        ("344360", "Kapı açma/kapama (7,02 sn)."),
        ("48980", "Metal kapı çarpması (1,2 sn)."),
        ("172667", "Askeri helikopter rotor döngüsü (0,91 sn)."),
        ("187678", "Alternatif helikopter döngüsü (5,81 sn)."),
        ("369054", "Araç rölanti döngüsü (4,34 sn); UAZ motoru için."),
        ("136765", "Patlama (4,05 sn); ileride bomba/araç patlaması."),
        ("142598", "Uzaktan patlama (10 sn)."),
    ]),
    ("UI ve tur sesleri", [
        ("253168", "Buton tıklaması (0,16 sn); mevcut sentetik UI sesi yerine."),
        ("320181", "İki tonlu kısa ipucu (0,27 sn); bildirim."),
        ("385928", "Geri sayım sinyali: 3→1 (4 sn)."),
        ("882941", "Uyarı bipi (2,57 sn); zone uyarısı."),
        ("844831", "Zafer jingle'ı (4 sn)."),
    ]),
]

MODEL_GROUPS = [
    ("AR-47 — taarruz tüfeği", "Öneri: **Ak47 (wburton)** animasyonlu, hafif birincil aday; statik kalite isterseniz **AK 47 PBR (ErhanMatur)**.", [
        ("16f2058586d643818871bfb1a90f47a1", "Dengeli birincil aday: 17,9k yüz, 5,88 MB, 2K doku; statik (anim yok)."),
        ("831519a097d84e079fd8bc4b15e5b57d", "Animasyonlu birincil aday: 3,35k yüz, 9 anim, 9,27 MB; model + FPS animasyonu birlikte."),
        ("409c8845a8034f92b860fdff752dc2dc", "Yüksek beğeni (570); 18,7k yüz, 27 MB / 4K doku — doku küçültülmeli."),
        ("3b3800d3fe4143c882dde553f9005666", "Hafif alternatif: 21,2k yüz, 1,79 MB / 1K doku, 1 anim."),
    ]),
    ("SMG-9 — hafif makineli tüfek", "Öneri: model için **Mp5 (Long Nguyễn)** veya **low-poly HK MP5K**, animasyon için **SMG FPS Animations (Cransh)**. Hazır animasyonlu isteyen **Animated MP5 (JUST)** seçebilir.", [
        ("19278d5f4a334f4abf320bc303ff9be1", "Animasyonlu birincil aday: 3 anim (Take, Shoot, Reload), 31,2k yüz, 12,25 MB / 2K."),
        ("2a9ce66fe96643fc8f20927401e5054c", "Kaliteli statik model: 7,7k yüz, 416 beğeni; 50,25 MB / 4K doku."),
        ("1489b9c24a80450bb0eb35446033852a", "Hafif alternatif: 13,9k yüz, 1,07 MB; GLB'de doku yok (malzeme renkleri)."),
        ("fa9b8914fda34acb9a54fa64e99d5608", "Ultra hafif: 1,87k yüz, 0,45 MB / 512 doku; 170 beğeni."),
    ]),
    ("BOLT-98 — sürgülü keskin nişancı tüfeği", "Öneri: model için **Low-Poly Kar98K** (ultra hafif) veya **Kar98k Free Model (Danya)**; animasyon için **FPS animations sniper rifle (Cransh)** veya BURNER paketi.", [
        ("e88c90c8e203401fa28e8f4ef03e657f", "Birincil aday: 10,7k yüz, 645 beğeni; 56,88 MB / 2K doku (boyut yüksek)."),
        ("d0ffca9b52864541ae5adbafb8d14064", "Ultra hafif: 3,5k yüz, 0,20 MB; dokusuz/düz — prototip ve düşük donanım için."),
        ("d2e0c38707c742d88ed4bd85df4ec8bf", "Detaylı alternatif: 19,5k yüz, 31,83 MB / 4K doku."),
        ("55c00242c4024307a761a89167e39a7c", "Alternatif tüfek (Mosin-Nagant): 9,1k yüz, 318 beğeni; 48,07 MB / 4K doku."),
    ]),
    ("P92 — tabanca", "Öneri: adaş model **Beretta M92** (görsel olarak önizlemede doğrulanmalı); kalite/animasyon için **Colt M1911 (Ole Gunnar Isager)**.", [
        ("b2f1e4ad5d4646859116e9a92c0ffb2b", "İsim eşleşmesi (P92 ≈ Beretta 92): 2,2k yüz, 0,17 MB / 512 doku; düşük beğeni, görsel kontrol şart."),
        ("26adfd631730494ab0fc80c806eada77", "Beğenilen alternatif (926): 2,06k yüz, 1 anim, 11,08 MB / 2K."),
        ("117f542d21954ae0a59afaedadcff338", "Hafif alternatif: 2,8k yüz, 0,39 MB."),
    ]),
    ("Oyuncu ve bot karakteri", "Öneri: **Tactical Soldier (game ready) low poly** dengeli birincil aday. **Modern Army Soldier** animasyon kapsamıyla öne çıkar ama 128px doku / 1,16k yüz ile görsel olarak çok düşük; önce görsel kontrol. **Survivor** hafif, silahsız durumlar için iyi.", [
        ("37566d930fa7404f87847b7fca8dca97", "En kapsamlı animasyon seti: 23 anim — idle/walk/run/jump/shoot/reload/death, çömelme, yüzüstü sürünme ve geçişler. 1,16k yüz, 128px doku, 4,29 MB."),
        ("2bfce585144d4403a3ddf76a0e65767a", "Dengeli birincil aday: 24,1k yüz, 10 anim (ateş, çömelme, yürüme, yüzüstü, el bombası atma, zıplama, ölümler), 24,54 MB / 1K doku."),
        ("ef698ce36b1545a78ce592dd3db4c7ed", "Yüksek kaliteli görsel (837 beğeni): 31,8k yüz, 1 anim, 126,47 MB / 4K; doku küçültme ve animasyon incelemesi gerekir."),
        ("d13155dadb914e9cb8c2998f638ddc02", "Hafif: 12,9k yüz, 2,84 MB / 1K. Açıklamaya göre Idle (korkmuş), Walk, Run, Jump, Fall seti; silahsız/lobi/paraşüt için iyi."),
        ("e9aa211b67264dc086af1d2f4d4e3d84", "Statik aday: 15,6k yüz, 29,52 MB / 2K, 416 beğeni; animasyon listelenmiyor."),
    ]),
    ("Loot sandığı", "Öneri: açılma animasyonu için **Supply Crate (Open Animation)**; statik ve kaliteli görünüm için **Game Ready Loot Crate**.", [
        ("1f8f587ee25c4554a8cd10cd66ec2179", "Birincil statik aday: 6,56k yüz, 4,68 MB / 2K, 310 beğeni."),
        ("4c9619e4336f4cbe9390d4c679e04fc2", "Birkaç sandık içeriyor: 9,12k yüz, 9,48 MB / 2K, 293 beğeni."),
        ("00814d950f8f40c9b5e1153201cb8186", "Ultra hafif: 386 yüz, 0,55 MB / 512 doku."),
        ("c3845d3a4dfa41f683718ef669eabb96", "Açılma animasyonlu: 570 yüz, 1 anim, 14,14 MB / 2K; `lootBoxModel` için."),
    ]),
    ("Konteyner", "Öneri: **Classic Shipping Container** kaliteli birincil aday; uzak LOD için 70 ve 12 yüzlü sürümler var.", [
        ("772f4be391a245f699c54e6cf157c58d", "Birincil: 17,1k yüz, 12,34 MB / 2K, 862 beğeni."),
        ("dec32c3dcc984ee79f914ebcd51bed44", "Alternatif: 6,95k yüz, 51,28 MB / 4K, 398 beğeni."),
        ("e3e3d65dd11a4d568892f63f36228ee7", "Çok hafif: 70 yüz, 2,23 MB / 2K."),
        ("27a114c8a5a7476fb28c54a0177ee6c7", "Ultra hafif: 12 yüz, 0,30 MB / 1K; uzak LOD."),
    ]),
    ("Ekipman ve loot parçaları", "Mevcut kask/yelek/çanta/medkit/mermi kutusu için doğrudan kullanılabilir. `Combat Vest` 8K doku ile geliyor, mutlaka küçültün.", [
        ("ad5de2de22af429cbcaf2a96e3520b80", "PBR kask: 8,4k yüz, 47,32 MB / 4K; 979 beğeni."),
        ("82adf376164f4d99a4e0b2949930e2ad", "Kulaklıklı taktik kask: 19,1k yüz, 6,97 MB / 4K."),
        ("ce92c014efd140deb6e918b3c59bf539", "Savaş yeleği: 13,7k yüz, 90,67 MB / 8K; 841 beğeni."),
        ("7c41d35e505c4057abe60f89537408bd", "Yelek/kılıf düşük poligon paketi: 18,2k yüz, 3,36 MB / 1K."),
        ("9fa2da2c42234b58896e8d23393cac24", "Taktik sırt çantası: 1,47k yüz, 37,11 MB / 4K; 661 beğeni."),
        ("e5bbfa708fce411fb6ffbd18d50c971f", "Medkit: 2,35k yüz, 4,66 MB / 2K."),
        ("d6f4264eb14b4ee88c1ecd0252129fd1", "10mm mermi kutusu: 2,9k yüz, 11,54 MB / 2K."),
        ("05e2a29118c3408eaa574bcec6997aba", "M67 el bombası: 1,61k yüz, 4,18 MB / 2K."),
    ]),
    ("Araç, paraşüt ve airdrop uçağı", "Projede şu an araç yok; ileride eklenecekse UAZ, C-17 ve paraşüt modelleri hazır. Sadece model; ayrı tekerlek/rotor animasyonu yok.", [
        ("09016f12adde42e996c29209635e2b92", "UAZ 001: 10,6k yüz, 45,77 MB / 4K, 376 beğeni."),
        ("eec0c0fa0435408599bb30e65c1bdcaa", "Uaz: 20k yüz, 8,67 MB / 2K, 282 beğeni — mobil için daha dengeli."),
        ("4f45aa2e9180437b9687b3d567069ca9", "UAZ 452: 7,97k yüz, 5,76 MB / 2K; minibüs tarzı."),
        ("af52e08feebc4d94a244692212ac25bb", "Army Parachute: 17,8k yüz, 48,6 MB / 4K."),
        ("549bce95137c4304b771a2b046420c6f", "C-17 kargo uçağı: 39,1k yüz, 3,58 MB / 2K; airdrop uçağı."),
    ]),
    ("Çevre (ağaç, taş, çadır, gözetleme kulesi)", "Mevcut `IslandGenerator` / `BuildingFactory` çoğunlukla primitive; bu modeller adayı çeşitlendirmek için. Ağaçlar için LOD/billboard gerekir.", [
        ("f0f9eb5e6c104bbb8e1f41c97019e6f2", "Tree Animate: 18,7k yüz, 1 anim, 8,5 MB / 1K; 1947 beğeni."),
        ("9d9ce79d3ae040619e96d5b22c7de1a6", "Stylized Bush: 988 yüz, 0,56 MB / 1K; 1248 beğeni."),
        ("ea6e844754da494a9c38501b4fff92ad", "Low Poly Tree Pack: 8,8k yüz, 0,66 MB; dokusuz stilize."),
        ("240ce9cf0ad3474f809a59f9446e63cd", "Coniferous Forest Assets Pack: 58,4k yüz, 34,86 MB / 2K; 710 beğeni."),
        ("4b27adcf92f644bdabf8ecc6c5bef399", "Maple tree: 12,5k yüz, 4,63 MB / 512, 982 beğeni."),
        ("e06d68ead08a4c44bfd5f826ecca4987", "Tent_Military: 38,5k yüz, 9,34 MB / 2K."),
        ("bda39e79dbfa4976b1791b6b1f58259c", "Watchtower: 2,1k yüz, 8,46 MB / 2K."),
        ("24c821bbe0a1469ba66b9d5894546d9a", "Western Stylised Rock: 2,3k yüz, 13,6 MB / 2K; 549 beğeni."),
    ]),
]

WEAPON_ANIM = [
    ("662fc74dda2646cfb48fc610705768ef", "5 anim: Draw, Fire (single), Reload, Reload Empty, Holster. 14,8k yüz, 10,99 MB / 2K."),
    ("ca37ea9148dc4fcc9cc632175d311b23", "8 anim; SMG + FPS kollar; 29,3k yüz, 130,68 MB / 4K. Yazar: model eNse7en, kollar DJMaesen."),
    ("c15ae8393d824f5b929e3f69691cdd31", "6 anim; keskin nişancı + FPS kollar; 34,8k yüz, 104,97 MB / 4K."),
    ("0d7a343dcb6f401197a73c91aee93f6d", "5 anim; tabanca + FPS kollar; 32,7k yüz, 109,24 MB / 4K."),
    ("5f2d0ed780a94724b36ab505f7564057", "8 anim; tüfek + FPS kollar; 26,7k yüz, 104,12 MB / 4K. Yazar tüfekte vertex sorunu olduğunu not ediyor."),
    ("fabbdb28933b4209a49405a6d7842490", "5 anim: Take, Shoot, Reload, Idle, Watch (+ Hide). 25,6k yüz, 8,72 MB / 2K."),
    ("f5174e499bff4d96b528c891b08c2015", "Tek animasyon içinde 7 bölüm: UP, INSPECTION, RELOAD, FIRE, CHAMBER, RELOAD2, DOWN. 21,8k yüz, 54,84 MB / 4K."),
    ("a0e1e52051294bebb8a716df9e69434d", "Tek animasyon içinde 7 bölüm: UP, INSPECTION, RELOAD, SHOOT, NO AMMO, RELOAD 2, DOWN. 75,8k yüz, 88,63 MB / 4K."),
    ("9c05037d7d114ff28a82d8a83003b2bd", "Tek animasyon içinde: UP, INSPECTION, RELOAD, RELOAD 2, SHOOT, NO AMMO, DOWN. 36,2k yüz, 65,56 MB / 4K."),
    ("b95778a564094fc3a49d1d6a3b6a30ab", "Tam FPS karakter rigi, 11 anim; 46,8k yüz, 115,92 MB / 4K."),
    ("e2815a5bea3a4e3895b3c29a2586e671", "Tam FPS karakter rigi, 11 anim; 26,5k yüz, 50,93 MB / 4K."),
    ("55e18a2851ba4a23a207015decdbe260", "Tek animasyon, kare aralıkları: 0-9 fire, 9-100 reload, 101-111 hide, 11-149 ready, 150-165 melee; 14,7k yüz, 26,98 MB / 2K."),
]
CHAR_ANIM = [
    ("37566d930fa7404f87847b7fca8dca97", "23 anim: idle, walk, run, jump, shoot, reload, death; çömelme ve yüzüstü varyantları; otur-kalk/geçişler. 1,16k yüz, 128px doku."),
    ("2bfce585144d4403a3ddf76a0e65767a", "10 savaş animasyonu: ateş, çömelme, yürüme, yüzüstü, el bombası atma, zıplama, birden çok ölüm. 24,1k yüz, 1K doku."),
    ("d13155dadb914e9cb8c2998f638ddc02", "Açıklamaya göre Idle (korkmuş), Walk, Run, Jump, Fall. 12,9k yüz, 1K doku."),
    ("fba4a9304cf340558f7e5a0a42962bc1", "2 anim; stilize asker; 33,5k yüz, 8,68 MB / 2K."),
    ("df8e34831848465e96cffc8a88ecbaa8", "1 anim (Walk, Mixamo üretimi); 7,8k yüz, 2,44 MB / 1K; açıklamaya göre FBX + GLB + OBJ."),
]


def sf_link(m):
    return "https://sketchfab.com/models/" + m["uid"]


def clean(s):
    return s.replace("|", "·").replace("\n", " ").strip()


def num(n):
    return f"{n:,}".replace(",", ".")


def lic(label):
    return "CC0" if label == "CC0 Public Domain" else "CC-BY" if label == "CC Attribution" else label


def sf_table(rows, with_likes=True):
    out = ["| Model | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | Beğeni | Not |",
           "|---|---|---|---:|---:|---:|---:|---|"]
    for uid, note in rows:
        m = SF[uid]
        tex = f'{m["glbTextureMax"]}px' if m.get("glbTextureMax") else "doku yok"
        out.append(f'| [{clean(m["name"])}]({sf_link(m)}) | {m["author"]} | {lic(m["license"])} | '
                   f'{num(m["faces"])} | {m["animations"]} | {m["glbMB"]} MB ({tex}) | {num(m["likes"])} | {note} |')
    return "\n".join(out)


def sound_table(rows):
    out = ["| Ses | Süre | Not |", "|---|---:|---|"]
    for sid, note in rows:
        s = FS[sid]
        url = f'https://freesound.org/people/{quote(str(s["author"]), safe="")}/sounds/{sid}/'
        dur = f'{float(s["duration"]):.2f}'.replace(".", ",")
        out.append(f'| [{clean(s["title"])}]({url}) — {s["author"]} | {dur} sn | {note} |')
    return "\n".join(out)


def main():
    L = []
    a = L.append
    a("# PUBGClone — Ses, Model ve Animasyon Adayları")
    a("")
    a("**Araştırma tarihi:** 23 Aralık 2026 · **Durum:** yalnızca araştırma; hiçbir ses/model indirilmedi.")
    a("")
    a("**Proje:** Unity 6000.7.1, URP 17.7, Android/ARM64, 20 kişilik battle royale. Bu belge, şu anda placeholder olan görseller ve `GameAudio` içinde prosedürel üretilen sesler için internette bulunmuş, lisansı ve teknik verisi doğrulanmış adayları listeler.")
    a("")
    a("## Nasıl araştırıldı / nasıl okunmalı")
    a("")
    a("- **Sketchfab public search API** (`downloadable=true`, yalnızca **CC0 ve CC-BY**): 638 tekil model adayı tarandı; kısa listede 63 tekil model var. Animasyon araması `animated=true` ile yapıldı.")
    a("- **Freesound**: yalnızca `license:\"Creative Commons 0\"` filtresi; 549 tekil aday + birkaç ek arama. Kısa listeye giren **67 kaydın kendi sayfası tek tek açılıp CC0 bağlantısı doğrulandı**.")
    a("- **Elle doğrulanan diğer kaynaklar:** Kenney (CC0), Sonniss GDC (ticari kullanıma açık, atıf yok), OpenGameArt (CC0 / CC-BY), Mixkit (kendi lisansı).")
    a("- **Hiçbir model, ses, doku veya önizleme resmi indirilmedi.** JSON dosyaları yalnızca meta veri ve önizleme URL'leri içerir.")
    a("- **Yüz:** Sketchfab `faceCount` değeri; üçgen sayısı bunun ~2 katı olabilir. Kabaca mobil hedef: silah ≤10–15k, karakter ≤30k yüz (LOD ile daha da düşük).")
    a("- **GLB:** Sketchfab API'nin `archives.glb.size` değeri; doku dahil paket boyutu. 4K/8K dokular mobilde 1K–2K'ya düşürülmeli. `doku yok` = GLB'de doku sayısı 0 (düz malzeme).")
    a("- **Anim:** `animationCount`. Bazı modellerde 1 animasyon içinde birden çok hareket bölümü vardır; bunlar Not sütununda yazıyor.")
    a("- **Beğeni** ve indirme sayısı yalnızca topluluk sinyali; kalite garantisi değil. Karar öncesi Sketchfab/Freesound önizlemesine bakın.")
    a("- Tüm Sketchfab adayları kontrol gününde indirilebilirdi (`isDownloadable=true`) ve CC0/CC-BY lisanslıydı. **CC-BY'de yazar adı + bağlantı zorunlu**, CC0'da zorunlu değil.")
    a("")
    a("## Hızlı karar tablosu")
    a("")
    a("| İhtiyaç | İlk denenecek aday | Neden | Yedek |")
    a("|---|---|---|---|")
    a("| AR-47 | [Ak47 — wburton](https://sketchfab.com/models/831519a097d84e079fd8bc4b15e5b57d) | 3,35k yüz, **9 animasyon**, 9,27 MB; hem model hem FPS animasyonu | [AK 47 PBR — ErhanMatur](https://sketchfab.com/models/16f2058586d643818871bfb1a90f47a1) (17,9k yüz, 5,88 MB, statik) |")
    a("| SMG-9 | [Mp5 — Long Nguyễn](https://sketchfab.com/models/fa9b8914fda34acb9a54fa64e99d5608) + [SMG FPS Animations — Cransh](https://sketchfab.com/models/ca37ea9148dc4fcc9cc632175d311b23) | 1,87k yüz / 0,45 MB model; ayrı 8 animasyonlu SMG paketi | [Animated MP5 — JUST](https://sketchfab.com/models/19278d5f4a334f4abf320bc303ff9be1) (3 anim, 31,2k yüz) |")
    a("| BOLT-98 | [Low-Poly Kar98K — TastyTony](https://sketchfab.com/models/d0ffca9b52864541ae5adbafb8d14064) + [FPS animations sniper rifle — Cransh](https://sketchfab.com/models/c15ae8393d824f5b929e3f69691cdd31) | 3,5k yüz / 0,20 MB model; 6 animasyonlu keskin nişancı paketi | [Kar98k Free Model — Danya](https://sketchfab.com/models/e88c90c8e203401fa28e8f4ef03e657f) (10,7k yüz, 645 beğeni) |")
    a("| P92 | [Beretta M92 — Lolik123654](https://sketchfab.com/models/b2f1e4ad5d4646859116e9a92c0ffb2b) | P92 ≈ Beretta 92 isim eşleşmesi; 2,2k yüz, 0,17 MB | [Colt M1911 — Ole Gunnar Isager](https://sketchfab.com/models/26adfd631730494ab0fc80c806eada77) (926 beğeni, 1 anim) |")
    a("| Karakter / bot | [Tactical Soldier (game ready) low poly](https://sketchfab.com/models/2bfce585144d4403a3ddf76a0e65767a) | 24,1k yüz, **10 savaş animasyonu**, 1K doku, 24,54 MB | [Modern Army Soldier (+24 animasyon)](https://sketchfab.com/models/37566d930fa7404f87847b7fca8dca97) — kapsam çok iyi, doku 128px (görsel kontrol); [Survivor](https://sketchfab.com/models/d13155dadb914e9cb8c2998f638ddc02) 12,9k yüz, 2,84 MB |")
    a("| Loot sandığı | [Supply Crate (Open Animation)](https://sketchfab.com/models/c3845d3a4dfa41f683718ef669eabb96) | 570 yüz, 1 açılma animasyonu, 14,14 MB | [Game Ready Loot Crate](https://sketchfab.com/models/1f8f587ee25c4554a8cd10cd66ec2179) (6,56k yüz, 310 beğeni) |")
    a("| Konteyner | [Classic Shipping Container](https://sketchfab.com/models/772f4be391a245f699c54e6cf157c58d) | 17,1k yüz, 12,34 MB, 862 beğeni | [Shipping container (low poly)](https://sketchfab.com/models/e3e3d65dd11a4d568892f63f36228ee7) (70 yüz) |")
    a("| Ses seti | [Freesound CC0 kısa listesi](#sesler) — özellikle [AK47 loop](https://freesound.org/people/GaryQ/sounds/111045/), [9mm pistol shot](https://freesound.org/people/michorvath/sounds/427592/), [Sniper Shot](https://freesound.org/people/LeMudCrab/sounds/163460/) | 67 doğrulanmış CC0 kayıt; mevcut 9 sentetik sesin tamamı karşılanıyor | [Kenney](https://kenney.nl/assets/category:Audio) (UI/darbe) + [Sonniss](https://sonniss.com/gameaudiogdc) (yüksek kaliteli geniş arşiv) |")
    a("")
    a("> Not: SMG-9 için MP5, BOLT-98 için Kar98k, AR-47 için AK-47/AKM ve P92 için Beretta/M1911 seçildi; bunlar oyunun 4 silahına birebir değil, tür/görünüm benzerliği üzerinden aday. Animasyon paketleri çoğunlukla farklı silah rig'leri için hazır; **retarget/uyarlama işi gerekir**.")
    a("")
    a("## Sesler")
    a("")
    a("Aşağıdaki **67 kaydın tamamı Freesound'da CC0 1.0** ve kendi sayfalarından lisans doğrulaması yapıldı (23.12.2026). Bağlantılar doğrudan ses sayfasına gider; dosya indirilmedi. Süreler kaydın tamamıdır — oyuna genellikle bir bölümünü kesip kullanmak gerekir.")
    for title, rows in SOUND_GROUPS:
        a("")
        a("### " + title)
        a("")
        a(sound_table(rows))
    a("")
    a("### Ses kaynak havuzları (paket/arşiv)")
    a("")
    a("| Kaynak | Lisans | İçerik / not |")
    a("|---|---|---|")
    a("| [Kenney Interface Sounds](https://kenney.nl/assets/interface-sounds) | CC0 | 100 dosya; tıklama, üzerine gelme, açılma/kapanma. UI için en pratik paket. |")
    a("| [Kenney Impact Sounds](https://kenney.nl/assets/impact-sounds) | CC0 | 130 dosya; darbe, düşme, metal/toprak. Hitmarker, loot ve çarpma sesleri için iyi. |")
    a("| [Kenney — tüm Audio paketleri](https://kenney.nl/assets/category:Audio) | CC0 | RPG Audio, Sci-Fi Sounds, UI Audio vb. tümü CC0. |")
    a("| [Sonniss GameAudioGDC arşivi](https://sonniss.com/gameaudiogdc) | Ticari kullanıma açık, atıf gerekmez | 2015–2024 yıllık dev paketler. 2024: 9 parça / 23,5 GB. Gerçek silah kayıtları, foley, ambiyans için yüksek kalite; seçip kullanmak gerekir. |")
    a("| [OpenGameArt — 100 CC0 SFX (rubberduck)](https://opengameart.org/content/100-cc0-sfx) | CC0 | 2,9 MB zip, 100 ses: metal, cam, kapı, darbe, patlama, su. |")
    a("| [OpenGameArt — Tactical Weapons And Tactics Sound Pack (XCVG)](https://opengameart.org/content/tactical-weapons-and-tactics-sound-pack) | CC-BY 4.0 / CC-BY 3.0 / OGA-BY 3.0 | 11,5 MB; silah sesleri, acı/ölüm sesleri, düşman sesleri. Jam projesi olduğu için kalite değişken; **atıf zorunlu**, kaynak listesi için paketteki README'ye bakın. |")
    a("| [Mixkit Sound Effects](https://mixkit.co/free-sound-effects/) | [Mixkit Sound Effects Free License](https://mixkit.co/license/#sfxFree) | Tek tek seçim yapılmadı; alternatif stok ses kaynağı. |")
    a("| [Freesound — CC0 filtresi](https://freesound.org/search/?f=license%3A%22Creative+Commons+0%22) | CC0 | Daha fazla arama için doğrudan filtre bağlantısı. |")
    a("")
    a("## Sketchfab modelleri")
    a("")
    a("Tüm satırlar **indirilebilir** ve **CC0 / CC-BY** lisanslı. Yüz sayıları Sketchfab `faceCount`, boyutlar `archives.glb.size` değeridir. Lisansı NC/ND olanlar ve marka/IP riski taşıyan (PUBG, Fortnite, Halo vb.) modeller kısa listeye alınmadı.")
    for title, intro, rows in MODEL_GROUPS:
        a("")
        a("### " + title)
        a("")
        a(intro)
        a("")
        a(sf_table(rows))
    a("")
    a("## Animasyonlar (Sketchfab)")
    a("")
    a("Animasyon araması yalnızca indirilebilir + CC0/CC-BY + animasyonlu sonuçlarla yapıldı. **FPS silah paketleri** genellikle kollar + silah birlikte gelir ve 4K dokuludur; projede ayrı bir kollar yoksa sadece silah modelini kendi rig'inize bağlamanız ya da paketin rig'ini kullanmanız gerekir. **BURNER** paketleri tek animasyon içinde bölümler barındırır (açıklamadaki sırayla).")
    a("")
    a("### Silah / FPS animasyon paketleri")
    a("")
    a("| Paket | Yaratıcı | Lisans | Yüz | Anim | GLB (maks doku) | İçerik / not |")
    a("|---|---|---|---:|---:|---:|---|")
    for uid, note in WEAPON_ANIM:
        m = SF[uid]
        tex = f'{m["glbTextureMax"]}px' if m.get("glbTextureMax") else "doku yok"
        a(f'| [{clean(m["name"])}]({sf_link(m)}) | {m["author"]} | {lic(m["license"])} | {num(m["faces"])} | {m["animations"]} | {m["glbMB"]} MB ({tex}) | {note} |')
    a("")
    a("### Karakter animasyonları")
    a("")
    a("| Karakter | Yaratıcı | Lisans | Yüz | Anim | GLB | Animasyon kapsamı |")
    a("|---|---|---|---:|---:|---:|---|")
    for uid, note in CHAR_ANIM:
        m = SF[uid]
        a(f'| [{clean(m["name"])}]({sf_link(m)}) | {m["author"]} | {lic(m["license"])} | {num(m["faces"])} | {m["animations"]} | {m["glbMB"]} MB | {note} |')
    a("")
    a("**Yorum:** Bu proje için en değerli iki karakter adayı `Modern Army Soldier with +24 pro Animations` (animasyon kapsamı ve mobil boyut) ile `Tactical Soldier (game ready) low poly` (doku/yüz dengesi). İlki 128px doku ile görsel olarak zayıf kalabilir; ikisini de indirmeden Sketchfab önizlemesinden karşılaştırın. Mevcut oyunda el bombası ve yüzüstü sürünme animasyonları var mı kontrol edilmeli; `Tactical Soldier` bunları da kapsıyor.")
    a("")
    a("### Alternatif: Mixamo (Sketchfab dışı)")
    a("")
    a("Adobe Mixamo (mixamo.com), hazır insan rig'lerine yürüme, koşma, çömelme, nişan alma, ölme gibi çok sayıda hazır animasyon sunar. Bu proje için özellikle insan karakter animasyonlarını hızlıca çoğaltmak adına yedek plan olarak düşünülebilir; lisans/kullanım koşulları indirme öncesinde kontrol edilmeli. Bu araştırmada Mixamo'dan hiçbir dosya indirilmedi.")
    a("")
    a("## Projeye entegrasyon notları")
    a("")
    a("- **Model yuvaları** (`Assets/Scripts/Visual/VisualConfig.cs`): `weaponAr47Model`, `weaponSmg9Model`, `weaponBolt98Model`, `weaponPistolModel`, `playerModel`, `botModel`, `lootBoxModel`, `containerModel`. Yalnızca bu 8 yuva için öneri yukarıda; ekipman/araç/çevre ekstra fikirlerdir.")
    a("- **Animasyon altyapısı yok:** `CharacterVisual` yalnızca `PlaceholderArt` ile ilkel gövde kuruyor; mevcut kodda Animator.Controller okuma/atama yok. Animasyonlu karakter kullanmak için model + rig + Animator Controller eklenmeli ve `CharacterVisual`/`PlayerCamera` tarafında entegrasyon yapılmalı. Bu araştırma kod değiştirmedi.")
    a("- **Silah görselleri:** `PlaceholderArt.BuildWeaponVisual` yalnızca bir GameObject prefab'ı örnekliyor ve gövde + namlu için primitive kuruyor. FPS animasyonlu bir silah için namlu/Muzzle noktası, şarjör ve el konumları ayrıca eşlenmeli. Ateş eden modelin namlusu `+Z`'ye bakacak şekilde yerleştirilmeli (`Muzzle` child'ı korunmalı).")
    a("- **Unity içe aktarma:** Sketchfab indirmeleri GLB/glTF, FBX, OBJ ve/veya `.blend` olabilir. GLB/glTF için Unity'de glTFast gibi bir paket gerekir; ya da Blender'da FBX'e çevrilir. `source` arşivi `.blend` ise doğrudan Unity'ye atılmaz. Import sonrası ölçek/eksen ve URP materyal dönüşümü kontrol edilmeli.")
    a("- **Mobil bütçe:** 4K/8K dokulu modellerin (ör. Combat Vest 8K, Cransh paketleri 4K) dokuları 1024–2048'e küçültülmeli; gereksiz kanallar (metallic/roughness/normal) birleştirilmeli. 8K doku Android'de çoğu cihazda uygun değildir.")
    a("- **Ses entegrasyonu:** `GameAudio` şu an 9 sesi çalışma anında sentezliyor: `gunshot` (AR/SMG), `gunshotBolt`, `footstep`, `hit`, `reload`, `ui`, `zoneWarning`, `wind` (2D döngü), `zoneHum` (2D döngü). 3D tek atışlar 10 slotluk havuzdan, 2D UI ise ayrı kaynaktan çalıyor. Gerçek dosyalara geçerken bu 9 slota karşılık gelenleri seçip kalanları (hitmarker, headshot, kill, ekipman, medkit, ambiyans, paraşüt, araç) yeni çağrılar olarak eklemek gerekir.")
    a("- **Ses formatı:** 3D sesler **mono**, 44.1/48 kHz, 16-bit WAV/OGG olmalı (Unity ikisini de destekler). Döngülerde baş/son kesme noktası ve crossfade ayarlanmalı; aksi halde tık sesi oluşur. Ses seviyelerini normalize edip (ör. -1 dBFS tepe) mobil için 128–192 kbps OGG'ye çevirmek boyutu küçültür.")
    a("- **Atıf:** CC-BY model/sesler için oyun içi krediler (Ayarlar → Krediler) ve depoda `CREDITS.md` gerekir. Biçim: model/ses adı — yaratıcı — bağlantı — lisans. CC0 için zorunlu değil ama kayıt için tutmak iyi fikir. Lisans bilgileri indirme anında değişebilir; **indirme günü** model/ses sayfasından tekrar doğrulanmalı.")
    a("- **Kaçınılması gerekenler:** CC-BY-NC / CC-BY-ND lisanslı içerikler, kaynağı belirsiz 'PUBG/Fortnite/Halo' ripleri, 100k+ yüzlü modeller. Bazı modellerin başlığında 'CC0' yazsa da Sketchfab lisans etiketi CC-BY olabilir; etiket esastır.")
    a("- **Yasal not:** Bu belge yatırım/hukuk tavsiyesi değildir; ticari sürüm öncesi lisans metinlerini ve gerekirse bir hukukçu görüşünü kontrol edin. Silah/asker modelleri genel amaçlıdır, marka veya gerçek kişi temsili içermemesi için başlık/açıklama kontrol edilmelidir.")
    a("")
    a("## Ek dosyalar (bu araştırmanın ham verisi)")
    a("")
    a("- [sketchfab_candidates.json](asset-research/sketchfab_candidates.json) — 638 tekil model; ad, yaratıcı, lisans, yüz, animasyon, GLB boyutu, açıklama, etiketler, sorgu kaynağı, önizleme URL'si.")
    a("- [freesound_candidates.json](asset-research/freesound_candidates.json) — 549 tekil CC0 ses; başlık, yaratıcı, süre, indirme sayısı, açıklama, etiketler, sorgu kaynağı.")
    a("- [freesound_extra.json](asset-research/freesound_extra.json) — kısa listeye ek aramalarla giren 8 CC0 sesin doğrulanmış meta verisi.")
    a("- [sketchfab_search.py](asset-research/sketchfab_search.py), [freesound_search.py](asset-research/freesound_search.py), [build_report.py](asset-research/build_report.py) — yeniden üretmek için betikler.")
    a("")
    a("**Araştırma yöntemi sınırı:** Model/seslerin görsel/işitsel kalitesi yalnızca meta veri, açıklama ve kullanıcı sayıları üzerinden değerlendirildi; hiçbiri indirilip incelenmedi. Kesin karar için her adayın kendi sayfasındaki önizlemeye bakılmalı.")

    OUT.write_text("\n".join(L) + "\n", encoding="utf-8")
    print(f"wrote {OUT} ({len(L)} lines)")


if __name__ == "__main__":
    main()
