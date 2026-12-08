#!/usr/bin/env python3
"""Lädt CC0-Modelle von Poly Haven als glTF samt Texturen nach <ziel>/<id>/.
Aufruf: python3 -I Tools/fetch_polyhaven_model.py <zielordner> <auflösung 1k|2k> <id> [<id> ...]"""
import json, os, re, sys, urllib.request

SAFE = re.compile(r"^[A-Za-z0-9_.\-]+$")

def get(url):
    req = urllib.request.Request(url, headers={"User-Agent": "asset-fetch/1.0"})
    with urllib.request.urlopen(req, timeout=180) as r:
        return r.read()

def main():
    dest, res, ids = sys.argv[1], sys.argv[2], sys.argv[3:]
    for asset in ids:
        out = os.path.join(dest, asset)
        marker = os.path.join(out, "fertig.txt")
        if os.path.exists(marker):
            print("vorhanden", asset); continue
        try:
            info = json.loads(get(f"https://api.polyhaven.com/files/{asset}"))
            entry = info["gltf"].get(res) or info["gltf"]["1k"]
            main_file = entry["gltf"]
        except Exception as e:
            print("FEHLER", asset, e); continue
        os.makedirs(os.path.join(out, "textures"), exist_ok=True)
        files = {os.path.basename(main_file["url"]): main_file["url"]}
        for rel, inc in main_file.get("include", {}).items():
            files[rel] = inc["url"]
        total = 0
        ok = True
        for rel, url in files.items():
            parts = rel.split("/")
            if len(parts) > 2 or any(not SAFE.match(p) for p in parts) or (len(parts) == 2 and parts[0] != "textures"):
                print("übersprungen (Pfad)", rel); continue
            # Deckkraft- und DX-Normalen brauchen wir nicht
            if "_nor_dx_" in rel:
                continue
            target = os.path.join(out, *parts)
            try:
                data = get(url)
            except Exception as e:
                print("FEHLER", asset, rel, e); ok = False; break
            with open(target, "wb") as f:
                f.write(data)
            total += len(data)
        if ok:
            with open(marker, "w") as f:
                f.write(os.path.basename(main_file["url"]))
            print("geladen", asset, total // 1024, "KB,", len(files), "Dateien")

if __name__ == "__main__":
    main()
