#!/usr/bin/env python3
"""Lädt CC0-Texturen von Poly Haven (Diffuse + Normal, JPG) in den Art-Ordner.
Aufruf: python3 -I Tools/fetch_polyhaven.py <zielordner> <auflösung> <id> [<id> ...]"""
import json, os, sys, urllib.request

def get(url):
    req = urllib.request.Request(url, headers={"User-Agent": "asset-fetch/1.0"})
    with urllib.request.urlopen(req, timeout=60) as r:
        return r.read()

def main():
    dest, res, ids = sys.argv[1], sys.argv[2], sys.argv[3:]
    os.makedirs(dest, exist_ok=True)
    for asset in ids:
        info = json.loads(get(f"https://api.polyhaven.com/files/{asset}"))
        for key, suffix in (("Diffuse", "diff"), ("nor_gl", "nor"), ("arm", "arm"), ("Displacement", "disp")):
            if key not in info:
                continue
            entry = info[key].get(res) or info[key].get("2k") or info[key].get("1k")
            url = entry["jpg"]["url"]
            out = os.path.join(dest, f"{asset}_{suffix}.jpg")
            if os.path.exists(out) and os.path.getsize(out) > 10000:
                print("vorhanden", out); continue
            data = get(url)
            with open(out, "wb") as f:
                f.write(data)
            print("geladen", out, len(data) // 1024, "KB")

if __name__ == "__main__":
    main()
