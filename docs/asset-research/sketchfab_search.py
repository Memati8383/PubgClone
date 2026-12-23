"""Sketchfab public search -> compact metadata for a PUBG-style mobile BR.

Read-only: this script only reads search metadata. It never downloads a model.
Usage: python sketchfab_search.py [--out sketchfab_candidates.json]
"""
import json
import sys
import time
import urllib.parse
import urllib.request
from pathlib import Path

API = "https://api.sketchfab.com/v3/search"
LICENSES = ("cc0", "by")  # commercial-friendly only for the first pass
PER_QUERY = 10

GROUPS = {
    "ar47": ["ak47", "ak-47", "akm", "assault rifle low poly"],
    "smg9": ["mp5", "smg", "ump45", "submachine gun low poly"],
    "bolt98": ["kar98k", "sniper rifle", "mosin nagant", "bolt action rifle"],
    "p92": ["m1911", "glock pistol", "p92", "pistol low poly"],
    "character": ["soldier", "military character", "battle royale character", "rigged soldier"],
    "loot": ["military crate", "loot crate", "airdrop crate", "supply crate"],
    "container": ["shipping container", "cargo container"],
    "gear": ["tactical helmet", "bulletproof vest", "military backpack", "medkit", "ammo box", "frag grenade"],
    "vehicle": ["uaz", "military jeep", "battle royale vehicle", "military helicopter", "cargo plane", "parachute"],
    "environment": ["low poly tree", "pine tree game asset", "rock game asset", "bush low poly", "military tent", "watchtower"],
    "animation": ["rifle reload animation", "rifle shooting animation", "soldier walk animation",
                  "soldier run animation", "soldier death animation", "parachute animation",
                  "soldier animation pack", "fps animation pack",
                  "soldier animated", "military animated", "character animation pack",
                  "walk cycle", "run cycle", "crouch animation", "prone animation", "jump animation",
                  "vault animation", "third person shooter animation", "reload rifle", "fps arms",
                  "bolt action animation", "shooting animation", "battle royale animation"],
}
ANIMATED_ONLY = {"animation"}


def get(params):
    url = API + "?" + urllib.parse.urlencode(params)
    for attempt in range(4):
        try:
            with urllib.request.urlopen(url, timeout=40) as r:
                return json.load(r)
        except Exception as e:  # noqa: BLE001 - one retry path for rate limits
            if attempt == 3:
                raise
            wait = 3 * (attempt + 1)
            print(f"  retry {wait}s after {e}", file=sys.stderr)
            time.sleep(wait)


def compact(m, group, query):
    archive = m.get("archives") or {}
    glb = archive.get("glb") or {}
    gltf = archive.get("gltf") or {}
    source = archive.get("source") or {}
    thumbs = ((m.get("thumbnails") or {}).get("images") or [])
    preview = ""
    if thumbs:
        preview = max(thumbs, key=lambda t: t.get("width", 0)).get("url", "")
    return {
        "uid": m["uid"],
        "name": m["name"],
        "author": (m.get("user") or {}).get("displayName"),
        "authorUrl": (m.get("user") or {}).get("profileUrl"),
        "url": "https://sketchfab.com/models/" + m["uid"],
        "license": (m.get("license") or {}).get("label"),
        "licenseUid": (m.get("license") or {}).get("uid"),
        "faces": m.get("faceCount"),
        "vertices": m.get("vertexCount"),
        "animations": m.get("animationCount"),
        "views": m.get("viewCount"),
        "likes": m.get("likeCount"),
        "published": (m.get("publishedAt") or "")[:10],
        "downloadable": m.get("isDownloadable"),
        "description": (m.get("description") or "").strip().replace("\r", ""),
        "tags": [t.get("name") for t in (m.get("tags") or [])],
        "glbMB": round(glb.get("size", 0) / 1048576, 2) if glb.get("size") else None,
        "glbTextureMax": glb.get("textureMaxResolution"),
        "gltfMB": round(gltf.get("size", 0) / 1048576, 2) if gltf.get("size") else None,
        "sourceMB": round(source.get("size", 0) / 1048576, 2) if source.get("size") else None,
        "preview": preview,
        "queries": [f"{group}:{query}"],
    }


def main():
    out = Path(sys.argv[sys.argv.index("--out") + 1]) if "--out" in sys.argv else Path("sketchfab_candidates.json")
    models = {}
    errors = []
    for group, queries in GROUPS.items():
        for query in queries:
            for lic in LICENSES:
                params = {"type": "models", "q": query, "downloadable": "true", "license": lic, "count": PER_QUERY}
                if group in ANIMATED_ONLY:
                    params["animated"] = "true"
                try:
                    data = get(params)
                except Exception as e:  # noqa: BLE001
                    print(f"FAIL {group}/{query}/{lic}: {e}", file=sys.stderr)
                    errors.append({"group": group, "query": query, "license": lic, "error": str(e)})
                    continue
                results = data.get("results") or []
                print(f"{group:12s} {query:30s} {lic:3s} -> {len(results)}")
                for m in results:
                    c = compact(m, group, query)
                    if c["uid"] in models:
                        if c["queries"][0] not in models[c["uid"]]["queries"]:
                            models[c["uid"]]["queries"].append(c["queries"][0])
                    else:
                        models[c["uid"]] = c
                time.sleep(0.25)
    payload = {"generatedAt": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()), "count": len(models),
               "errors": errors, "models": list(models.values())}
    out.write_text(json.dumps(payload, ensure_ascii=False, indent=1), encoding="utf-8")
    print(f"wrote {out} with {len(models)} unique models; errors={len(errors)}")


if __name__ == "__main__":
    main()
