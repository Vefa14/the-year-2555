using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.Minimap;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Wahrzeichen der Wüste und des Waldes: Frachterwrack, Solarfeld, begrabene Riesen, Glaswälder, Satelliten, Wasserfall.</summary>
    public static partial class LandmarkForge
    {
        /// <summary>Zylinder entlang +Z (für Rümpfe und Gondeln).</summary>
        static void Barrel(MeshBuilder mb, float r0, float r1, float length, int segments, bool caps = false)
        {
            mb.Push(); mb.Rotate(90f, 0, 0);
            mb.Cylinder(Vector3.zero, r0, r1, length, segments, caps, caps);
            mb.Pop();
        }

        // ------------------------------------------------------------------ Frachterwrack

        static void BuildFreighter(Transform parent)
        {
            Vector2 site = WorldMap.FreighterSite;
            float ground = WorldMap.Height(site.x, site.y);
            var root = Forge.Child(parent, "Frachterwrack", new Vector3(site.x, ground, site.y), Quaternion.Euler(0, 38f, 0));
            var hull = new MeshBuilder(); hull.color = new Color(0.14f, 1f, 0.8f, 0.3f);
            var inner = new MeshBuilder(); inner.color = new Color(0.1f, 0.8f, 0.9f, 0f);
            var rust = new MeshBuilder(); rust.color = new Color(0.2f, 1f, 0.9f, 0f);
            var warn = new MeshBuilder();
            var rng = new Rng(7100);
            const float R = 23f;

            // drei Rumpfstücke: Heck liegt flach, Mittelteil verdreht, Bug steckt im Sand
            (Vector3 pos, Vector3 euler, float len, float r1)[] parts =
            {
                (new Vector3(-6f, 5f, -150f), new Vector3(-2f, 4f, 9f), 84f, R),
                (new Vector3(10f, 3f, -48f), new Vector3(3f, -9f, -24f), 96f, R),
                (new Vector3(-4f, -2f, 74f), new Vector3(13f, 7f, 14f), 70f, R * 0.34f),
            };
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                hull.Push(); hull.Translate(p.pos); hull.Rotate(p.euler.x, p.euler.y, p.euler.z);
                Barrel(hull, R, p.r1, p.len, 22);
                // Außenhaut von innen sichtbar
                hull.Scale(new Vector3(-1f, 1f, 1f));       // gespiegelt: Flächen zeigen nach innen
                Barrel(hull, R - 0.6f, Mathf.Max(p.r1 - 0.6f, 1f), p.len, 22);
                hull.Pop();
                inner.Push(); inner.Translate(p.pos); inner.Rotate(p.euler.x, p.euler.y, p.euler.z);
                // Spanten und Decks
                for (float z = 2f; z < p.len - 1f; z += 9.5f)
                {
                    float rr = Mathf.Lerp(R, p.r1, z / p.len) - 0.3f;
                    inner.Push(); inner.Translate(0, 0, z);
                    for (int k = 0; k < 22; k++)
                    {
                        float a0 = k * Mathf.PI * 2f / 22f, a1 = (k + 1) * Mathf.PI * 2f / 22f;
                        Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0), d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                        inner.Quad(d0 * (rr - 2.2f), d0 * rr, d1 * rr, d1 * (rr - 2.2f));
                        inner.Quad(d1 * (rr - 2.2f) + Vector3.forward * 0.8f, d1 * rr + Vector3.forward * 0.8f, d0 * rr + Vector3.forward * 0.8f, d0 * (rr - 2.2f) + Vector3.forward * 0.8f);
                    }
                    inner.Pop();
                }
                if (i < 2)
                {
                    float w = R * 1.72f;
                    inner.Box(new Vector3(0, -R * 0.42f, p.len / 2f), new Vector3(w, 0.8f, p.len - 4f), 0.1f);
                    inner.Box(new Vector3(0, R * 0.22f, p.len * 0.4f), new Vector3(w * 1.08f, 0.6f, p.len * 0.6f), 0.1f);
                    for (int k = 0; k < 7; k++)
                    {
                        // geborstene Träger und hängende Leitungen an der Bruchkante
                        float a = rng.Range(0f, Mathf.PI * 2f), rr = rng.Range(6f, R - 3f);
                        Vector3 s = new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, i == 0 ? p.len : 0f);
                        rust.Push(); rust.Translate(p.pos); rust.Rotate(p.euler.x, p.euler.y, p.euler.z);
                        rust.Tube(new List<Vector3> { s, s + new Vector3(rng.Range(-2f, 2f), rng.Range(-5f, -1f), (i == 0 ? 1 : -1) * rng.Range(3f, 9f)), s + new Vector3(rng.Range(-3f, 3f), rng.Range(-11f, -5f), (i == 0 ? 1 : -1) * rng.Range(5f, 12f)) }, rng.Range(0.12f, 0.4f), 5, null, false);
                        rust.Pop();
                    }
                    warn.Seed(rng.Value);
                    warn.Push(); warn.Translate(p.pos); warn.Rotate(p.euler.x, p.euler.y, p.euler.z);
                    warn.Box(new Vector3(R * 0.5f, -R * 0.2f, p.len * 0.5f), new Vector3(0.4f, 0.8f, 2.4f));
                    warn.Box(new Vector3(-R * 0.5f, -R * 0.2f, p.len * 0.25f), new Vector3(0.4f, 0.8f, 2.4f));
                    warn.Pop();
                }
                inner.Pop();
            }
            // Triebwerksgondeln: zwei noch am Heck, zwei abgerissen
            (Vector3 pos, Vector3 euler)[] nac =
            {
                (new Vector3(-34f, 9f, -168f), new Vector3(-2f, 4f, 9f)), (new Vector3(24f, 14f, -166f), new Vector3(-2f, 4f, 9f)),
                (new Vector3(70f, 3f, -110f), new Vector3(4f, 58f, 30f)), (new Vector3(-66f, 1f, -40f), new Vector3(-8f, -100f, -12f)),
            };
            foreach (var n in nac)
            {
                rust.Push(); rust.Translate(n.pos); rust.Rotate(n.euler.x, n.euler.y, n.euler.z);
                Barrel(rust, 8.5f, 7f, 34f, 14);
                Barrel(rust, 6.6f, 5.4f, 34f, 14);
                rust.Translate(0, 0, -7f);
                Barrel(rust, 5.5f, 8.5f, 7f, 14);
                rust.Pop();
                inner.Push(); inner.Translate(n.pos); inner.Rotate(n.euler.x, n.euler.y, n.euler.z);
                inner.Push(); inner.Rotate(90f, 0, 0); inner.Cylinder(new Vector3(0, 4f, 0), 2.6f, 0.4f, 12f, 10); inner.Pop();
                for (int k = 0; k < 6; k++) { inner.Push(); inner.Rotate(0, 0, k * 60f); inner.Box(new Vector3(4.2f, 0, 8f), new Vector3(4f, 0.25f, 3f)); inner.Pop(); }
                inner.Pop();
            }
            // Leitwerk: abgeknickt
            hull.Push(); hull.Translate(-2f, 22f, -128f); hull.Rotate(-12f, 6f, 34f);
            hull.Box(new Vector3(0, 20f, 0), new Vector3(2.2f, 44f, 26f), 0.5f);
            hull.Box(new Vector3(0, 40f, -6f), new Vector3(26f, 1.6f, 12f), 0.4f);
            hull.Pop();
            // Fracht im Sand verstreut
            string[] cm = { "ContainerBlau", "ContainerRot", "ContainerGruen" };
            var boxes = new MeshBuilder[3];
            for (int i = 0; i < 3; i++) { boxes[i] = new MeshBuilder(); boxes[i].color = new Color(0.14f, 1f, 0.8f, 0.05f); }
            for (int i = 0; i < 34; i++)
            {
                Vector3 p = new Vector3(rng.Range(-90f, 110f), 0, rng.Range(-120f, 60f));
                if (Mathf.Abs(p.x) < 26f) p.x += Mathf.Sign(p.x + 0.01f) * 28f;
                Vector3 w = root.transform.TransformPoint(p);
                p.y = WorldMap.Height(w.x, w.z) - ground + rng.Range(-0.6f, 1.1f);
                var mb = boxes[rng.Range(0, 3)];
                mb.Seed(rng.Value);
                mb.Push(); mb.Translate(p); mb.Rotate(rng.Range(-22f, 22f), rng.Range(0f, 360f), rng.Range(-28f, 28f));
                mb.Box(Vector3.zero, new Vector3(2.5f, 2.6f, 12.2f), 0.06f);
                mb.Pop();
            }
            // Fracht im Rumpf: Stapel auf dem unteren Deck, zur Bruchkante hin durcheinandergeworfen; Geländer am Oberdeck
            var marks = new MeshBuilder();
            for (int i = 0; i < 2; i++)
            {
                var p = parts[i];
                var pq = Quaternion.Euler(p.euler.x, p.euler.y, p.euler.z);
                float deckY = -R * 0.42f + 0.4f;
                for (float z = 8f; z < p.len - 8f; z += 13.4f)
                    for (int col = -2; col <= 2; col++)
                    {
                        if (rng.Chance(0.3f)) continue;
                        float chaos = Mathf.Clamp01(1f - Mathf.Abs((i == 0 ? p.len - z : z)) / 30f);        // nahe der Bruchkante verrutscht
                        int stack = rng.Chance(0.4f - chaos * 0.3f) ? 2 : 1;
                        for (int st = 0; st < stack; st++)
                        {
                            var mb = boxes[rng.Range(0, 3)];
                            mb.Seed(rng.Value);
                            mb.Push(); mb.Translate(p.pos); mb.Rotate(pq);
                            mb.Translate(col * 3.1f + rng.Range(-0.3f, 0.3f) * (1f + chaos * 6f), deckY + 1.3f + st * 2.62f + chaos * rng.Range(0f, 0.8f), z + rng.Range(-0.4f, 0.4f) * (1f + chaos * 5f));
                            mb.Rotate(chaos * rng.Range(-18f, 18f), rng.Range(-2f, 2f) + chaos * rng.Range(-40f, 40f), chaos * rng.Range(-30f, 30f));
                            mb.Box(Vector3.zero, new Vector3(2.5f, 2.6f, 12.2f), 0.06f);
                            mb.Pop();
                        }
                    }
                // Geländer und Laufgang am Oberdeck
                inner.Push(); inner.Translate(p.pos); inner.Rotate(pq);
                float w2 = R * 1.72f * 1.08f * 0.5f, uy = R * 0.22f + 0.3f;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    inner.Box(new Vector3(sx * (w2 - 0.3f), uy + 1.1f, p.len * 0.4f), new Vector3(0.08f, 0.08f, p.len * 0.6f));
                    inner.Box(new Vector3(sx * (w2 - 0.3f), uy + 0.55f, p.len * 0.4f), new Vector3(0.05f, 0.05f, p.len * 0.6f));
                    for (float z = p.len * 0.1f; z < p.len * 0.7f; z += 3f) inner.Box(new Vector3(sx * (w2 - 0.3f), uy + 0.55f, z), new Vector3(0.07f, 1.1f, 0.07f));
                }
                // Rohrbündel unter der Decke
                for (int q = 0; q < 4; q++)
                    inner.Tube(new List<Vector3> { new Vector3(-6f + q * 4f, R * 0.74f - Mathf.Abs(q - 1.5f) * 1.2f, 3f), new Vector3(-6f + q * 4f, R * 0.74f - Mathf.Abs(q - 1.5f) * 1.2f, p.len - 3f) }, 0.5f, 8, null, true);
                inner.Pop();
                // Kennung außen am Rumpf
                Vector3 side = pq * Vector3.right;
                RobotParts.Decal(marks, p.pos + pq * new Vector3(R + 0.05f, 4f, p.len * 0.5f), side, pq * Vector3.up, 7f, i == 0 ? "LOS 88" : "WERK 5", new Color(0.1f, 0.1f, 0.11f));
            }
            if (marks.VertexCount > 0) EmitGlow(root.transform, "Frachter Kennung", marks, Forge.LoadMat("RoboSchrift"));
            Emit(root.transform, "Frachter Haut", hull, Forge.LoadMat("Frachterhaut"));
            Emit(root.transform, "Frachter Spanten", inner, Forge.LoadMat("StahlDunkel"));
            Emit(root.transform, "Frachter Rost", rust, Forge.LoadMat("Rost"));
            EmitGlow(root.transform, "Frachter Notlicht", warn, Forge.LoadMat("LichtWarnGelb"));
            for (int i = 0; i < 3; i++) Emit(root.transform, "Frachter " + cm[i], boxes[i], Forge.LoadMat(cm[i]));
            PointLight(root.transform, "Notlicht 0", parts[0].pos + new Vector3(0, -4f, 42f), new Color(1f, 0.6f, 0.1f), 80f, 44f);
            PointLight(root.transform, "Notlicht 1", parts[1].pos + new Vector3(0, -2f, 30f), new Color(1f, 0.6f, 0.1f), 80f, 44f);
            MapMarker.Add(root, MarkerKind.Landmark, true, false);
        }

        // ------------------------------------------------------------------ Begrabene Riesen

        static void GiantHead(MeshBuilder skin, MeshBuilder dark, MeshBuilder glow, Rng rng)
        {
            skin.Sphere(new Vector3(0, 6f, 0), new Vector3(15f, 17f, 16f), 20, 12);
            skin.Box(new Vector3(0, -5f, 6f), new Vector3(21f, 10f, 15f), 1.2f);                 // Kiefer
            for (int s = -1; s <= 1; s += 2)
            {
                skin.Cylinder(new Vector3(s * 15.2f, 2f, -2f), 4.4f, 3.8f, 6f, 12);               // Ohrmuscheln/Gelenke
                dark.Push(); dark.Translate(s * 15.6f, 5f, -2f); dark.Rotate(0, 0, s * -90f); dark.Cylinder(Vector3.zero, 2.4f, 2.4f, 1.2f, 10); dark.Pop();
            }
            dark.Box(new Vector3(0, 8f, 14.6f), new Vector3(21f, 5.4f, 5f), 0.6f);               // Visierschlitz
            glow.Sphere(new Vector3(5.4f, 8f, 15.2f), new Vector3(1.5f, 1.5f, 0.8f), 10, 8);     // ein Auge glimmt noch
            dark.Sphere(new Vector3(-5.4f, 8f, 15.2f), new Vector3(1.9f, 1.9f, 0.8f), 10, 8);
            for (int i = 0; i < 5; i++) dark.Box(new Vector3(-6f + i * 3f, -4.6f, 13.6f), new Vector3(1.6f, 4.2f, 0.6f), 0.1f);   // Kühlrippen als Mund
            dark.Cylinder(new Vector3(-6f, 21f, -4f), 0.5f, 0.2f, 14f, 6);
            dark.Cylinder(new Vector3(-9f, 19f, -2f), 0.35f, 0.15f, 8f, 6);
        }

        static void GiantHand(MeshBuilder skin, MeshBuilder dark, Rng rng)
        {
            // Unterarm ragt schräg aus dem Sand, die Hand greift nach oben
            skin.Push(); skin.Rotate(-16f, 0, 8f);
            skin.Box(new Vector3(0, 8f, 0), new Vector3(9f, 26f, 8f), 1.2f);
            dark.Push(); dark.Rotate(-16f, 0, 8f);
            dark.Cylinder(new Vector3(0, 20.5f, 0), 5.4f, 5.4f, 3f, 12);
            skin.Translate(0, 23.5f, 0); dark.Translate(0, 23.5f, 0);
            skin.Box(new Vector3(0, 6f, 0), new Vector3(13f, 12f, 5f), 0.8f);                    // Handfläche
            for (int f = 0; f < 4; f++)
            {
                float x = -4.8f + f * 3.2f, curl = rng.Range(8f, 38f) + (f == 3 ? 20f : 0f);
                skin.Push(); skin.Translate(x, 12f, 0);
                dark.Push(); dark.Translate(x, 12f, 0);
                for (int seg = 0; seg < 3; seg++)
                {
                    float len = seg == 0 ? 6f : (seg == 1 ? 4.6f : 3.6f);
                    skin.Rotate(curl, 0, 0); dark.Rotate(curl, 0, 0);
                    skin.Box(new Vector3(0, len / 2f, 0), new Vector3(2.6f, len - 0.5f, 2.6f), 0.4f);
                    Vector3 joint = Vector3.zero;
                    dark.Push(); dark.Rotate(0, 0, 90f); dark.Cylinder(new Vector3(0, -1.4f, 0), 1.2f, 1.2f, 2.8f, 8); dark.Pop();
                    skin.Translate(0, len, 0); dark.Translate(0, len, 0);
                }
                skin.Pop(); dark.Pop();
            }
            // Daumen
            skin.Push(); skin.Translate(7.4f, 4f, 0.5f); skin.Rotate(20f, 0, -52f);
            skin.Box(new Vector3(0, 3f, 0), new Vector3(2.8f, 6f, 2.8f), 0.4f);
            skin.Translate(0, 6f, 0); skin.Rotate(26f, 0, 12f);
            skin.Box(new Vector3(0, 2.2f, 0), new Vector3(2.5f, 4.4f, 2.5f), 0.4f);
            skin.Pop();
            skin.Pop(); dark.Pop();
        }

        static void GiantRibs(MeshBuilder skin, MeshBuilder dark, Rng rng)
        {
            var spine = new List<Vector3>();
            for (int i = 0; i <= 8; i++) spine.Add(new Vector3(Mathf.Sin(i * 0.4f) * 3f, 3f + Mathf.Sin(i * 0.5f) * 4f, -40f + i * 10f));
            dark.Tube(spine, 3.2f, 10, null, true);
            for (int i = 1; i < 8; i++)
            {
                Vector3 c = spine[i];
                float r = 15f - Mathf.Abs(i - 4) * 1.6f;
                bool broken = rng.Chance(0.3f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var arc = new List<Vector3>();
                    int n = broken && s > 0 ? 4 : 8;
                    for (int k = 0; k <= n; k++)
                    {
                        float a = k / 8f * Mathf.PI * 0.86f;
                        arc.Add(c + new Vector3(s * Mathf.Sin(a) * r, Mathf.Cos(a) * r * 0.9f - r * 0.2f, Mathf.Sin(a) * 2f));
                    }
                    skin.Tube(arc, 1.3f, 8, t => 1f - t * 0.45f, true);
                }
                skin.Sphere(c + Vector3.up * 2.4f, new Vector3(3.6f, 3f, 3.6f), 10, 6);
            }
            // Beckenschale
            skin.Sphere(spine[0] + new Vector3(0, -2f, -5f), new Vector3(14f, 7f, 9f), 14, 8);
        }

        static void BuildBuriedGiants(Transform parent)
        {
            var root = Forge.Child(parent, "Begrabene Riesen");
            var rng = new Rng(7300);
            var sites = new List<Vector2>();
            for (int tries = 0; tries < 8000 && sites.Count < 5; tries++)
            {
                Vector2 p = new Vector2(rng.Range(350f, WorldMap.Half - 150f), rng.Range(-WorldMap.Half + 150f, -350f));
                if (WorldMap.Regions(p.x, p.y).dunes < 0.75f) continue;
                if (WorldMap.Normal(p.x, p.y).y < 0.93f) continue;
                bool bad = Vector2.Distance(p, WorldMap.TitanSite) < 420f || Vector2.Distance(p, WorldMap.SolarFieldSite) < 320f || Vector2.Distance(p, WorldMap.FreighterSite) < 330f
                           || Vector2.Distance(p, WorldMap.AtlasSite) < 120f || WorldMap.DistanceToPolyline(p, WorldMap.CablePath, out _, out _) < 120f;
                foreach (var f in WorldMap.Factories) if (Vector2.Distance(p, f.pos) < 330f) bad = true;
                foreach (var s in sites) if (Vector2.Distance(s, p) < 380f) bad = true;
                if (!bad) sites.Add(p);
            }
            var skin = new MeshBuilder(); skin.color = new Color(0.2f, 1f, 0.9f, 0.1f);
            var dark = new MeshBuilder(); dark.color = new Color(0.16f, 0.9f, 0.8f, 0f);
            var glow = new MeshBuilder();
            for (int i = 0; i < sites.Count; i++)
            {
                Vector3 p = WorldMap.OnGround(sites[i]);
                Quaternion rot = Quaternion.Euler(0, rng.Range(0f, 360f), 0);
                int kind = i % 3;
                skin.Seed(rng.Value);
                skin.Push(); dark.Push(); glow.Push();
                if (kind == 0)
                {
                    Quaternion tilt = rot * Quaternion.Euler(rng.Range(-34f, -18f), 0, rng.Range(-22f, 22f));
                    skin.SetTRS(p + Vector3.down * 5f, tilt, Vector3.one); dark.SetTRS(p + Vector3.down * 5f, tilt, Vector3.one); glow.SetTRS(p + Vector3.down * 5f, tilt, Vector3.one);
                    GiantHead(skin, dark, glow, rng);
                    PointLight(root.transform, "Augenglut " + i, p + tilt * new Vector3(5.4f, 3f, 19f), new Color(1f, 0.5f, 0.12f), 60f, 30f);
                }
                else if (kind == 1)
                {
                    skin.SetTRS(p + Vector3.down * 7f, rot, Vector3.one); dark.SetTRS(p + Vector3.down * 7f, rot, Vector3.one);
                    GiantHand(skin, dark, rng);
                }
                else
                {
                    Quaternion tilt = rot * Quaternion.Euler(rng.Range(-6f, 6f), 0, rng.Range(-14f, 14f));
                    skin.SetTRS(p + Vector3.down * 4f, tilt, Vector3.one); dark.SetTRS(p + Vector3.down * 4f, tilt, Vector3.one);
                    GiantRibs(skin, dark, rng);
                }
                skin.Pop(); dark.Pop(); glow.Pop();
            }
            Emit(root.transform, "Riesen Haut", skin, Forge.LoadMat("Schrott"));
            Emit(root.transform, "Riesen Gelenke", dark, Forge.LoadMat("Rost"));
            if (glow.VertexCount > 0) EmitGlow(root.transform, "Riesen Auge", glow, Forge.LoadMat("Glut"));
            Forge.Log($"{sites.Count} begrabene Riesen");
        }

        // ------------------------------------------------------------------ Glaswälder

        /// <summary>
        /// Kristall aus vom Blitz verschmolzenem Sand: sechskantiger Schaft mit Bauch und Schulter, schräg angeschliffene Spitze.
        /// Im Inneren sitzt ein kleinerer, glimmender Kern (core), der dem durchscheinenden Glas Tiefe gibt.
        /// </summary>
        public static void GlassShard(MeshBuilder mb, Vector3 foot, Vector3 dir, float length, float width, Rng rng, MeshBuilder core = null)
        {
            Quaternion q = Quaternion.FromToRotation(Vector3.up, dir.normalized) * Quaternion.Euler(0, rng.Range(0f, 360f), 0);
            int sides = rng.Chance(0.7f) ? 6 : 5;
            float belly = length * rng.Range(0.18f, 0.32f), shoulder = length * rng.Range(0.72f, 0.86f);
            var jitter = new float[sides];
            for (int i = 0; i < sides; i++) jitter[i] = rng.Range(0.8f, 1.15f);
            Vector3 tip = new Vector3(rng.Range(-0.35f, 0.35f) * width, length, rng.Range(-0.35f, 0.35f) * width);
            void Build(MeshBuilder target, float radial, float lengthScale)
            {
                Vector3 P(int i, float y, float r)
                {
                    float a = (i % sides) * Mathf.PI * 2f / sides;
                    return foot + q * new Vector3(Mathf.Cos(a) * width * r * radial * jitter[i % sides], y * lengthScale, Mathf.Sin(a) * width * r * radial * jitter[i % sides]);
                }
                Vector3 top = foot + q * new Vector3(tip.x * radial, tip.y * lengthScale, tip.z * radial);
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a0 = P(i, -1.2f, 0.75f), b0 = P(i + 1, -1.2f, 0.75f);
                    Vector3 a1 = P(i, belly, 1f), b1 = P(i + 1, belly, 1f);
                    Vector3 a2 = P(i, shoulder, 0.82f), b2 = P(i + 1, shoulder, 0.82f);
                    target.Triangle(a0, a1, b1); target.Triangle(a0, b1, b0);
                    target.Triangle(a1, a2, b2); target.Triangle(a1, b2, b1);
                    target.Triangle(a2, top, b2);
                }
            }
            Build(mb, 1f, 1f);
            if (core != null) Build(core, 0.42f, 0.86f);
            // Nebenkristalle am Fuß
            if (length > 4f)
            {
                int n = rng.Range(1, 4);
                for (int k = 0; k < n; k++)
                {
                    float a = rng.Range(0f, Mathf.PI * 2f);
                    Vector3 off = q * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * width * rng.Range(0.9f, 1.6f);
                    Vector3 d2 = (dir.normalized + off.normalized * rng.Range(0.3f, 0.8f)).normalized;
                    GlassShard(mb, foot + off, d2, length * rng.Range(0.18f, 0.38f), width * rng.Range(0.3f, 0.5f), rng, core);
                }
            }
        }

        /// <summary>Einschlagstellen der Glaswälder (für Aufnahmen).</summary>
        public static readonly List<Vector2> GlassSites = new List<Vector2>();

        static void BuildGlassForests(Transform parent)
        {
            var root = Forge.Child(parent, "Glaswaelder");
            var rng = new Rng(7400);
            var green = new MeshBuilder(); var amber = new MeshBuilder();
            var greenCore = new MeshBuilder(); var amberCore = new MeshBuilder();
            var sites = new List<Vector2>();
            for (int tries = 0; tries < 6000 && sites.Count < 4; tries++)
            {
                Vector2 p = new Vector2(rng.Range(350f, WorldMap.Half - 150f), rng.Range(-WorldMap.Half + 150f, -350f));
                if (WorldMap.Regions(p.x, p.y).dunes < 0.8f) continue;
                bool bad = Vector2.Distance(p, WorldMap.TitanSite) < 380f || Vector2.Distance(p, WorldMap.SolarFieldSite) < 260f || Vector2.Distance(p, WorldMap.FreighterSite) < 300f;
                foreach (var f in WorldMap.Factories) if (Vector2.Distance(p, f.pos) < 260f) bad = true;
                foreach (var s in sites) if (Vector2.Distance(s, p) < 420f) bad = true;
                if (!bad) sites.Add(p);
            }
            GlassSites.Clear(); GlassSites.AddRange(sites);
            for (int i = 0; i < sites.Count; i++)
            {
                // Einschlagstelle: Splitter strahlen vom Mittelpunkt nach außen
                for (int k = 0; k < 70; k++)
                {
                    float a = rng.Range(0f, Mathf.PI * 2f), d = Mathf.Pow(rng.Value, 0.7f) * 46f;
                    Vector2 q = sites[i] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    Vector3 foot = WorldMap.OnGround(q, -0.3f);
                    float size = Mathf.Lerp(15f, 2.5f, d / 46f) * rng.Range(0.5f, 1.2f);
                    Vector3 dir = Vector3.up + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rng.Range(0.1f, 0.9f);
                    bool isGreen = rng.Chance(0.68f);
                    GlassShard(isGreen ? green : amber, foot, dir, size, size * rng.Range(0.1f, 0.2f), rng, isGreen ? greenCore : amberCore);
                }
                PointLight(root.transform, "Glasglimmen " + i, WorldMap.OnGround(sites[i], 3f), new Color(0.5f, 1f, 0.6f), 30f, 40f);
            }
            EmitGlow(root.transform, "Glas Kern Gruen", greenCore, Forge.LoadMat("GlaskernGruen"));
            EmitGlow(root.transform, "Glas Kern Bernstein", amberCore, Forge.LoadMat("GlaskernBernstein"));
            Emit(root.transform, "Glas Gruen", green, Forge.LoadMat("Sandglas"));
            Emit(root.transform, "Glas Bernstein", amber, Forge.LoadMat("SandglasBernstein"));
            Forge.Log($"{sites.Count} Glaswälder");
        }

        // ------------------------------------------------------------------ Satelliten und Wasserfall im Wald

        static void Satellite(MeshBuilder body, MeshBuilder cells, MeshBuilder white, Rng rng)
        {
            body.Box(Vector3.zero, new Vector3(2.8f, 2.8f, 4.6f), 0.2f);
            body.Cylinder(new Vector3(0, 0, 0), 0.5f, 0.9f, 0.1f, 8);
            body.Push(); body.Rotate(90f, 0, 0); body.Cylinder(new Vector3(0, -3.3f, 0), 0.9f, 0.5f, 1f, 10); body.Pop();
            for (int s = -1; s <= 1; s += 2)
            {
                float bend = rng.Range(-34f, 34f);
                body.Push(); body.Translate(s * 1.4f, 0, 0); body.Rotate(0, 0, bend);
                body.Box(new Vector3(s * 1.2f, 0, 0), new Vector3(2.4f, 0.14f, 0.14f));
                cells.Push(); cells.Translate(s * 1.4f, 0, 0); cells.Rotate(0, 0, bend);
                for (int k = 0; k < 3; k++)
                {
                    if (rng.Chance(0.2f)) continue;
                    cells.Box(new Vector3(s * (3.4f + k * 3.1f), 0, 0), new Vector3(3f, 0.08f, 2.8f), 0.02f);
                    body.Box(new Vector3(s * (3.4f + k * 3.1f), -0.08f, 0), new Vector3(3.06f, 0.06f, 0.2f));
                }
                body.Pop(); cells.Pop();
            }
            white.Push(); white.Translate(0, 1.4f, 1.2f); white.Rotate(-34f, 0, 0);
            white.Lathe(new List<Vector2> { new Vector2(0.1f, 0), new Vector2(0.9f, 0.14f), new Vector2(1.5f, 0.42f), new Vector2(1.8f, 0.7f) }, 14, true);
            white.Lathe(new List<Vector2> { new Vector2(1.8f, 0.7f), new Vector2(1.5f, 0.36f), new Vector2(0.9f, 0.08f), new Vector2(0.1f, -0.05f) }, 14, true);
            white.Pop();
            body.Cylinder(new Vector3(0.8f, 1.4f, -1.4f), 0.04f, 0.02f, 3.4f, 5);
        }

        static void BuildWoodLandmarks(Transform parent)
        {
            var root = Forge.Child(parent, "Wald");
            var rng = new Rng(7500);
            var body = new MeshBuilder(); body.color = new Color(0.16f, 1f, 0.7f, 0.5f);
            var cells = new MeshBuilder(); cells.color = new Color(0.3f, 1f, 0.5f, 0.3f);
            var white = new MeshBuilder(); white.color = new Color(0.16f, 1f, 0.7f, 0.5f);
            var warn = new MeshBuilder();
            string[] giants = { "Riesenbaum A", "Riesenbaum B" };
            var spots = new List<Vector2>();
            for (int tries = 0; tries < 5000 && spots.Count < 5; tries++)
            {
                Vector2 p = WorldMap.WoodCenter + new Vector2(rng.Range(-620f, 620f), rng.Range(-560f, 560f));
                if (!WorldMap.InWorld(p.x, p.y, 120f) || WorldMap.Regions(p.x, p.y).whisperwood < 0.8f) continue;
                if (WorldMap.Normal(p.x, p.y).y < 0.94f || WorldMap.Height(p.x, p.y) < 3f) continue;
                if (Vector2.Distance(p, WorldMap.ClearingSite) < 90f) continue;
                bool bad = false;
                foreach (var s in spots) if (Vector2.Distance(s, p) < 260f) bad = true;
                if (!bad) spots.Add(p);
            }
            for (int i = 0; i < spots.Count; i++)
            {
                Vector3 p = WorldMap.OnGround(spots[i]);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VegetationForge.Folder}/{giants[i % 2]}.prefab");
                if (prefab == null) continue;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                tree.transform.position = p;
                tree.transform.rotation = Quaternion.Euler(0, rng.Range(0f, 360f), 0);
                tree.transform.localScale = Vector3.one * rng.Range(1.1f, 1.3f);
                // der Satellit hängt in der Astgabel
                Vector3 sat = p + new Vector3(rng.Range(-4f, 4f), rng.Range(31f, 38f), rng.Range(-4f, 4f));
                Quaternion q = Quaternion.Euler(rng.Range(-50f, 50f), rng.Range(0f, 360f), rng.Range(-60f, 60f));
                body.SetTRS(sat, q, Vector3.one * 1.5f); cells.SetTRS(sat, q, Vector3.one * 1.5f); white.SetTRS(sat, q, Vector3.one * 1.5f);
                body.Seed(rng.Value);
                Satellite(body, cells, white, rng);
                warn.SetTRS(sat, q, Vector3.one * 1.5f);
                warn.Seed(rng.Value);
                warn.Sphere(new Vector3(0, -1.6f, 2f), Vector3.one * 0.22f, 8, 6);
                // gerissene Halteseile hängen herab
                body.matrix = Matrix4x4.identity;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 a = sat + new Vector3(rng.Range(-3f, 3f), 0, rng.Range(-3f, 3f));
                    body.Tube(new List<Vector3> { a, a + new Vector3(rng.Range(-2f, 2f), -rng.Range(9f, 22f), rng.Range(-2f, 2f)) }, 0.05f, 4, null, false);
                }
                PointLight(root.transform, "Satellitenlicht " + i, sat + Vector3.down * 3f, new Color(1f, 0.2f, 0.1f), 14f, 26f);
            }
            body.matrix = Matrix4x4.identity; cells.matrix = Matrix4x4.identity; white.matrix = Matrix4x4.identity; warn.matrix = Matrix4x4.identity;

            // Lichtung: Felsen mit Wasserfall und Becken; daneben ein abgestürzter Satellit
            Vector3 c = WorldMap.OnGround(WorldMap.ClearingSite + new Vector2(46f, 34f));
            var rock = new MeshBuilder(); rock.color = new Color(0.4f, 1f, 0.6f, 0.6f);
            var water = new MeshBuilder(); var fall = new MeshBuilder();
            // Felsstock aus gescannten Blöcken: hinten hoch aufgetürmt, zum Becken hin abfallend
            {
                var cliffs = PropForge.LoadAll("Felswand");
                var boulders = PropForge.LoadAll("Moosfels");
                var stones = PropForge.LoadAll("Moosstein");
                var holder = Forge.Child(root.transform, "Lichtung Felsen").transform;
                void Place(List<GameObject> list, Vector3 pos, float size, float yaw, float tiltX = 0f)
                {
                    if (list == null || list.Count == 0) return;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(list[rng.Range(0, list.Count)], holder);
                    go.transform.position = pos;
                    go.transform.rotation = Quaternion.Euler(tiltX, yaw, rng.Range(-8f, 8f));
                    var bounds = new Bounds(pos, Vector3.zero);
                    foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(r.bounds);
                    float cur = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                    if (cur > 0.01f) go.transform.localScale = Vector3.one * (size / cur);
                }
                for (int k = 0; k < 9; k++)
                {
                    float t = k / 8f;
                    float x = Mathf.Lerp(-11f, 11f, t) + rng.Range(-1.5f, 1.5f);
                    float back = -7f - Mathf.Sin(t * Mathf.PI) * 5f;
                    float h = 7f + Mathf.Sin(t * Mathf.PI) * 9f;
                    Place(cliffs, c + new Vector3(x, h * 0.3f - 1.5f, back), h * 1.25f, rng.Range(-25f, 25f) + 180f);
                    if (k % 2 == 0) Place(boulders, c + new Vector3(x * 0.8f, h * 0.75f, back + 1.5f), h * 0.7f, rng.Range(0f, 360f));
                }
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI * 2f / 16f;
                    if (Mathf.Sin(a) < -0.5f) continue;
                    Place(k % 3 == 0 ? boulders : stones, c + new Vector3(Mathf.Cos(a) * 10.4f, -0.3f, 4f + Mathf.Sin(a) * 8.6f), rng.Range(2.2f, 4.4f), rng.Range(0f, 360f));
                }
                // tragender Kern hinter den Blöcken, damit kein Durchblick bleibt
                rock.Sphere(c + new Vector3(0, 5f, -11f), new Vector3(10f, 9f, 5f), 12, 8);
            }
            water.Disc(c + new Vector3(0, 0.55f, 4f), 9.6f, 20, true);
            // Fallstrahl: drei schmale Fäden über zwei Stufen
            for (int fz = -1; fz <= 1; fz++)
            {
                float fx = fz * 1.5f + rng.Range(-0.3f, 0.3f), fw = fz == 0 ? 0.9f : 0.5f, fd = fz * 0.25f;
                fall.Quad(c + new Vector3(fx - fw, 13.2f, -5.6f + fd), c + new Vector3(fx + fw, 13.2f, -5.6f + fd), c + new Vector3(fx + fw * 1.2f, 6.2f, -3.4f + fd), c + new Vector3(fx - fw * 1.2f, 6.2f, -3.4f + fd),
                    Vector3.forward, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 7.2f), new Vector2(0, 7.2f));
                fall.Quad(c + new Vector3(fx - fw * 1.2f, 6.2f, -3.4f + fd), c + new Vector3(fx + fw * 1.2f, 6.2f, -3.4f + fd), c + new Vector3(fx + fw * 1.5f, 0.6f, -1.2f + fd), c + new Vector3(fx - fw * 1.5f, 0.6f, -1.2f + fd),
                    Vector3.forward, new Vector2(0, 7.2f), new Vector2(1, 7.2f), new Vector2(1, 13f), new Vector2(0, 13f));
            }
            Vector3 crash = WorldMap.OnGround(WorldMap.ClearingSite + new Vector2(-38f, -22f), 1.2f);
            Quaternion cq = Quaternion.Euler(24f, 70f, -38f);
            body.SetTRS(crash, cq, Vector3.one * 1.7f); cells.SetTRS(crash, cq, Vector3.one * 1.7f); white.SetTRS(crash, cq, Vector3.one * 1.7f);
            Satellite(body, cells, white, rng);
            body.matrix = Matrix4x4.identity;

            Emit(root.transform, "Satelliten Koerper", body, Forge.LoadMat("Schrott"));
            Emit(root.transform, "Satelliten Zellen", cells, Forge.LoadMat("Solarzelle"), false);
            Emit(root.transform, "Satelliten Schuesseln", white, Forge.LoadMat("LackWeiss"), false);
            EmitGlow(root.transform, "Satelliten Licht", warn, Forge.LoadMat("LichtWarnRot"));
            Emit(root.transform, "Lichtung Fels", rock, Forge.LoadMat("FelsWald"));
            var wgo = EmitGlow(root.transform, "Lichtung Becken", water, Forge.LoadMat("WasserTrueb"));
            wgo.layer = LayerMask.NameToLayer("Wasser");
            EmitGlow(root.transform, "Lichtung Wasserfall", fall, Forge.LoadMat("Wasserfall"));
            var mist = GameLibrary.Prefab("Gischt");
            if (mist != null)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(mist, root.transform);
                m.transform.position = c + new Vector3(0, 0.9f, -0.4f);
                m.transform.localScale = Vector3.one * 0.5f;
            }
            Forge.Log($"{spots.Count} Satelliten in Riesenbäumen");
        }

        static void BuildDunesAndWood(Transform parent)
        {
            BuildFreighter(parent);
            BuildSolarField(parent);
            BuildBuriedGiants(parent);
            BuildGlassForests(parent);
            BuildWoodLandmarks(parent);
        }
    }
}
