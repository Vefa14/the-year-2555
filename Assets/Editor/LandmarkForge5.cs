using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.Minimap;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Wahrzeichen der Küste und des Hochlands: Leuchtturm, versunkene Türme, Containerschiffe, Funkstation.</summary>
    public static partial class LandmarkForge
    {
        static Light PointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var l = Forge.Child(parent, name, pos).AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>Fassadenquader mit Meter-UV (UV2 = Saat, Höhe), wie ihn der Fassaden-Shader erwartet.</summary>
        static void FacadeBox(MeshBuilder mb, float w, float d, float h, float seed, float y0 = 0f)
        {
            mb.extra = new Vector2(seed, h);
            float hw = w / 2, hd = d / 2;
            Vector3[] c = { new Vector3(-hw, y0, -hd), new Vector3(hw, y0, -hd), new Vector3(hw, y0, hd), new Vector3(-hw, y0, hd) };
            float u = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = c[i], b = c[(i + 1) % 4];
                float len = Vector3.Distance(a, b);
                Vector3 n = Vector3.Cross(Vector3.up, (b - a).normalized);
                mb.Quad(a, a + Vector3.up * h, b + Vector3.up * h, b, -n, new Vector2(u, 0), new Vector2(u, h), new Vector2(u + len, h), new Vector2(u + len, 0));
                u += len;
            }
        }

        // ------------------------------------------------------------------ Versunkene Türme

        static void BuildSunkenTowers(Transform parent)
        {
            var root = Forge.Child(parent, "Versunkene Tuerme");
            var rng = new Rng(8801);
            var spots = new List<Vector2>();
            // Punkte im flachen Wasser vor der Küste suchen
            for (int tries = 0; tries < 4000 && spots.Count < 16; tries++)
            {
                Vector2 p = new Vector2(rng.Range(-WorldMap.Half + 60f, -900f), rng.Range(-700f, 1300f));
                var reg = WorldMap.Regions(p.x, p.y);
                if (reg.coast < 0.5f) continue;
                float h = WorldMap.Height(p.x, p.y);
                if (h > -5f || h < -46f) continue;
                if (Vector2.Distance(p, WorldMap.LighthouseSite) < 130f) continue;
                bool close = false;
                foreach (var s in spots) if (Vector2.Distance(s, p) < 110f) close = true;
                if (!close) spots.Add(p);
            }
            string[] facades = { "FassadeGlas", "FassadeDunkel", "FassadeHell", "FassadeWarm" };
            var builders = new MeshBuilder[facades.Length];
            for (int i = 0; i < builders.Length; i++) { builders[i] = new MeshBuilder(); builders[i].color = new Color(0.3f, 1f, 0.5f, 0.5f); }
            var roof = new MeshBuilder(); roof.color = new Color(0.4f, 1f, 0.8f, 0.6f);
            var holo = new MeshBuilder();
            var algae = new MeshBuilder(); algae.color = new Color(0.3f, 0.8f, 0.9f, 1f);
            var steel = new MeshBuilder(); steel.color = new Color(0.5f, 1f, 0.8f, 0.1f);
            var vines = new MeshBuilder();
            foreach (var p in spots)
            {
                float seabed = WorldMap.Height(p.x, p.y);
                float w = rng.Range(24f, 40f), d = rng.Range(22f, 36f), h = rng.Range(70f, 150f);
                Quaternion tilt = Quaternion.Euler(rng.Range(-17f, 17f), rng.Range(0f, 360f), rng.Range(-17f, 17f));
                int f = rng.Range(0, facades.Length);
                SunkenTower(builders[f], roof, algae, steel, vines, new Vector3(p.x, seabed - 6f, p.y), tilt, w, d, h, ref rng);
                if (rng.Chance(0.45f))
                {
                    // Reklame, die noch flackert
                    float hw = rng.Range(8f, 14f), hh = hw * 1.5f, y = Mathf.Max(h * 0.55f, -seabed + 22f);
                    holo.Seed(rng.Value);
                    holo.Push(); holo.Translate(new Vector3(p.x, seabed - 6f, p.y)); holo.Rotate(tilt);
                    holo.Quad(new Vector3(-hw / 2f, y, d / 2f + 1.2f), new Vector3(-hw / 2f, y + hh, d / 2f + 1.2f), new Vector3(hw / 2f, y + hh, d / 2f + 1.2f), new Vector3(hw / 2f, y, d / 2f + 1.2f));
                    holo.Pop();
                }
            }
            for (int i = 0; i < builders.Length; i++)
                if (builders[i].VertexCount > 0) Emit(root.transform, "Versunken " + facades[i], builders[i], Forge.LoadMat(facades[i]));
            Emit(root.transform, "Versunken Daecher", roof, Forge.LoadMat("Dach"));
            Emit(root.transform, "Versunken Algen", algae, Forge.LoadMat("Algenbewuchs"), false);
            Emit(root.transform, "Versunken Stahl", steel, Forge.LoadMat("Rost"), false);
            if (vines.VertexCount > 0) EmitGlow(root.transform, "Versunken Ranken", vines, Forge.LoadMat("Ranke"));
            if (holo.VertexCount > 0) EmitGlow(root.transform, "Versunken Reklame", holo, Forge.LoadMat("HoloReklameWarm"));
            Forge.Log($"{spots.Count} versunkene Türme");
        }

        // ------------------------------------------------------------------ Containerschiffe

        /// <summary>Schiffsrumpf entlang +Z, Kiel bei y = 0, Länge L, Breite B, Höhe D.</summary>
        static void Hull(MeshBuilder mb, float L, float B, float D)
        {
            const int stations = 14, ring = 8;
            var pts = new Vector3[stations + 1, ring + 1];
            for (int s = 0; s <= stations; s++)
            {
                float t = (float)s / stations;
                float z = (t - 0.5f) * L;
                // Bug läuft spitz zu, Heck bleibt breit
                float taper = t > 0.74f ? Mathf.Sqrt(Mathf.Clamp01((1f - t) / 0.26f)) : (t < 0.08f ? Mathf.Lerp(0.8f, 1f, t / 0.08f) : 1f);
                float rise = t > 0.8f ? (t - 0.8f) / 0.2f * D * 0.16f : 0f;
                for (int r = 0; r <= ring; r++)
                {
                    float u = (float)r / ring;                 // 0 = Deckkante backbord, 0.5 = Kiel, 1 = Deckkante steuerbord
                    float a = Mathf.Lerp(-1f, 1f, u);
                    float x = Mathf.Sign(a) * Mathf.Pow(Mathf.Abs(a), 0.45f) * B * 0.5f * Mathf.Max(taper, 0.03f);
                    float y = (1f - Mathf.Pow(1f - Mathf.Abs(a), 2.2f)) * D + rise * Mathf.Abs(a);
                    pts[s, r] = new Vector3(x, y, z);
                }
            }
            for (int s = 0; s < stations; s++)
            for (int r = 0; r < ring; r++)
                mb.Quad(pts[s, r], pts[s + 1, r], pts[s + 1, r + 1], pts[s, r + 1]);
            // Heckspiegel und Deck
            for (int r = 0; r < ring; r++) mb.Triangle(new Vector3(0, D * 0.6f, -L / 2f), pts[0, r], pts[0, r + 1]);
            for (int s = 0; s < stations; s++) mb.Quad(pts[s, 0], pts[s, ring], pts[s + 1, ring], pts[s + 1, 0]);
        }

        static void BuildShip(Transform parent, int index, Vector2 site, float yaw, float roll, float pitch, Rng rng)
        {
            float ground = Mathf.Max(WorldMap.Height(site.x, site.y), -3f);
            const float L = 196f, B = 30f, D = 19f;
            var root = Forge.Child(parent, "Containerschiff " + index, new Vector3(site.x, ground - 5.5f, site.y), Quaternion.Euler(pitch, yaw, roll));
            var hull = new MeshBuilder(); hull.color = new Color(0.14f, 1f, 0.8f, 0.2f);
            Hull(hull, L, B, D);
            var white = new MeshBuilder(); white.color = new Color(0.16f, 1f, 0.8f, 0.2f);
            var dark = new MeshBuilder(); dark.color = new Color(0.14f, 1f, 0.8f, 0f);
            var lit = new MeshBuilder();
            // Aufbau am Heck
            Vector3 br = new Vector3(0, D, -L * 0.36f);
            white.Box(br + new Vector3(0, 7f, 0), new Vector3(B * 0.82f, 14f, 15f), 0.4f);
            white.Box(br + new Vector3(0, 16.5f, 1f), new Vector3(B * 1.05f, 5f, 11f), 0.4f);
            dark.Box(br + new Vector3(0, 17.2f, 6.6f), new Vector3(B * 0.98f, 1.6f, 0.3f));
            dark.Cylinder(br + new Vector3(0, 19f, -3f), 2.2f, 1.8f, 9f, 10);
            dark.Cylinder(br + new Vector3(4f, 19f, 2f), 0.15f, 0.1f, 11f, 5);
            for (int i = 0; i < 4; i++) lit.Box(br + new Vector3(-9f + i * 6f, 9f + (i % 2) * 3f, 7.56f), new Vector3(1.4f, 1f, 0.1f));
            // Kräne und Lukenränder
            for (int i = 0; i < 3; i++)
            {
                float z = -L * 0.2f + i * L * 0.24f;
                dark.Cylinder(new Vector3(B * 0.44f, D, z), 0.7f, 0.5f, 16f, 8);
                dark.Push(); dark.Translate(B * 0.44f, D + 15f, z); dark.Rotate(0, 0, 52f + i * 9f);
                dark.Box(new Vector3(-9f, 0, 0), new Vector3(18f, 0.6f, 0.6f), 0.1f);
                dark.Pop();
            }
            Emit(root.transform, $"Schiff{index} Rumpf", hull, Forge.LoadMat("Schiffsrumpf"));
            Emit(root.transform, $"Schiff{index} Aufbau", white, Forge.LoadMat("LackWeiss"));
            Emit(root.transform, $"Schiff{index} Stahl", dark, Forge.LoadMat("StahlDunkel"), false);
            EmitGlow(root.transform, $"Schiff{index} Licht", lit, Forge.LoadMat("LichtWarm"));

            // Containerstapel an Deck, einige über Bord gegangen
            string[] cm = { "ContainerBlau", "ContainerRot", "ContainerGruen" };
            var boxes = new MeshBuilder[3];
            for (int i = 0; i < 3; i++) { boxes[i] = new MeshBuilder(); boxes[i].color = new Color(0.14f, 1f, 0.7f, 0.1f); }
            var holo = new MeshBuilder();
            const float cl = 12.2f, cw = 2.5f, ch = 2.6f;
            for (int bay = 0; bay < 10; bay++)
            {
                float z = -L * 0.26f + bay * (cl + 1.1f);
                if (z > L * 0.36f) break;
                float width = z > L * 0.26f ? 0.6f : 1f;
                int rows = Mathf.FloorToInt(B * 0.86f * width / (cw + 0.12f));
                int maxTier = rng.Range(2, 6);
                for (int r = 0; r < rows; r++)
                {
                    int tiers = Mathf.Clamp(maxTier + rng.Range(-2, 1), 0, 6);
                    for (int t = 0; t < tiers; t++)
                    {
                        var mb = boxes[rng.Range(0, 3)];
                        mb.Seed(rng.Value);
                        mb.Box(new Vector3((r - (rows - 1) / 2f) * (cw + 0.12f), D + ch / 2f + t * ch, z), new Vector3(cw, ch, cl), 0.06f);
                    }
                }
                if (bay % 3 == 1 && maxTier >= 3)
                {
                    // Reklame, die noch über dem Stapel flackert
                    float hh = 7f, hw = 10f, y = D + maxTier * ch + 1.5f;
                    holo.Seed(rng.Value);
                    holo.Quad(new Vector3(B * 0.45f, y, z - hw / 2f), new Vector3(B * 0.45f, y + hh, z - hw / 2f), new Vector3(B * 0.45f, y + hh, z + hw / 2f), new Vector3(B * 0.45f, y, z + hw / 2f));
                    holo.Quad(new Vector3(B * 0.45f, y, z + hw / 2f), new Vector3(B * 0.45f, y + hh, z + hw / 2f), new Vector3(B * 0.45f, y + hh, z - hw / 2f), new Vector3(B * 0.45f, y, z - hw / 2f));
                }
            }
            // heruntergefallene Container im Sand (Lage in Schiffskoordinaten, vom Hang abgerutscht)
            for (int i = 0; i < 14; i++)
            {
                var mb = boxes[rng.Range(0, 3)];
                mb.Seed(rng.Value);
                float side = roll > 0 ? -1f : 1f;
                mb.Push();
                mb.Translate(side * (B * 0.5f + rng.Range(4f, 40f)), rng.Range(4.2f, 6.4f), rng.Range(-L * 0.3f, L * 0.4f));
                mb.Rotate(rng.Range(-14f, 14f) - pitch, rng.Range(0f, 360f), rng.Range(-20f, 20f) - roll);
                mb.Box(Vector3.zero, new Vector3(cw, ch, cl), 0.06f);
                mb.Pop();
            }
            for (int i = 0; i < 3; i++) if (boxes[i].VertexCount > 0) Emit(root.transform, $"Schiff{index} {cm[i]}", boxes[i], Forge.LoadMat(cm[i]));
            if (holo.VertexCount > 0) EmitGlow(root.transform, $"Schiff{index} Reklame", holo, Forge.LoadMat(index % 2 == 0 ? "HoloReklame" : "HoloReklameWarm"));
            PointLight(root.transform, "Brueckenlicht", br + new Vector3(0, 10f, 12f), new Color(1f, 0.8f, 0.5f), 60f, 26f);
        }

        static void BuildShips(Transform parent)
        {
            var root = Forge.Child(parent, "Schiffe");
            var rng = new Rng(8840);
            // Strandpunkte: knapp über dem Wasser, flach
            var sites = new List<Vector2>();
            for (int tries = 0; tries < 6000 && sites.Count < 3; tries++)
            {
                Vector2 p = new Vector2(rng.Range(-WorldMap.Half + 200f, -1000f), rng.Range(-900f, 1500f));
                if (WorldMap.Regions(p.x, p.y).coast < 0.6f) continue;
                float h = WorldMap.Height(p.x, p.y);
                if (h < 0.4f || h > 3.2f) continue;
                if (Vector2.Distance(p, WorldMap.LighthouseSite) < 260f) continue;
                bool close = false;
                foreach (var s in sites) if (Vector2.Distance(s, p) < 420f) close = true;
                if (!close) sites.Add(p);
            }
            for (int i = 0; i < sites.Count; i++)
            {
                // Bug zeigt landeinwärts: Richtung des Geländeanstiegs
                Vector2 p = sites[i];
                Vector2 grad = new Vector2(WorldMap.Height(p.x + 30f, p.y) - WorldMap.Height(p.x - 30f, p.y), WorldMap.Height(p.x, p.y + 30f) - WorldMap.Height(p.x, p.y - 30f));
                float yaw = Mathf.Atan2(grad.x, grad.y) * Mathf.Rad2Deg + rng.Range(-25f, 25f);
                BuildShip(root.transform, i, p - grad.normalized * 30f, yaw, rng.Range(6f, 13f) * (i % 2 == 0 ? 1f : -1f), rng.Range(-3.5f, -1.5f), rng);
            }
            Forge.Log($"{sites.Count} Containerschiffe gestrandet");
        }

        // ------------------------------------------------------------------ Funkstation

        static void BuildRadioStation(Transform parent)
        {
            Vector2 site = WorldMap.RadioSite;
            float ground = WorldMap.Height(site.x, site.y);
            var root = Forge.Child(parent, "Funkstation", new Vector3(site.x, ground, site.y));
            var steel = new MeshBuilder(); steel.color = new Color(0.16f, 1f, 0.6f, 0.1f);
            var white = new MeshBuilder(); white.color = new Color(0.16f, 1f, 0.7f, 0.25f);
            var concrete = new MeshBuilder(); concrete.color = new Color(0.3f, 1f, 0.6f, 0.4f);
            var warn = new MeshBuilder(); var lit = new MeshBuilder();
            const float H = 118f;
            // Gittermast: vier Eckstiele, die sich nach oben verjüngen, mit Diagonalen
            int segs = 14;
            for (int i = 0; i < segs; i++)
            {
                float y0 = i * H / segs, y1 = (i + 1) * H / segs;
                float r0 = Mathf.Lerp(7.5f, 1.3f, Mathf.Pow((float)i / segs, 0.8f)), r1 = Mathf.Lerp(7.5f, 1.3f, Mathf.Pow((float)(i + 1) / segs, 0.8f));
                for (int c = 0; c < 4; c++)
                {
                    float a = c * Mathf.PI / 2f + Mathf.PI / 4f, a2 = a + Mathf.PI / 2f;
                    Vector3 p0 = new Vector3(Mathf.Cos(a) * r0, y0, Mathf.Sin(a) * r0), p1 = new Vector3(Mathf.Cos(a) * r1, y1, Mathf.Sin(a) * r1);
                    Vector3 q0 = new Vector3(Mathf.Cos(a2) * r0, y0, Mathf.Sin(a2) * r0), q1 = new Vector3(Mathf.Cos(a2) * r1, y1, Mathf.Sin(a2) * r1);
                    steel.Tube(new List<Vector3> { p0, p1 }, 0.22f, 5, null, false);
                    steel.Tube(new List<Vector3> { p0, q1 }, 0.09f, 4, null, false);
                    steel.Tube(new List<Vector3> { p1, q1 }, 0.09f, 4, null, false);
                }
                if (i % 4 == 3) { warn.Seed(i * 0.1f); warn.Sphere(new Vector3(r1 + 0.3f, y1, 0), Vector3.one * 0.5f, 8, 6); }
            }
            steel.Cylinder(new Vector3(0, H, 0), 0.3f, 0.06f, 16f, 6);
            warn.Seed(0.7f); warn.Sphere(new Vector3(0, H + 16.3f, 0), Vector3.one * 0.6f, 8, 6);
            // Parabolschüsseln
            float[] dishY = { 44f, 66f, 82f, 96f };
            float[] dishA = { 20f, 150f, 250f, 330f };
            float[] dishR = { 5.5f, 3.6f, 4.4f, 2.8f };
            for (int i = 0; i < dishY.Length; i++)
            {
                float mr = Mathf.Lerp(7.5f, 1.3f, Mathf.Pow(dishY[i] / H, 0.8f));
                white.Push(); white.Translate(0, dishY[i], 0); white.Rotate(0, dishA[i], 0); white.Translate(0, 0, mr + 1.4f); white.Rotate(72f + i * 4f, 0, 0);
                float r = dishR[i];
                white.Lathe(new List<Vector2> { new Vector2(0.2f, 0), new Vector2(r * 0.5f, r * 0.08f), new Vector2(r * 0.85f, r * 0.24f), new Vector2(r, r * 0.34f) }, 18, true);
                white.Lathe(new List<Vector2> { new Vector2(r, r * 0.34f), new Vector2(r * 0.85f, r * 0.2f), new Vector2(r * 0.5f, r * 0.04f), new Vector2(0.2f, -0.06f) }, 18, true);
                white.Pop();
                steel.Push(); steel.Translate(0, dishY[i], 0); steel.Rotate(0, dishA[i], 0); steel.Translate(0, 0, mr + 1.4f); steel.Rotate(72f + i * 4f, 0, 0);
                steel.Cylinder(Vector3.zero, 0.08f, 0.05f, r * 0.75f, 5);
                steel.Sphere(new Vector3(0, r * 0.75f, 0), Vector3.one * 0.25f, 6, 5);
                steel.Cylinder(new Vector3(0, -1.6f, 0), 0.3f, 0.3f, 1.6f, 6);
                steel.Pop();
            }
            // Abspannseile
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f + 0.5f;
                Vector2 anchor2 = site + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 74f;
                Vector3 anchor = new Vector3(Mathf.Cos(a) * 74f, WorldMap.Height(anchor2.x, anchor2.y) - ground, Mathf.Sin(a) * 74f);
                foreach (float hy in new[] { 62f, 104f })
                    steel.Tube(new List<Vector3> { anchor + Vector3.up * 0.5f, new Vector3(Mathf.Cos(a) * 2f, hy, Mathf.Sin(a) * 2f) }, 0.06f, 4, null, false);
                concrete.Box(anchor + Vector3.up * 0.4f, new Vector3(3f, 1.6f, 3f), 0.15f);
            }
            // Fundament, Sendehaus, Aggregat
            concrete.Box(new Vector3(0, 0.1f, 0), new Vector3(20f, 1.2f, 20f), 0.3f);
            concrete.Box(new Vector3(17f, 2.6f, -9f), new Vector3(11f, 5.2f, 8f), 0.25f);
            concrete.Box(new Vector3(17f, 5.5f, -9f), new Vector3(12f, 0.6f, 9f), 0.15f);
            steel.Box(new Vector3(17f, 6.6f, -11f), new Vector3(3f, 1.6f, 2f), 0.1f);
            steel.Box(new Vector3(11.4f, 1.6f, -8f), new Vector3(0.3f, 3f, 1.6f));
            lit.Box(new Vector3(17f, 3.2f, -4.94f), new Vector3(2.2f, 1.1f, 0.1f));
            lit.Box(new Vector3(13.6f, 3.2f, -4.94f), new Vector3(1f, 1.1f, 0.1f));
            white.Box(new Vector3(-12f, 1.5f, 12f), new Vector3(6f, 2.6f, 2.5f), 0.08f);
            steel.Tube(new List<Vector3> { new Vector3(11.5f, 4.5f, -9f), new Vector3(6f, 6f, -5f), new Vector3(2f, 9f, -1.5f) }, 0.14f, 6, null, false);
            // umgestürzter Zaun
            for (int i = 0; i < 18; i++)
            {
                float a = i * Mathf.PI * 2f / 18f;
                Vector2 f2 = site + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 30f;
                Vector3 fp = new Vector3(Mathf.Cos(a) * 30f, WorldMap.Height(f2.x, f2.y) - ground, Mathf.Sin(a) * 30f);
                steel.Push(); steel.Translate(fp); steel.Rotate((i * 37 % 5 == 0) ? 64f : (i * 13 % 7) * 2f, a * Mathf.Rad2Deg, 0);
                steel.Cylinder(Vector3.zero, 0.07f, 0.07f, 2.6f, 5);
                steel.Pop();
            }
            Emit(root.transform, "Funkstation Stahl", steel, Forge.LoadMat("Rost"), false);
            Emit(root.transform, "Funkstation Schuesseln", white, Forge.LoadMat("LackWeiss"), false);
            Emit(root.transform, "Funkstation Beton", concrete, Forge.LoadMat("Beton"));
            EmitGlow(root.transform, "Funkstation Warnlicht", warn, Forge.LoadMat("LichtWarnRot"));
            EmitGlow(root.transform, "Funkstation Fenster", lit, Forge.LoadMat("LichtWarm"));
            var mast = root.AddComponent<CapsuleCollider>();
            mast.direction = 1; mast.radius = 3.2f; mast.height = H; mast.center = new Vector3(0, H / 2f, 0);
            root.layer = LayerMask.NameToLayer("Welt");
            PointLight(root.transform, "Fensterschein", new Vector3(17f, 3f, -3f), new Color(1f, 0.75f, 0.45f), 26f, 14f);
            PointLight(root.transform, "Spitzenlicht", new Vector3(0, H + 16f, 0), new Color(1f, 0.15f, 0.06f), 120f, 40f);
            MapMarker.Add(root, MarkerKind.Landmark, true, false);
        }

        static void BuildCoastAndHighlands(Transform parent)
        {
            Forge.Mat("Lichtkegel", "Y2555/Particle", m =>
            {
                m.SetTexture("_MainTex", Forge.LoadTex("PartikelWeich"));
                m.SetColor("_Color", new Color(1f, 0.94f, 0.72f, 0.22f));
                m.SetFloat("_Intensity", 1.4f);
                m.SetFloat("_Lit", 0f);
                m.SetFloat("_Soft", 0.6f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                m.renderQueue = 3100;
            });
            Forge.Mat("Laternenglas", "Y2555/Glass", m => { m.SetColor("_Color", new Color(0.7f, 0.85f, 0.9f, 0.12f)); m.SetColor("_Inner", new Color(1f, 0.9f, 0.6f) * 0.6f); m.SetFloat("_Facet", 0.02f); m.SetFloat("_Fresnel", 1.2f); });
            BuildLighthouse(parent);
            BuildSunkenTowers(parent);
            BuildShips(parent);
            BuildRadioStation(parent);
        }
    }
}
