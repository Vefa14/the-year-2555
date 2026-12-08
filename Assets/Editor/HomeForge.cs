using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.Home;
using Y2555.Minimap;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Das Zuhause des Spielers im Flüsterwald: ovale Lichtung, eingefasst vom Spiegelring; im Westen die Hütte mit Terrasse,
    /// im Osten der Landeplatz der Drohne, dazwischen Steg, Wasserbecken, Feuerschale, Beete und schwebende Gartenlichter.
    /// Koordinaten: x entlang der langen Achse der Lichtung, z quer dazu, y = 0 ist die Wiese.
    /// </summary>
    public static partial class LandmarkForge
    {
        public const float HomeMirrorHeight = 13f;
        public const int HomeMirrorCount = 40;
        /// <summary>Landeplatz der Drohne im Koordinatensystem des Zuhauses.</summary>
        public static readonly Vector3 HomePadLocal = new Vector3(20f, 0.36f, 0f);
        public static readonly Vector3 HomeHouseLocal = new Vector3(-19f, HFloor, 0f);

        /// <summary>Punkte gleichen Abstands auf dem Oval des Spiegelrings samt Außenrichtung.</summary>
        static void RingPoints(int count, out Vector3[] points, out Vector3[] normals, out float spacing)
        {
            const int Fine = 4000;
            float a = WorldMap.HomeRingA, b = WorldMap.HomeRingB;
            var arc = new float[Fine + 1];
            Vector3 prev = new Vector3(a, 0, 0);
            for (int i = 1; i <= Fine; i++)
            {
                float t = i / (float)Fine * Mathf.PI * 2f;
                Vector3 p = new Vector3(a * Mathf.Cos(t), 0, b * Mathf.Sin(t));
                arc[i] = arc[i - 1] + Vector3.Distance(p, prev);
                prev = p;
            }
            float total = arc[Fine];
            spacing = total / count;
            points = new Vector3[count]; normals = new Vector3[count];
            int k = 0;
            for (int n = 0; n < count; n++)
            {
                float want = (n + 0.5f) * spacing;
                while (k < Fine && arc[k + 1] < want) k++;
                float t = (k + Mathf.InverseLerp(arc[k], arc[k + 1], want)) / Fine * Mathf.PI * 2f;
                points[n] = new Vector3(a * Mathf.Cos(t), 0, b * Mathf.Sin(t));
                normals[n] = new Vector3(Mathf.Cos(t) / a, 0, Mathf.Sin(t) / b).normalized;
            }
        }

        static void BuildHomeRing(Transform home)
        {
            var ringGo = Forge.Child(home, "Spiegelring");
            RingPoints(HomeMirrorCount, out var pts, out var nrm, out float spacing);
            float w = spacing + 0.05f, H = HomeMirrorHeight;

            // eine Scheibe als Vorlage: Spiegelfläche außen, schmaler Rahmen dahinter, innen hauchdünnes Tarnglas
            var mirror = new MeshBuilder();
            mirror.Quad(new Vector3(w * 0.5f, 0, 0), new Vector3(w * 0.5f, H, 0), new Vector3(-w * 0.5f, H, 0), new Vector3(-w * 0.5f, 0, 0));
            var frame = new MeshBuilder();
            frame.color = new Color(0.1f, 1f, 0.3f, 0f);
            for (int s = -1; s <= 1; s += 2) frame.Box(new Vector3(s * (w * 0.5f - 0.02f), H * 0.5f, -0.035f), new Vector3(0.03f, H, 0.05f));
            frame.Box(new Vector3(0, H - 0.02f, -0.035f), new Vector3(w, 0.04f, 0.05f));
            frame.Box(new Vector3(0, -0.18f, -0.035f), new Vector3(w, 0.36f, 0.07f));
            var inner = new MeshBuilder();
            inner.Quad(new Vector3(-w * 0.5f, 0, -0.065f), new Vector3(-w * 0.5f, H, -0.065f), new Vector3(w * 0.5f, H, -0.065f), new Vector3(w * 0.5f, 0, -0.065f));
            var mirrorMesh = Forge.SaveMesh(mirror.ToMesh("Spiegelscheibe"), "Assets/Game/Art/Meshes/Welt", "Spiegelscheibe");
            var frameMesh = Forge.SaveMesh(frame.ToMesh("Spiegelrahmen"), "Assets/Game/Art/Meshes/Welt", "Spiegelrahmen");
            var mirrorMat = Forge.LoadMat("Spiegel");
            int layer = LayerMask.NameToLayer("Welt");

            var panels = new List<MirrorRing.Panel>();
            var track = new MeshBuilder(); track.color = new Color(0.15f, 1f, 0.5f, 0f);
            var trackLight = new MeshBuilder();
            const int Groups = 8;
            for (int i = 0; i < HomeMirrorCount; i++)
            {
                var slab = Forge.Child(ringGo.transform, "Scheibe " + i, pts[i], Quaternion.LookRotation(nrm[i], Vector3.up));
                slab.layer = layer;
                var mgo = Forge.Child(slab.transform, "Spiegel");
                var mr = Forge.Render(mgo, mirrorMesh, mirrorMat);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mgo.layer = layer;
                var fgo = Forge.Child(slab.transform, "Rahmen");
                Forge.Render(fgo, frameMesh, Forge.LoadMat("HeimStahl")).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                fgo.layer = layer;
                var col = slab.AddComponent<BoxCollider>();
                col.center = new Vector3(0, H * 0.5f, -0.03f); col.size = new Vector3(w, H, 0.22f);
                panels.Add(new MirrorRing.Panel { slab = slab.transform, mirror = mr, wall = col, anchor = i * Groups / HomeMirrorCount });

                // Schiene im Boden: zwei Stahlwangen mit Gummilippe, nach innen ein flaches Gartenlicht
                Quaternion q = Quaternion.LookRotation(nrm[i], Vector3.up);
                track.Push(); track.Translate(pts[i]); track.Rotate(q);
                foreach (float z in new[] { -0.17f, 0.11f })
                {
                    track.Box(new Vector3(0, 0.02f, z), new Vector3(w, 0.16f, 0.1f), 0.02f);
                    track.Box(new Vector3(0, 0.09f, z + (z < 0 ? 0.04f : -0.04f)), new Vector3(w, 0.02f, 0.04f));
                }
                track.Box(new Vector3(w * 0.5f, 0.03f, -0.03f), new Vector3(0.1f, 0.2f, 0.42f), 0.02f);
                track.Pop();
                trackLight.Push(); trackLight.Translate(pts[i]); trackLight.Rotate(q);
                trackLight.Box(new Vector3(0, 0.105f, -0.19f), new Vector3(0.5f, 0.012f, 0.03f));
                trackLight.Pop();
            }
            Emit(ringGo.transform, "Spiegelring Schiene", track, Forge.LoadMat("HeimStahl"));
            EmitGlow(ringGo.transform, "Spiegelring Bodenlicht", trackLight, Forge.LoadMat("HeimLichtSanft"));

            // Aufnahmepunkte der Spiegelbilder: je Gruppe von fünf Scheiben einer, knapp vor dem Ring
            var anchors = new List<Transform>();
            int per = HomeMirrorCount / Groups;
            for (int g = 0; g < Groups; g++)
            {
                int mid = g * per + per / 2;
                Vector3 p = pts[mid] + nrm[mid] * 2.8f + Vector3.up * 5.2f;
                anchors.Add(Forge.Child(ringGo.transform, "Spiegelbild " + g, p).transform);
            }
            var ring = ringGo.AddComponent<MirrorRing>();
            ring.panels = panels.ToArray();
            ring.anchors = anchors.ToArray();
            ring.mirrorMaterial = mirrorMat;
            ring.height = H;
            ring.width = w;
        }

        static Mesh floatBody, floatCore;

        /// <summary>Schwebendes Gartenlicht: kleine Laterne ohne Mast, die sanft auf und ab treibt.</summary>
        static void FloatLight(Transform parent, Vector3 pos, bool lit, int index)
        {
            var go = Forge.Child(parent, "Schwebelicht " + index, pos);
            var body = new MeshBuilder(); body.color = new Color(0.1f, 1f, 0.2f, 0f);
            body.Lathe(new List<Vector2> { new Vector2(0.02f, -0.11f), new Vector2(0.075f, -0.07f), new Vector2(0.085f, -0.05f) }, 12, true);
            body.Lathe(new List<Vector2> { new Vector2(0.085f, 0.05f), new Vector2(0.075f, 0.07f), new Vector2(0.02f, 0.12f), new Vector2(0.008f, 0.19f) }, 12, true);
            for (int q = 0; q < 4; q++) { float a = q * Mathf.PI * 0.5f; body.Tube(new List<Vector3> { new Vector3(Mathf.Cos(a) * 0.082f, -0.05f, Mathf.Sin(a) * 0.082f), new Vector3(Mathf.Cos(a) * 0.082f, 0.05f, Mathf.Sin(a) * 0.082f) }, 0.006f, 4, null, false); }
            var glow = new MeshBuilder();
            glow.Sphere(Vector3.zero, new Vector3(0.062f, 0.048f, 0.062f), 10, 8);
            if (floatBody == null)
            {
                floatBody = Forge.SaveMesh(body.ToMesh("Schwebelicht_Korpus"), "Assets/Game/Art/Meshes/Welt", "Schwebelicht_Korpus");
                floatCore = Forge.SaveMesh(glow.ToMesh("Schwebelicht_Kern"), "Assets/Game/Art/Meshes/Welt", "Schwebelicht_Kern");
            }
            Forge.Render(Forge.Child(go.transform, "Korpus"), floatBody, Forge.LoadMat("HeimBronze")).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Forge.Render(Forge.Child(go.transform, "Kern"), floatCore, Forge.LoadMat("HeimLicht")).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var hv = go.AddComponent<Hover>(); hv.amplitude = 0.09f; hv.period = 3.4f + (index % 4) * 0.5f; hv.sway = 0.03f;
            if (lit) { var l = PointLight(go.transform, "Schein", Vector3.zero, new Color(1f, 0.74f, 0.46f), 1.1f, 6.5f); l.shadows = LightShadows.None; }
        }

        public static void BuildHome(Transform parent)
        {
            Vector2 site = WorldMap.HomeSite;
            var root = Forge.Child(parent, "Zuhause", new Vector3(site.x, WorldMap.HomeGround, site.y), Quaternion.Euler(0, -WorldMap.HomeAxisDeg, 0));
            var home = root.transform;
            var props = Forge.Child(home, "Garten Dinge").transform;
            var lights = Forge.Child(home, "Garten Lichter").transform;
            var rng = new Rng(2500);
            floatBody = null; floatCore = null;

            BuildHomeRing(home);
            // die Front der Hütte schaut nach Osten zum Landeplatz
            BuildHomeHouse(home, HomeHouseLocal, 90f);

            var hp = new HomeParts();
            // ---------------------------------------------------------------- Steg von der Terrasse zum Landeplatz
            {
                float x0 = HomeHouseLocal.x + 8.35f, x1 = HomePadLocal.x - 7.0f;
                float len = x1 - x0, mid = (x0 + x1) * 0.5f;
                hp["HeimDeck"].Box(new Vector3(mid, 0.27f, 0), new Vector3(len, 0.07f, 2.3f), 0.015f);
                for (float x = x0 + 0.15f; x < x1; x += 0.24f) hp["HeimStahl"].Box(new Vector3(x, 0.307f, 0), new Vector3(0.012f, 0.01f, 2.28f));
                for (int s = -1; s <= 1; s += 2)
                {
                    hp["HeimStahl"].Box(new Vector3(mid, 0.13f, s * 0.95f), new Vector3(len, 0.22f, 0.1f));
                    hp["HeimLichtSanft"].Box(new Vector3(mid, 0.215f, s * 1.13f), new Vector3(len - 0.4f, 0.014f, 0.02f));
                }
                for (float x = x0 + 0.6f; x < x1; x += 2.4f) hp["HeimStahl"].Box(new Vector3(x, 0.06f, 0), new Vector3(0.14f, 0.3f, 2.0f));
            }

            // ---------------------------------------------------------------- Landeplatz der Drohne
            {
                Vector3 pc = new Vector3(HomePadLocal.x, 0, HomePadLocal.z);
                hp.Push(pc);
                hp["BetonDunkel"].Lathe(new List<Vector2> { new Vector2(7.5f, -0.6f), new Vector2(7.35f, 0.24f), new Vector2(7.1f, 0.36f), new Vector2(0f, 0.36f) }, 48, false);
                hp["HeimStahl"].Lathe(new List<Vector2> { new Vector2(7.36f, 0.22f), new Vector2(7.36f, 0.3f), new Vector2(7.12f, 0.385f), new Vector2(6.9f, 0.385f), new Vector2(6.9f, 0.36f) }, 48, false);
                // Markierung: zwei Lichtringe, Kreuz, Anflugkeile
                foreach (float r in new[] { 6.2f, 2.6f })
                    hp["HeimHolo"].Lathe(new List<Vector2> { new Vector2(r + 0.05f, 0.362f), new Vector2(r + 0.05f, 0.372f), new Vector2(r - 0.05f, 0.372f), new Vector2(r - 0.05f, 0.362f) }, 48, false);
                for (int q = 0; q < 4; q++)
                {
                    hp["HeimHolo"].Push(); hp["HeimHolo"].Rotate(0, q * 90f + 45f, 0);
                    hp["HeimHolo"].Box(new Vector3(0, 0.366f, 4.4f), new Vector3(0.1f, 0.012f, 3.0f));
                    hp["HeimHolo"].Pop();
                    hp["LackGelb"].Push(); hp["LackGelb"].Rotate(0, q * 90f, 0);
                    for (int c = 0; c < 3; c++)
                        for (int s = -1; s <= 1; s += 2)
                        { hp["LackGelb"].Push(); hp["LackGelb"].Translate(s * 0.34f, 0.364f, 3.4f + c * 0.7f); hp["LackGelb"].Rotate(0, s * 38f, 0); hp["LackGelb"].Box(Vector3.zero, new Vector3(0.9f, 0.008f, 0.16f)); hp["LackGelb"].Pop(); }
                    hp["LackGelb"].Pop();
                }
                // Randfeuer und Bodenplatten-Fugen
                for (int q = 0; q < 16; q++)
                {
                    float a = (q + 0.5f) * Mathf.PI / 8f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    hp["HeimStahl"].Cylinder(d * 6.9f + Vector3.up * 0.36f, 0.11f, 0.09f, 0.05f, 10);
                    hp[q % 2 == 0 ? "HeimHolo" : "HeimLicht"].Cylinder(d * 6.9f + Vector3.up * 0.41f, 0.06f, 0.05f, 0.02f, 8);
                    hp["HeimStahl"].Push(); hp["HeimStahl"].Rotate(0, -a * Mathf.Rad2Deg, 0); hp["HeimStahl"].Box(new Vector3(4.6f, 0.362f, 0), new Vector3(4.0f, 0.006f, 0.03f)); hp["HeimStahl"].Pop();
                }
                // Rampe zum Steg
                hp["HeimStahl"].Push(); hp["HeimStahl"].Translate(-7.25f, 0.3f, 0); hp["HeimStahl"].Rotate(0, 0, 9f); hp["HeimStahl"].Box(Vector3.zero, new Vector3(0.9f, 0.05f, 2.3f), 0.01f); hp["HeimStahl"].Pop();
                // Ladesäule mit Schwenkarm, Leitung und Zustandsring
                Vector3 ps = new Vector3(2.0f, 0, -8.6f);
                hp["BetonDunkel"].Box(ps + Vector3.up * 0.1f, new Vector3(1.3f, 0.4f, 1.3f), 0.06f);
                hp["HeimStahl"].Cylinder(ps + Vector3.up * 0.3f, 0.22f, 0.16f, 2.7f, 14);
                hp["HeimBronze"].Cylinder(ps + Vector3.up * 2.95f, 0.24f, 0.24f, 0.2f, 14);
                RobotParts.Torus(hp["HeimHolo"], ps + Vector3.up * 2.6f, Vector3.up, 0.2f, 0.02f, 20, 0);
                hp["HeimStahl"].Tube(new List<Vector3> { ps + Vector3.up * 3.05f, ps + new Vector3(-0.4f, 3.3f, 1.3f), ps + new Vector3(-0.8f, 3.1f, 2.9f) }, 0.07f, 8, null, true);
                hp["Kabel"].Tube(new List<Vector3> { ps + new Vector3(-0.8f, 3.05f, 2.9f), ps + new Vector3(-0.9f, 1.6f, 3.4f), ps + new Vector3(-1.1f, 0.7f, 4.4f), ps + new Vector3(-1.4f, 0.42f, 5.6f) }, 0.045f, 8, null, false);
                hp["HeimBronze"].Cylinder(ps + new Vector3(-1.4f, 0.37f, 5.6f), 0.09f, 0.07f, 0.12f, 10);
                hp["HeimStahl"].Box(ps + new Vector3(0, 1.3f, 0.2f), new Vector3(0.34f, 0.5f, 0.12f), 0.03f);
                hp["HeimBildschirm"].Box(ps + new Vector3(0, 1.36f, 0.262f), new Vector3(0.24f, 0.26f, 0.004f));
                // Werkzeugschrank und Brennstoffzellen am Platzrand
                Vector3 tc = new Vector3(-2.6f, 0, -8.4f);
                hp["HeimStahl"].Box(tc + Vector3.up * 0.75f, new Vector3(1.8f, 1.5f, 0.7f), 0.04f);
                for (int q = 0; q < 4; q++) { hp["HeimBronze"].Box(tc + new Vector3(0, 0.28f + q * 0.33f, 0.355f), new Vector3(1.66f, 0.29f, 0.012f), 0.006f); hp["HeimStahl"].Box(tc + new Vector3(0, 0.36f + q * 0.33f, 0.372f), new Vector3(0.4f, 0.025f, 0.03f), 0.008f); }
                for (int q = 0; q < 3; q++)
                {
                    Vector3 fc = new Vector3(4.6f + q * 0.62f, 0, -8.3f + q * 0.25f);
                    hp["HeimBronze"].Cylinder(fc, 0.22f, 0.22f, 0.95f, 14);
                    hp["HeimStahl"].Cylinder(fc + Vector3.up * 0.95f, 0.16f, 0.1f, 0.1f, 12);
                    RobotParts.Torus(hp["HeimHolo"], fc + Vector3.up * 0.72f, Vector3.up, 0.225f, 0.012f, 16, 0);
                }
                hp.Pop();
                PointLight(lights, "Platzlicht", pc + new Vector3(2.0f, 3.2f, -8.6f) + Vector3.forward * 1.2f, new Color(0.6f, 0.9f, 1f), 2.2f, 13f);
            }

            // ---------------------------------------------------------------- Wasserbecken
            {
                Vector3 wc = new Vector3(-1.5f, 0, -13.2f);
                hp.Push(wc);
                var ringPts = new List<Vector2>();
                for (int k = 0; k < 28; k++) { float a = k / 28f * Mathf.PI * 2f; float r = 1f + Mathf.Sin(a * 2f + 0.6f) * 0.12f + Mathf.Sin(a * 3f) * 0.06f; ringPts.Add(new Vector2(Mathf.Cos(a) * 4.4f * r, Mathf.Sin(a) * 3.1f * r)); }
                hp["BetonDunkel"].Prism(ringPts, -0.4f, 0.1f, true, false);
                var water = new List<Vector2>();
                foreach (var p in ringPts) water.Add(p * 0.9f);
                hp["See"].Fan(water, 0.16f, true);
                hp.Pop();
                for (int k = 0; k < 20; k++)
                {
                    float a = k / 20f * Mathf.PI * 2f + rng.Range(-0.1f, 0.1f);
                    float r = 1f + Mathf.Sin(a * 2f + 0.6f) * 0.12f + Mathf.Sin(a * 3f) * 0.06f;
                    Vector3 p = wc + new Vector3(Mathf.Cos(a) * 4.5f * r, -0.05f, Mathf.Sin(a) * 3.2f * r);
                    PropAt(props, "Moosstein", p, rng.Range(0f, 360f), ref rng, rng.Range(0.35f, 0.7f), rng.Range(-8f, 8f), rng.Range(-8f, 8f));
                }
                // Schilf am Rand und zwei treibende Lichter
                for (int k = 0; k < 26; k++)
                {
                    float a = rng.Range(2.2f, 5.0f);
                    Vector3 b = wc + new Vector3(Mathf.Cos(a) * rng.Range(3.2f, 3.9f), 0.14f, Mathf.Sin(a) * rng.Range(2.2f, 2.8f));
                    Vector3 lean = new Vector3(rng.Range(-0.2f, 0.2f), 1f, rng.Range(-0.2f, 0.2f)).normalized;
                    float len = rng.Range(0.8f, 1.5f);
                    CritterSmall.Feather(hp["Zimmerpflanze"], b, b + lean * len, 0.05f, Vector3.Cross(lean, Vector3.right).normalized, 0.25f, 0.1f, 3);
                }
                FloatLight(home, wc + new Vector3(1.2f, 0.42f, 0.5f), true, 20);
                FloatLight(home, wc + new Vector3(-1.6f, 0.36f, -0.6f), false, 21);
            }

            // ---------------------------------------------------------------- Feuerschale mit Steinbank
            {
                Vector3 fc = new Vector3(4.5f, 0, 12.5f);
                hp.Push(fc);
                hp["BetonDunkel"].Cylinder(new Vector3(0, -0.05f, 0), 3.3f, 3.3f, 0.09f, 36);
                hp["HeimBronze"].Lathe(new List<Vector2> { new Vector2(0.16f, 0.04f), new Vector2(0.22f, 0.3f), new Vector2(0.62f, 0.46f), new Vector2(0.7f, 0.56f), new Vector2(0.62f, 0.56f), new Vector2(0.2f, 0.42f) }, 20, false);
                hp["HeimStahl"].Cylinder(new Vector3(0, 0.04f, 0), 0.34f, 0.3f, 0.03f, 16);
                for (int q = 0; q < 7; q++)
                {
                    float a = q * 0.9f;
                    hp["HolzGrau"].Push(); hp["HolzGrau"].Translate(Mathf.Cos(a) * 0.16f, 0.5f, Mathf.Sin(a) * 0.16f); hp["HolzGrau"].Rotate(60f, a * Mathf.Rad2Deg, 0); hp["HolzGrau"].Cylinder(new Vector3(0, -0.25f, 0), 0.05f, 0.04f, 0.5f, 7); hp["HolzGrau"].Pop();
                    hp["HeimFeuer"].Tube(new List<Vector3> { new Vector3(Mathf.Cos(a) * 0.14f, 0.52f, Mathf.Sin(a) * 0.14f), new Vector3(Mathf.Cos(a) * 0.08f, 0.75f + (q % 3) * 0.08f, Mathf.Sin(a) * 0.08f), new Vector3(0, 1.0f + (q % 2) * 0.15f, 0) }, 0.07f, 5, t => 1f - t * 0.93f, false);
                }
                hp["HeimFeuer"].Sphere(new Vector3(0, 0.52f, 0), new Vector3(0.26f, 0.08f, 0.26f), 10, 6);
                // Steinbank im Dreiviertelkreis mit Holzauflage und Kissen
                for (int k = 0; k < 9; k++)
                {
                    float a = Mathf.Lerp(40f, 320f, k / 8f) * Mathf.Deg2Rad;
                    hp.Push(new Vector3(Mathf.Cos(a) * 2.4f, 0, Mathf.Sin(a) * 2.4f), 90f - a * Mathf.Rad2Deg);
                    hp["BetonDunkel"].Box(new Vector3(0, 0.2f, 0), new Vector3(1.62f, 0.4f, 0.6f), 0.04f);
                    hp["HeimDeck"].Box(new Vector3(0, 0.425f, 0), new Vector3(1.6f, 0.05f, 0.62f), 0.012f);
                    if (k % 3 == 1) Cushion(hp[k == 4 ? "HeimWolleSenf" : "HeimWolleGruen"], new Vector3(0.2f, 0.5f, 0), new Vector3(0.5f, 0.12f, 0.46f), 12f);
                    hp.Pop();
                }
                hp.Pop();
                var fl = PointLight(lights, "Feuerschale", fc + Vector3.up * 0.9f, new Color(1f, 0.55f, 0.22f), 3.2f, 11f);
                fl.gameObject.AddComponent<LightFlicker>();
            }

            // ---------------------------------------------------------------- Beete und Wasserturm für den Garten
            {
                for (int q = 0; q < 3; q++)
                {
                    Vector3 bc = new Vector3(-9.5f + q * 3.4f, 0, 14.5f - Mathf.Abs(q - 1) * 0.9f);
                    hp.Push(bc, -8f + q * 8f);
                    foreach (float z in new[] { -0.62f, 0.62f }) hp["HeimDeck"].Box(new Vector3(0, 0.28f, z), new Vector3(2.6f, 0.56f, 0.07f), 0.01f);
                    foreach (float x in new[] { -1.28f, 1.28f }) hp["HeimDeck"].Box(new Vector3(x, 0.28f, 0), new Vector3(0.07f, 0.56f, 1.3f), 0.01f);
                    hp["Dach"].Box(new Vector3(0, 0.45f, 0), new Vector3(2.5f, 0.1f, 1.2f));
                    for (int pl = 0; pl < 9; pl++)
                    {
                        Vector3 b = new Vector3(-1.05f + (pl % 5) * 0.52f, 0.5f, -0.3f + (pl / 5) * 0.6f + rng.Range(-0.08f, 0.08f));
                        int leaves = rng.Range(5, 9);
                        for (int lf = 0; lf < leaves; lf++)
                        {
                            float a = lf * 2.4f + rng.Range(-0.3f, 0.3f);
                            Vector3 dir = new Vector3(Mathf.Cos(a) * 0.6f, 1f, Mathf.Sin(a) * 0.6f).normalized;
                            float len = rng.Range(0.22f, 0.5f) * (q == 1 ? 1.5f : 1f);
                            CritterSmall.Feather(hp["Zimmerpflanze"], b, b + dir * len, len * (q == 1 ? 0.14f : 0.4f), Vector3.Cross(Vector3.Cross(dir, Vector3.up), dir).normalized, 0.22f, 0.15f, 2);
                        }
                        if (q == 2 && pl % 2 == 0) hp["BuchRot"].Sphere(b + new Vector3(0.05f, 0.16f, 0.03f), Vector3.one * 0.045f, 8, 6);
                    }
                    hp.Pop();
                }
                // Regenfass mit Hahn
                Vector3 rc = new Vector3(-13.2f, 0, 13.4f);
                hp["HeimDeck"].Cylinder(rc, 0.5f, 0.56f, 1.1f, 16);
                for (int q = 0; q < 3; q++) RobotParts.Torus(hp["HeimBronze"], rc + Vector3.up * (0.15f + q * 0.4f), Vector3.up, 0.535f + q * 0.012f, 0.018f, 18, 0);
                hp["See"].Cylinder(rc + Vector3.up * 1.02f, 0.5f, 0.5f, 0.01f, 16, false, true);
            }

            // Trittsteine: vom Steg zum Becken, zur Feuerschale und zu den Beeten
            {
                Vector3[][] ways =
                {
                    new[] { new Vector3(-4f, 0, -1.4f), new Vector3(-3.2f, 0, -5.5f), new Vector3(-2f, 0, -9.4f) },
                    new[] { new Vector3(2f, 0, 1.4f), new Vector3(3.2f, 0, 5.2f), new Vector3(4.2f, 0, 8.8f) },
                    new[] { new Vector3(-6f, 0, 1.4f), new Vector3(-7f, 0, 7f), new Vector3(-7.4f, 0, 12.6f) },
                };
                foreach (var way in ways)
                    for (int k = 0; k <= 8; k++)
                    {
                        float t = k / 8f;
                        Vector3 p = Vector3.Lerp(Vector3.Lerp(way[0], way[1], t), Vector3.Lerp(way[1], way[2], t), t) + new Vector3(rng.Range(-0.12f, 0.12f), 0.02f, rng.Range(-0.12f, 0.12f));
                        hp["BetonDunkel"].Push(); hp["BetonDunkel"].Translate(p); hp["BetonDunkel"].Rotate(rng.Range(-2f, 2f), rng.Range(0f, 360f), rng.Range(-2f, 2f));
                        hp["BetonDunkel"].Cylinder(Vector3.zero, rng.Range(0.36f, 0.5f), rng.Range(0.33f, 0.46f), 0.26f, 9);
                        hp["BetonDunkel"].Pop();
                    }
            }

            hp.Emit(home, "Zuhause Garten");

            // schwebende Gartenlichter entlang des Stegs und über die Wiese verteilt
            {
                Vector3[] spots =
                {
                    new Vector3(-8.5f, 1.5f, 2.4f), new Vector3(-3.5f, 1.7f, -2.5f), new Vector3(1.5f, 1.5f, 2.5f), new Vector3(6.5f, 1.7f, -2.5f), new Vector3(11f, 1.6f, 2.5f),
                    new Vector3(-12f, 1.9f, -11f), new Vector3(-6f, 2.1f, 16f), new Vector3(10f, 2.0f, 15f), new Vector3(12f, 1.9f, -13f), new Vector3(-24f, 2.2f, 12f), new Vector3(-25f, 2.1f, -11f), new Vector3(27f, 2.4f, 10f),
                };
                for (int i = 0; i < spots.Length; i++) FloatLight(home, spots[i], i < 5 || i % 2 == 0, i);
            }

            // Findlinge und ein alter Baumstumpf als Gartenstücke
            PropAt(props, "Findling", new Vector3(8.2f, -0.2f, -10.8f), 40f, ref rng, 0.55f);
            PropAt(props, "Moosfels", new Vector3(-11.5f, -0.25f, -15.5f), 110f, ref rng, 1.2f);
            PropAt(props, "Baumstumpf", new Vector3(13.5f, 0f, 11.2f), 0f, ref rng, 1f);
            PropAt(props, "Holzkiste", new Vector3(HomePadLocal.x + 6.0f, 0f, -7.2f), 22f, ref rng);
            PropAt(props, "Plastikkiste", new Vector3(HomePadLocal.x + 6.7f, 0f, -6.2f), -14f, ref rng);

            // Parkplatz der Drohne: hier steht sie, die Nase nach Osten
            var spot = Forge.Child(home, "Drohnenplatz", HomePadLocal, Quaternion.Euler(0, 90f, 0));
            var dronePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DronePrefabs + "/Drohne.prefab");
            if (dronePrefab != null)
            {
                var dgo = (GameObject)PrefabUtility.InstantiatePrefab(dronePrefab, parent);
                dgo.transform.SetPositionAndRotation(spot.transform.position + Vector3.up * 0.86f, spot.transform.rotation);
            }
            else Forge.Fail("Drohne fehlt – erst LandmarkForge.BuildDrone ausführen");
            MapMarker.Add(root, MarkerKind.Home, true, true);
            Forge.Log("Zuhause gebaut: Hütte, Spiegelring mit " + HomeMirrorCount + " Scheiben, Garten, Landeplatz");
        }
    }
}
