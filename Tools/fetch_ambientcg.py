#!/usr/bin/env python3
"""Lädt CC0-Materialien von ambientCG und entpackt sie nach <ziel>/<id>/.
Aufruf: python3 -I Tools/fetch_ambientcg.py <zielordner> <auflösung, z. B. 1K|2K> <id> [<id> ...]"""
import io, os, sys, urllib.request, zipfile

def get(url):
    req = urllib.request.Request(url, headers={"User-Agent": "asset-fetch/1.0"})
    with urllib.request.urlopen(req, timeout=180) as r:
        return r.read()

def main():
    dest, res, ids = sys.argv[1], sys.argv[2], sys.argv[3:]
    for asset in ids:
        out = os.path.join(dest, asset)
        if os.path.isdir(out) and any(n.lower().endswith((".jpg", ".png")) for n in os.listdir(out)):
            print("vorhanden", asset); continue
        try:
            data = get(f"https://ambientcg.com/get?file={asset}_{res}-JPG.zip")
        except Exception as e:
            print("FEHLER", asset, e); continue
        os.makedirs(out, exist_ok=True)
        n = 0
        with zipfile.ZipFile(io.BytesIO(data)) as z:
            for info in z.infolist():
                name = os.path.basename(info.filename)
                if not name or not name.lower().endswith((".jpg", ".png")):
                    continue
                with open(os.path.join(out, name), "wb") as f:
                    f.write(z.read(info))
                n += 1
        print("geladen", asset, len(data) // 1024, "KB,", n, "Dateien")

if __name__ == "__main__":
    main()
