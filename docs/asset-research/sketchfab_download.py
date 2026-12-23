"""Sketchfab model downloader for the PubgClone asset shortlist.

Usage:
    set SKETCHFAB_TOKEN=<your api token>      (sketchfab.com -> Settings -> Password & API -> API token)
    python docs/asset-research/sketchfab_download.py

Authorization is OAuth2 Token; the token is read from the environment and never written to disk.
Glossary: cc-by = attribution required (see CREDITS.md).
"""
import io, json, os, sys, urllib.request, urllib.error

API = "https://api.sketchfab.com/v3"
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))

# folder, file name, uid, slot in VisualConfig, license note
MODELS = [
    ("Weapons",  "ak47",            "831519a097d84e079fd8bc4b15e5b57d", "weaponAr47Model",  "CC-BY, wburton"),
    ("Weapons",  "mp5",             "fa9b8914fda34acb9a54fa64e99d5608", "weaponSmg9Model",  "CC-BY, Long Nguyen"),
    ("Weapons",  "kar98k",          "d0ffca9b52864541ae5adbafb8d14064", "weaponBolt98Model","CC-BY, TastyTony"),
    ("Weapons",  "fps_sniper",      "c15ae8393d824f5b929e3f69691cdd31", None,               "CC-BY, Cransh"),
    ("Weapons",  "beretta_m92",     "b2f1e4ad5d4646859116e9a92c0ffb2b", "weaponPistolModel","CC-BY, Lolik123654"),
    ("Characters","tactical_soldier","2bfce585144d4403a3ddf76a0e65767a", "playerModel",      "CC-BY, MissingTray1151"),
    ("Props",    "supply_crate",    "c3845d3a4dfa41f683718ef669eabb96", "lootBoxModel",     "CC-BY, Smokahontas"),
    ("Props",    "container_lowpoly","e3e3d65dd11a4d568892f63f36228ee7", "containerModel",  "CC-BY, ehsan.avard"),
    ("Props",    "c17_plane",       "549bce95137c4304b771a2b046420c6f", None,               "CC-BY, HaVe"),
]


def get(url, token=None, raw=False):
    req = urllib.request.Request(url, headers={"User-Agent": "PubgClone-asset-fetch/1.0"})
    if token:
        req.add_header("Authorization", "Token " + token)
    with urllib.request.urlopen(req, timeout=120) as r:
        data = r.read()
    return data if raw else json.loads(data.decode("utf-8"))


def main():
    token = os.environ.get("SKETCHFAB_TOKEN", "").strip()
    if not token:
        print("SKETCHFAB_TOKEN yok. sketchfab.com -> Settings -> Password & API -> API token")
        return 2

    credits = []
    ok = 0
    for folder, name, uid, slot, note in MODELS:
        out_dir = os.path.join(ROOT, "Assets", "Art", folder)
        os.makedirs(out_dir, exist_ok=True)
        target = os.path.join(out_dir, name + ".glb")
        try:
            meta = get(API + "/models/" + uid)
            license_slug = (meta.get("license") or {}).get("slug", "?")
            face_count = (meta.get("faceCount") or 0)
            author = (meta.get("user") or {}).get("displayName", "?")
            title = meta.get("name", name)
            dl = get(API + "/models/" + uid + "/download", token=token)
            urls = dl.get("glb") or dl.get("gltf") or {}
            link = urls.get("url") or dl.get("url")
            if not link:
                print("  %-18s NO GLB LINK (%s)" % (name, list(dl.keys())))
                continue
            blob = get(link, token=token, raw=True)
            io.open(target, "wb").write(blob)
            ok += 1
            print("  %-18s ok  %.1f MB  %s  %d yuz  %s" % (name, len(blob) / 1048576.0, license_slug, face_count, author))
            credits.append("| %s | %s | %s | %s | CC-BY 4.0 | %s |" % (title, author, uid, slot or "-", note))
        except urllib.error.HTTPError as e:
            print("  %-18s HTTP %s %s" % (name, e.code, e.read()[:160]))
        except Exception as e:
            print("  %-18s ERR %s" % (name, str(e)[:160]))

    print("indirilen: %d / %d" % (ok, len(MODELS)))
    if credits:
        print("\nCREDITS satirlari:")
        for c in credits:
            print(c)
    return 0 if ok == len(MODELS) else 1


if __name__ == "__main__":
    sys.exit(main())
