"""Freesound search -> compact metadata for a PUBG-style mobile BR (CC0 only).

Read-only metadata lookup. It does NOT download audio; preview URLs are only recorded.
Usage: python freesound_search.py [--out freesound_candidates.json]
"""
import html
import json
import re
import sys
import time
import urllib.parse
import urllib.request
from pathlib import Path

SEARCH = "https://freesound.org/search/"
UA = "Mozilla/5.0 (asset research metadata lookup)"
LICENSE_FILTER = 'license:"Creative Commons 0"'
PER_QUERY = 7

QUERIES = {
    "gun_ar": ["AK47 gunshot", "assault rifle gunshot", "rifle single shot"],
    "gun_smg": ["submachine gun gunshot", "MP5 gunshot", "UZI gunshot"],
    "gun_sniper": ["sniper rifle gunshot", "bolt action rifle shot", "hunting rifle shot"],
    "gun_pistol": ["pistol gunshot", "9mm handgun gunshot"],
    "gun_distant": ["distant gunfire", "battlefield gunfire distant"],
    "reload": ["rifle reload magazine", "pistol reload", "bolt action rifle bolt cycle", "SMG reload"],
    "weapon_misc": ["gun dry fire", "weapon switch", "shell casing drop"],
    "impact_flesh": ["bullet impact flesh", "body impact thud", "punch body hit"],
    "impact_surface": ["bullet ricochet", "bullet impact metal", "bullet impact wood", "bullet impact concrete", "bullet impact dirt"],
    "bullet_whiz": ["bullet whiz", "bullet fly by"],
    "footstep_grass": ["footsteps grass", "footstep dirt"],
    "footstep_hard": ["footsteps concrete", "footsteps wood floor", "footsteps metal"],
    "movement": ["body fall ground thud", "jump land ground"],
    "vocal": ["male pain grunt", "male death grunt", "male effort grunt"],
    "heal": ["bandage wrap", "first aid medkit", "pill bottle"],
    "pickup": ["item pickup sound", "inventory pickup", "loot pickup"],
    "gear": ["armor equip", "backpack equip", "helmet equip"],
    "parachute": ["parachute open", "parachute wind"],
    "ambience": ["forest ambience birds loop", "wind loop", "ocean waves loop", "night crickets loop"],
    "zone": ["electric hum loop", "electric field buzz", "storm rumble"],
    "ui": ["ui click", "interface click", "notification beep", "warning alarm beep", "victory jingle"],
    "airdrop": ["airplane propeller loop", "cargo plane flyby", "heavy crate drop"],
    "objects": ["wooden crate open", "metal door creak", "door slam"],
    "vehicle": ["jeep engine loop", "car engine idle loop", "helicopter loop"],
    "explosion": ["grenade explosion", "explosion distant"],
}

CARD_SPLIT = '<div class="bw-search__result"'
ATTR = re.compile(r'data-(sound-id|username|title|duration|num-downloads|samplerate|num-comments)="([^"]*)"')
DESC = re.compile(r'<div class="max-h-60px[^"]*"\s*>\s*(.*?)\s*</div>', re.S)
TAG = re.compile(r'href="/browse/tags/([^/"]+)/"')
TAG_TEXT = re.compile(r'<a href="/browse/tags/[^"]*"[^>]*>\s*([^<]+?)\s*</a>')


def fetch(query, sort=None):
    params = {"q": query, "f": LICENSE_FILTER}
    if sort:
        params["s"] = sort
    u = SEARCH + "?" + urllib.parse.urlencode(params)
    req = urllib.request.Request(u, headers={"User-Agent": UA})
    with urllib.request.urlopen(req, timeout=45) as r:
        return r.read().decode("utf-8", "replace")


def parse(page, query, group):
    out = []
    chunks = page.split(CARD_SPLIT)[1:]
    for chunk in chunks[:PER_QUERY]:
        attrs = dict(ATTR.findall(chunk))
        if "sound-id" not in attrs:
            continue
        desc_m = DESC.search(chunk)
        desc = ""
        if desc_m:
            desc = html.unescape(re.sub(r"<[^>]+>", " ", desc_m.group(1)))
            desc = " ".join(desc.split())[:280]
        tags = []
        for t in TAG_TEXT.findall(chunk):
            t = html.unescape(t).strip()
            if t and t not in tags:
                tags.append(t)
        try:
            duration = round(float(attrs.get("duration", "0").replace(",", ".")), 2)
        except ValueError:
            duration = None
        out.append({
            "id": attrs.get("sound-id"),
            "title": html.unescape(attrs.get("title", "")),
            "author": attrs.get("username", ""),
            "url": f'https://freesound.org/people/{attrs.get("username", "")}/sounds/{attrs.get("sound-id", "")}/',
            "duration": duration,
            "downloads": int(attrs.get("num-downloads", "0") or 0),
            "sampleRate": attrs.get("samplerate"),
            "license": "CC0 1.0",
            "description": desc,
            "tags": tags[:8],
            "queries": [f"{group}:{query}"],
        })
    return out


def main():
    out_path = Path(sys.argv[sys.argv.index("--out") + 1]) if "--out" in sys.argv else Path("freesound_candidates.json")
    sounds = {}
    errors = []
    for group, queries in QUERIES.items():
        for q in queries:
            for sort in (None, "Downloads (most first)"):
                try:
                    page = fetch(q, sort)
                except Exception as e:  # noqa: BLE001
                    print(f"FAIL {q}: {e}", file=sys.stderr)
                    errors.append({"query": q, "error": str(e)})
                    continue
                got = parse(page, q, group)
                for s in got:
                    sid = s["id"]
                    if sid in sounds:
                        if s["queries"][0] not in sounds[sid]["queries"]:
                            sounds[sid]["queries"].append(s["queries"][0])
                    else:
                        sounds[sid] = s
                print(f"{group:14s} {q:32s} {'dl' if sort else 'rel'} -> {len(got)}")
                time.sleep(0.4)
    payload = {"generatedAt": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()), "count": len(sounds),
               "licenseFilter": LICENSE_FILTER, "errors": errors, "sounds": list(sounds.values())}
    out_path.write_text(json.dumps(payload, ensure_ascii=False, indent=1), encoding="utf-8")
    print(f"wrote {out_path} with {len(sounds)} unique sounds; errors={len(errors)}")


if __name__ == "__main__":
    main()
