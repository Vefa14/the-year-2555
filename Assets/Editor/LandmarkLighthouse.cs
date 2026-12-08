using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.World;
using Y2555.Minimap;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Der Leuchtturm im Detail: gestufter Steinsockel, genieteter Schaft mit Fenstern und Steigleiter, Galerie auf Konsolen,
    /// Laternenhaus mit Rautensprossen und Stufenlinse, Kuppel mit Wetterfahne – daneben das Wärterhaus mit Hof.
    /// </summary>
    public static partial class LandmarkForge
    {
        /// <summary>Stellt ein gescanntes Requisit (zufällige Variante des Namens) an eine Stelle.</summary>
        static GameObject PropAt(Transform parent, string prefix, Vector3 pos, float yaw, ref Rng rng, float scale = 1f, float pitch = 0f, float roll = 0f)
        {
            var list = PropForge.LoadAll(prefix);
            if (list == null || list.Count == 0) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(list[rng.Range(0, list.Count)], parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        /// <summary>Rundgeländer: Handlauf, zwei Knieleisten, Pfosten.</summary>
        static void RingRail(MeshBuilder mb, Vector3 c, float r, float h, int posts)
        {
            RobotParts.Torus(mb, c + Vector3.up * h, Vector3.up, r, 0.045f, posts * 2, 0);
            RobotParts.Torus(mb, c + Vector3.up * h * 0.66f, Vector3.up, r, 0.022f, posts * 2, 0);
            RobotParts.Torus(mb, c + Vector3.up * h * 0.33f, Vector3.up, r, 0.022f, posts * 2, 0);
            for (int i = 0; i < posts; i++)
            {
                float a = i * Mathf.PI * 2f / posts;
                mb.Cylinder(c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), 0.04f, 0.035f, h, 6, false, false);
            }
        }

        /// <summary>Gerades Geländer entlang einer Linie.</summary>
        static void LineRail(MeshBuilder mb, Vector3 a, Vector3 b, float h, float spacing = 1.4f)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / spacing));
            for (int i = 0; i <= n; i++) mb.Cylinder(Vector3.Lerp(a, b, (float)i / n), 0.035f, 0.03f, h, 6, false, false);
            mb.Tube(new List<Vector3> { a + Vector3.up * h, b + Vector3.up * h }, 0.04f, 6, null, true);
            mb.Tube(new List<Vector3> { a + Vector3.up * h * 0.5f, b + Vector3.up * h * 0.5f }, 0.022f, 5, null, false);
        }

        /// <summary>
        /// Fenster in einer Wand: Laibung, Sohlbank, Sprossen, Scheibe. Die Matrix muss so stehen, dass +Z aus der Wand zeigt
        /// und der Ursprung in Fenstermitte auf der Wandfläche liegt.
        /// </summary>
        static void WallWindow(MeshBuilder frame, MeshBuilder sill, MeshBuilder pane, float w, float h, float depth = 0.3f)
        {
            for (int s = -1; s <= 1; s += 2) frame.Box(new Vector3(s * (w * 0.5f + 0.06f), 0, depth * 0.2f), new Vector3(0.12f, h + 0.24f, depth), 0.02f);
            frame.Box(new Vector3(0, h * 0.5f + 0.06f, depth * 0.2f), new Vector3(w + 0.24f, 0.12f, depth), 0.02f);
            frame.Box(new Vector3(0, -h * 0.5f - 0.04f, depth * 0.2f), new Vector3(w + 0.24f, 0.08f, depth), 0.02f);
            frame.Box(new Vector3(0, 0, 0.02f), new Vector3(0.05f, h, 0.06f));
            frame.Box(new Vector3(0, h * 0.14f, 0.02f), new Vector3(w, 0.05f, 0.06f));
            sill.Box(new Vector3(0, -h * 0.5f - 0.12f, depth * 0.45f), new Vector3(w + 0.5f, 0.1f, depth + 0.25f), 0.02f);
            pane.Box(new Vector3(0, 0, -0.02f), new Vector3(w, h, 0.03f));
        }

        static void BuildLighthouse(Transform parent)
        {
            Vector2 site = WorldMap.LighthouseSite;
            float ground = WorldMap.Height(site.x, site.y);
            var root = Forge.Child(parent, "Leuchtturm", new Vector3(site.x, ground, site.y));
            var props = Forge.Child(root.transform, "Leuchtturm Dinge").transform;
            var white = new MeshBuilder(); var red = new MeshBuilder(); var dark = new MeshBuilder(); var stone = new MeshBuilder(); var plaster = new MeshBuilder();
            var glass = new MeshBuilder(); var lamp = new MeshBuilder(); var pane = new MeshBuilder(); var lit = new MeshBuilder(); var wood = new MeshBuilder();
            var solar = new MeshBuilder(); var grate = new MeshBuilder(); var warn = new MeshBuilder(); var brick = new MeshBuilder(); var rust = new MeshBuilder();
            white.color = new Color(0.16f, 1f, 0.7f, 0.2f); red.color = new Color(0.16f, 1f, 0.6f, 0f); dark.color = new Color(0.12f, 1f, 0.6f, 0f);
            stone.color = new Color(0.2f, 1f, 0.7f, 0.35f); plaster.color = new Color(0.2f, 1f, 0.7f, 0.15f); wood.color = new Color(0.2f, 1f, 0.6f, 0.1f);
            brick.color = new Color(0.2f, 1f, 0.6f, 0.1f); rust.color = new Color(0.5f, 1f, 0.7f, 0f); grate.color = new Color(0.2f, 1f, 0.5f, 0f);
            var rng = new Rng(2101);
            const float H = 58f, Y0 = 6.5f;
            const int Seg = 32;
            System.Func<float, float> rad = y => Mathf.Lerp(7.4f, 4.3f, Mathf.InverseLerp(Y0, H, y));
            System.Func<float, Vector3> dirOf = a => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            System.Func<float, float> yawOf = a => 90f - a * Mathf.Rad2Deg;

            // Sockel: drei Steinstufen, weiße Trommel mit Wulst
            stone.Lathe(new List<Vector2> { new Vector2(14.4f, -7f), new Vector2(13.4f, 0.5f), new Vector2(11.9f, 0.5f), new Vector2(11.75f, 1.6f), new Vector2(10.4f, 1.6f), new Vector2(10.25f, 2.7f), new Vector2(9.1f, 2.7f) }, Seg, false);
            white.Lathe(new List<Vector2> { new Vector2(8.95f, 2.7f), new Vector2(8.8f, 5.5f), new Vector2(8.4f, 6.1f), new Vector2(7.4f, Y0) }, Seg, true);
            RobotParts.Torus(dark, new Vector3(0, 2.78f, 0), Vector3.up, 9.0f, 0.14f, Seg, 0);
            RobotParts.Torus(dark, new Vector3(0, 5.6f, 0), Vector3.up, 8.82f, 0.09f, Seg, 0);

            // Schaft in rot-weißen Bändern, an jedem Stoß ein Nietring
            int bands = 6;
            for (int i = 0; i < bands; i++)
            {
                float y0 = Y0 + i * (H - Y0) / bands, y1 = Y0 + (i + 1) * (H - Y0) / bands;
                (i % 2 == 0 ? white : red).Lathe(new List<Vector2> { new Vector2(rad(y0), y0), new Vector2(rad(y1), y1) }, Seg, true);
                if (i > 0)
                {
                    RobotParts.Torus(dark, new Vector3(0, y0, 0), Vector3.up, rad(y0) + 0.03f, 0.075f, Seg, 0);
                    for (int q = 0; q < Seg; q++)
                    {
                        Vector3 d = dirOf((q + 0.5f) * Mathf.PI * 2f / Seg);
                        dark.Sphere(d * (rad(y0 - 0.28f) + 0.01f) + Vector3.up * (y0 - 0.28f), Vector3.one * 0.05f, 6, 4);
                        dark.Sphere(d * (rad(y0 + 0.28f) + 0.01f) + Vector3.up * (y0 + 0.28f), Vector3.one * 0.05f, 6, 4);
                    }
                }
            }

            // Fenster in einer Wendel, eines erleuchtet
            for (int i = 0; i < 5; i++)
            {
                float a = 0.9f + i * 1.9f, y = 12f + i * 8.5f, r = rad(y);
                var winPane = i == 1 ? lit : pane;
                foreach (var mb in new[] { dark, white, winPane })
                { mb.Push(); mb.Translate(dirOf(a) * (r - 0.06f) + Vector3.up * y); mb.Rotate(0, yawOf(a), 0); mb.Rotate(-3.45f, 0, 0); }
                WallWindow(dark, white, winPane, 1.0f, 2.2f, 0.42f);
                // Regendach über dem Sturz
                dark.Push(); dark.Translate(0, 1.42f, 0.24f); dark.Rotate(24f, 0, 0); dark.Box(Vector3.zero, new Vector3(1.5f, 0.05f, 0.6f)); dark.Pop();
                dark.Pop(); white.Pop(); winPane.Pop();
            }

            // Tür mit Treppe, Vordach und Lampe
            {
                float a = Mathf.PI * 0.5f;
                Vector3 d = dirOf(a);
                foreach (var mb in new[] { dark, red, lit, stone, pane })
                { mb.Push(); mb.Translate(d * 8.84f + Vector3.up * 2.7f); mb.Rotate(0, yawOf(a), 0); }
                for (int s = -1; s <= 1; s += 2) dark.Box(new Vector3(s * 0.82f, 1.25f, 0.06f), new Vector3(0.18f, 2.5f, 0.5f), 0.03f);
                dark.Box(new Vector3(0, 2.6f, 0.06f), new Vector3(1.82f, 0.2f, 0.5f), 0.03f);
                red.Box(new Vector3(0, 1.22f, 0.05f), new Vector3(1.46f, 2.44f, 0.09f), 0.02f);
                for (int q = 0; q < 3; q++) dark.Box(new Vector3(0, 0.45f + q * 0.8f, 0.11f), new Vector3(1.46f, 0.07f, 0.03f));
                dark.Push(); dark.Translate(0, 1.75f, 0.1f); dark.Rotate(90f, 0, 0); dark.Cylinder(Vector3.zero, 0.24f, 0.24f, 0.05f, 14); dark.Pop();
                pane.Push(); pane.Translate(0, 1.75f, 0.13f); pane.Rotate(90f, 0, 0); pane.Cylinder(Vector3.zero, 0.18f, 0.18f, 0.03f, 14); pane.Pop();
                dark.Box(new Vector3(0.55f, 1.15f, 0.14f), new Vector3(0.06f, 0.26f, 0.08f), 0.02f);
                // Vordach auf zwei Streben
                dark.Push(); dark.Translate(0, 3.0f, 0.75f); dark.Rotate(14f, 0, 0); dark.Box(Vector3.zero, new Vector3(2.4f, 0.07f, 1.5f), 0.02f); dark.Pop();
                for (int s = -1; s <= 1; s += 2) dark.Tube(new List<Vector3> { new Vector3(s * 1.05f, 2.2f, 0.1f), new Vector3(s * 1.05f, 2.82f, 1.35f) }, 0.03f, 5, null, false);
                dark.Box(new Vector3(0, 2.72f, 0.42f), new Vector3(0.2f, 0.12f, 0.3f), 0.02f);
                lit.Sphere(new Vector3(0, 2.6f, 0.46f), new Vector3(0.11f, 0.13f, 0.11f), 8, 6);
                // Stufen und Handläufe
                for (int q = 0; q < 6; q++) stone.Box(new Vector3(0, -0.2f - q * 0.36f, 1.2f + q * 0.42f), new Vector3(2.6f, 0.36f, 1.1f - 0f), 0.03f);
                for (int s = -1; s <= 1; s += 2) LineRail(dark, new Vector3(s * 1.25f, -0.02f, 0.75f), new Vector3(s * 1.25f, -2.0f, 3.2f), 1.0f, 0.9f);
                dark.Pop(); red.Pop(); lit.Pop(); stone.Pop(); pane.Pop();
            }

            // Steigleiter mit Rückenschutz außen am Schaft, Ruhebühne auf halber Höhe
            {
                float a = -0.35f;
                Vector3 d = dirOf(a);
                Vector3 slope = (Vector3.up - d * ((7.4f - 4.3f) / (H - Y0))).normalized;
                Vector3 outward = Vector3.Cross(Vector3.Cross(slope, d), slope).normalized;
                float midY = 35.8f;
                dark.Push(); dark.Translate(d * rad(Y0 + 0.3f) + Vector3.up * (Y0 + 0.3f)); dark.Rotate(Quaternion.LookRotation(outward, slope));
                CageLadder(dark, Vector3.zero, Vector3.forward, midY - Y0 - 0.2f);
                dark.Pop();
                dark.Push(); dark.Translate(d * rad(midY + 0.2f) + Vector3.up * (midY + 0.2f)); dark.Rotate(Quaternion.LookRotation(outward, slope));
                CageLadder(dark, Vector3.zero, Vector3.forward, H - midY - 0.6f);
                dark.Pop();
                RingDeck(dark, new Vector3(0, midY, 0), rad(midY), 1.25f);
                grate.Cylinder(new Vector3(0, midY, 0), rad(midY) + 1.2f, rad(midY) + 1.2f, 0.03f, Seg, false, true);
            }
            // Kabelrohr mit Schellen
            {
                float a = 2.75f;
                var path = new List<Vector3>();
                for (float y = 3f; y <= H - 1.2f; y += 5.4f) path.Add(dirOf(a) * (Mathf.Max(rad(y), y < Y0 ? 8.9f : 0f) + 0.13f) + Vector3.up * y);
                dark.Tube(path, 0.075f, 6, null, false);
                foreach (var p in path) { dark.Push(); dark.Translate(p); dark.Rotate(0, yawOf(a), 0); dark.Box(new Vector3(0, 0.6f, -0.02f), new Vector3(0.3f, 0.07f, 0.2f)); dark.Pop(); }
            }

            // Galerie: Hohlkehle, Streben, Deck, Geländer
            white.Lathe(new List<Vector2> { new Vector2(rad(H - 3.2f), H - 3.2f), new Vector2(rad(H - 3.2f) + 0.3f, H - 1.9f), new Vector2(5.7f, H - 0.75f), new Vector2(6.75f, H - 0.27f) }, Seg, true);
            for (int i = 0; i < 16; i++)
            {
                Vector3 d = dirOf((i + 0.5f) * Mathf.PI * 2f / 16f);
                dark.Tube(new List<Vector3> { d * (rad(H - 3.4f) + 0.05f) + Vector3.up * (H - 3.4f), d * 6.6f + Vector3.up * (H - 0.35f) }, 0.08f, 5, null, false);
            }
            dark.Cylinder(new Vector3(0, H - 0.27f, 0), 6.95f, 6.95f, 0.27f, Seg);
            grate.Cylinder(new Vector3(0, H, 0), 6.85f, 6.85f, 0.03f, Seg, false, true);
            RingRail(dark, new Vector3(0, H + 0.03f, 0), 6.75f, 1.25f, 24);

            // Laternenhaus: Brüstung mit Luke, Rautensprossen, Kranz, Kuppel mit Rippen
            white.Cylinder(new Vector3(0, H + 0.03f, 0), 3.85f, 3.85f, 1.38f, 24);
            RobotParts.Torus(dark, new Vector3(0, H + 1.43f, 0), Vector3.up, 3.87f, 0.09f, 24, 0);
            { dark.Push(); dark.Translate(dirOf(1.2f) * 3.86f + Vector3.up * (H + 0.72f)); dark.Rotate(0, yawOf(1.2f), 0); dark.Box(Vector3.zero, new Vector3(0.9f, 1.15f, 0.08f), 0.02f); dark.Box(new Vector3(0.3f, 0, 0.07f), new Vector3(0.06f, 0.22f, 0.06f)); dark.Pop(); }
            for (int i = 0; i < 8; i++)
            { float a = (i + 0.5f) * Mathf.PI / 4f + 0.3f; dark.Push(); dark.Translate(dirOf(a) * 3.86f + Vector3.up * (H + 0.55f)); dark.Rotate(0, yawOf(a), 0); dark.Rotate(90f, 0, 0); dark.Cylinder(Vector3.zero, 0.16f, 0.16f, 0.05f, 10); dark.Pop(); }
            for (int i = 0; i < 12; i++)
            {
                float a0 = i * Mathf.PI * 2f / 12f, a1 = (i + 1) * Mathf.PI * 2f / 12f;
                dark.Push(); dark.Translate(dirOf(a0) * 3.7f + Vector3.up * (H + 3.15f)); dark.Rotate(0, yawOf(a0), 0); dark.Box(Vector3.zero, new Vector3(0.11f, 3.5f, 0.16f)); dark.Pop();
                dark.Tube(new List<Vector3> { dirOf(a0) * 3.7f + Vector3.up * (H + 1.45f), dirOf(a1) * 3.7f + Vector3.up * (H + 4.85f) }, 0.028f, 4, null, false);
                dark.Tube(new List<Vector3> { dirOf(a1) * 3.7f + Vector3.up * (H + 1.45f), dirOf(a0) * 3.7f + Vector3.up * (H + 4.85f) }, 0.028f, 4, null, false);
            }
            glass.Cylinder(new Vector3(0, H + 1.4f, 0), 3.55f, 3.55f, 3.5f, 24, false, false);
            dark.Cylinder(new Vector3(0, H + 4.88f, 0), 4.28f, 4.28f, 0.24f, 24);
            RobotParts.Torus(dark, new Vector3(0, H + 5.05f, 0), Vector3.up, 4.32f, 0.085f, 24, 0);
            var dome = new List<Vector2> { new Vector2(4.2f, H + 5.12f), new Vector2(4.0f, H + 5.65f), new Vector2(3.2f, H + 6.72f), new Vector2(1.72f, H + 7.76f), new Vector2(0.62f, H + 8.26f), new Vector2(0.5f, H + 8.6f) };
            red.Lathe(dome, 24, true);
            for (int i = 0; i < 12; i++)
            {
                Vector3 d = dirOf((i + 0.5f) * Mathf.PI * 2f / 12f);
                var rib = new List<Vector3>();
                foreach (var p in dome) rib.Add(d * (p.x + 0.03f) + Vector3.up * (p.y + 0.02f));
                dark.Tube(rib, 0.05f, 5, null, false);
            }
            dark.Cylinder(new Vector3(0, H + 8.5f, 0), 0.44f, 0.4f, 0.3f, 12);
            dark.Sphere(new Vector3(0, H + 9.0f, 0), new Vector3(0.62f, 0.5f, 0.62f), 14, 8);
            // Blitzableiter mit Wetterfahne und Windrose
            dark.Cylinder(new Vector3(0, H + 9.4f, 0), 0.055f, 0.02f, 3.6f, 6);
            dark.Box(new Vector3(0, H + 10.5f, 0), new Vector3(1.3f, 0.04f, 0.04f)); dark.Box(new Vector3(0, H + 10.5f, 0), new Vector3(0.04f, 0.04f, 1.3f));
            dark.Push(); dark.Translate(0, H + 11.3f, 0); dark.Rotate(0, 38f, 0);
            dark.Box(new Vector3(0.25f, 0, 0), new Vector3(1.7f, 0.045f, 0.03f));
            dark.Box(new Vector3(-0.42f, 0, 0), new Vector3(0.5f, 0.36f, 0.02f));
            dark.Push(); dark.Translate(1.1f, 0, 0); dark.Rotate(0, 0, -90f); dark.Cylinder(Vector3.zero, 0.09f, 0.002f, 0.3f, 6); dark.Pop();
            dark.Pop();
            warn.Sphere(new Vector3(0, H + 13.08f, 0), Vector3.one * 0.14f, 8, 6);

            // Stufenlinse auf Drehsockel
            var lens = new List<Vector2>();
            for (int i = 0; i <= 16; i++)
            {
                float t = i / 16f;
                lens.Add(new Vector2(0.72f + Mathf.Sin(t * Mathf.PI) * 0.66f + (i % 2 == 0 ? 0.075f : 0f), H + 1.75f + t * 2.85f));
            }
            lamp.Lathe(lens, 20, false);
            dark.Cylinder(new Vector3(0, H + 0.03f, 0), 1.3f, 1.05f, 1.6f, 14);
            RobotParts.Torus(dark, new Vector3(0, H + 1.68f, 0), Vector3.up, 1.02f, 0.09f, 20, 0);
            dark.Cylinder(new Vector3(0, H + 4.6f, 0), 0.82f, 0.5f, 0.28f, 14);
            for (int i = 0; i < 6; i++)
            { Vector3 d = dirOf(i * Mathf.PI / 3f); dark.Tube(new List<Vector3> { d * 0.86f + Vector3.up * (H + 1.7f), d * 1.46f + Vector3.up * (H + 3.2f), d * 0.86f + Vector3.up * (H + 4.62f) }, 0.035f, 5, null, false); }

            // Funkmast auf der Galerie: Schüssel, zwei Peitschen, Kabel
            {
                float a = 3.6f;
                Vector3 b = dirOf(a) * 6.3f + Vector3.up * H;
                dark.Cylinder(b, 0.07f, 0.05f, 4.8f, 6);
                dark.Box(b + Vector3.up * 3.3f, new Vector3(1.5f, 0.05f, 0.05f));
                for (int s = -1; s <= 1; s += 2) dark.Cylinder(b + Vector3.up * 3.3f + Vector3.right * s * 0.7f, 0.012f, 0.004f, 2.6f, 4);
                white.Push(); white.Translate(b + Vector3.up * 2.2f + dirOf(a) * 0.45f); white.Rotate(Quaternion.LookRotation(dirOf(a) + Vector3.up * 0.7f) * Quaternion.Euler(90f, 0, 0));
                white.Lathe(new List<Vector2> { new Vector2(0.02f, 0), new Vector2(0.4f, 0.06f), new Vector2(0.68f, 0.2f), new Vector2(0.76f, 0.3f) }, 16, true);
                white.Lathe(new List<Vector2> { new Vector2(0.76f, 0.3f), new Vector2(0.68f, 0.17f), new Vector2(0.4f, 0.035f), new Vector2(0.02f, -0.02f) }, 16, true);
                white.Pop();
                dark.Tube(new List<Vector3> { b + Vector3.up * 2.2f, b + Vector3.up * 2.2f + (dirOf(a) + Vector3.up * 0.7f).normalized * 0.9f }, 0.02f, 4, null, false);
                dark.Box(b + Vector3.up * 0.6f + dirOf(a) * -0.2f, new Vector3(0.5f, 0.7f, 0.3f), 0.03f);
            }

            // ---------------------------------------------------------------- Wärterhaus
            Vector3 hp = new Vector3(-16f, 0, 6f);
            hp.y = Mathf.Max(WorldMap.Height(site.x + hp.x, site.y + hp.z) - ground, -0.4f) + 0.35f;
            const float HW = 5f, HD = 4f, Eave = 3.5f, Ridge = 2.5f;
            stone.Box(hp + new Vector3(0, -1.75f, 0), new Vector3(HW * 2 + 0.7f, 3.5f, HD * 2 + 0.7f), 0.08f);
            plaster.Box(hp + new Vector3(0, Eave * 0.5f, 0), new Vector3(HW * 2, Eave, HD * 2), 0.03f);
            plaster.Triangle(hp + new Vector3(HW, Eave, -HD), hp + new Vector3(HW, Eave + Ridge, 0), hp + new Vector3(HW, Eave, HD));
            plaster.Triangle(hp + new Vector3(-HW, Eave, HD), hp + new Vector3(-HW, Eave + Ridge, 0), hp + new Vector3(-HW, Eave, -HD));
            float slopeDeg = Mathf.Atan2(Ridge, HD) * Mathf.Rad2Deg, slabLen = Mathf.Sqrt(HD * HD + Ridge * Ridge) + 0.55f;
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 down = new Vector3(0, -Mathf.Sin(slopeDeg * Mathf.Deg2Rad), sz * Mathf.Cos(slopeDeg * Mathf.Deg2Rad));
                foreach (var mb in new[] { red, solar, dark })
                { mb.Push(); mb.Translate(hp + new Vector3(0, Eave + Ridge + 0.1f, 0) + down * (slabLen * 0.5f - 0.05f)); mb.Rotate(sz * slopeDeg, 0, 0); }
                red.Box(Vector3.zero, new Vector3(HW * 2 + 1f, 0.14f, slabLen), 0.02f);
                for (float x = -HW - 0.4f; x <= HW + 0.41f; x += 0.6f) red.Box(new Vector3(x, 0.1f, 0), new Vector3(0.05f, 0.07f, slabLen));
                if (sz > 0)
                {
                    // Sonnenkollektoren auf der Seeseite
                    for (int q = 0; q < 4; q++)
                    {
                        dark.Box(new Vector3(-3.3f + q * 1.72f, 0.17f, 0.3f), new Vector3(1.66f, 0.05f, 2.5f), 0.01f);
                        solar.Box(new Vector3(-3.3f + q * 1.72f, 0.2f, 0.3f), new Vector3(1.56f, 0.02f, 2.4f));
                    }
                }
                else
                {
                    // Dachluke
                    dark.Box(new Vector3(2.2f, 0.14f, 0.2f), new Vector3(1.1f, 0.1f, 1.3f), 0.02f);
                }
                red.Pop(); solar.Pop(); dark.Pop();
                // Regenrinne mit Fallrohr
                Vector3 e0 = hp + new Vector3(-HW - 0.5f, Eave - 0.12f, sz * (HD + 0.5f)), e1 = hp + new Vector3(HW + 0.5f, Eave - 0.12f, sz * (HD + 0.5f));
                dark.Tube(new List<Vector3> { e0, e1 }, 0.08f, 6, null, true);
                dark.Tube(new List<Vector3> { e1 + new Vector3(-0.3f, 0, 0), e1 + new Vector3(-0.3f, -0.3f, -sz * 0.42f), hp + new Vector3(HW + 0.12f, 0.2f, sz * (HD + 0.08f)) }, 0.055f, 6, null, false);
            }
            red.Box(hp + new Vector3(0, Eave + Ridge + 0.2f, 0), new Vector3(HW * 2 + 1.1f, 0.12f, 0.42f), 0.03f);
            // Schornstein
            brick.Box(hp + new Vector3(2.6f, Eave + 2.3f, -1.2f), new Vector3(0.95f, 2.6f, 0.95f), 0.02f);
            stone.Box(hp + new Vector3(2.6f, Eave + 3.66f, -1.2f), new Vector3(1.2f, 0.14f, 1.2f), 0.02f);
            dark.Cylinder(hp + new Vector3(2.6f, Eave + 3.7f, -1.2f), 0.16f, 0.16f, 0.6f, 8);
            dark.Cylinder(hp + new Vector3(2.6f, Eave + 4.3f, -1.2f), 0.26f, 0.05f, 0.18f, 8);
            // Fenster und Tür: Vorderseite (+z)
            float[] winX = { -3.1f, 3.1f };
            for (int i = 0; i < 2; i++)
            {
                var winPane = i == 0 ? lit : pane;
                foreach (var mb in new[] { dark, white, winPane, red }) { mb.Push(); mb.Translate(hp + new Vector3(winX[i], 1.75f, HD)); }
                WallWindow(dark, white, winPane, 1.25f, 1.35f);
                for (int s = -1; s <= 1; s += 2) { red.Push(); red.Translate(s * 0.78f, 0, 0.1f); red.Rotate(0, s * -18f, 0); red.Box(new Vector3(s * 0.3f, 0, 0), new Vector3(0.6f, 1.45f, 0.05f), 0.01f); for (int q = 0; q < 5; q++) red.Box(new Vector3(s * 0.3f, -0.55f + q * 0.27f, 0.03f), new Vector3(0.5f, 0.05f, 0.02f)); red.Pop(); }
                dark.Pop(); white.Pop(); winPane.Pop(); red.Pop();
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // Seitenfenster
                foreach (var mb in new[] { dark, white, pane }) { mb.Push(); mb.Translate(hp + new Vector3(s * HW, 1.75f, 0.6f)); mb.Rotate(0, s * 90f, 0); }
                WallWindow(dark, white, pane, 1.1f, 1.3f);
                dark.Pop(); white.Pop(); pane.Pop();
            }
            foreach (var mb in new[] { dark, white, pane }) { mb.Push(); mb.Translate(hp + new Vector3(-1.8f, 1.85f, -HD)); mb.Rotate(0, 180f, 0); }
            WallWindow(dark, white, pane, 1.6f, 1.1f);
            dark.Pop(); white.Pop(); pane.Pop();
            {
                Vector3 dp = hp + new Vector3(0, 0, HD);
                for (int s = -1; s <= 1; s += 2) white.Box(dp + new Vector3(s * 0.62f, 1.1f, 0.05f), new Vector3(0.14f, 2.2f, 0.3f), 0.02f);
                white.Box(dp + new Vector3(0, 2.26f, 0.05f), new Vector3(1.38f, 0.14f, 0.3f), 0.02f);
                red.Box(dp + new Vector3(0, 1.08f, 0.04f), new Vector3(1.1f, 2.16f, 0.07f), 0.015f);
                red.Box(dp + new Vector3(0, 0.55f, 0.085f), new Vector3(0.8f, 0.7f, 0.03f), 0.01f);
                pane.Box(dp + new Vector3(0, 1.62f, 0.08f), new Vector3(0.6f, 0.7f, 0.03f));
                dark.Box(dp + new Vector3(0.42f, 1.05f, 0.11f), new Vector3(0.05f, 0.2f, 0.07f), 0.015f);
                stone.Box(dp + new Vector3(0, -0.12f, 0.75f), new Vector3(2.2f, 0.24f, 1.3f), 0.03f);
                dark.Box(dp + new Vector3(0, 2.62f, 0.12f), new Vector3(0.16f, 0.1f, 0.22f), 0.02f);
                lit.Sphere(dp + new Vector3(0, 2.52f, 0.16f), new Vector3(0.1f, 0.12f, 0.1f), 8, 6);
            }
            // Wassertank auf Gerüst, Leitung zum Haus
            {
                Vector3 tp = hp + new Vector3(-HW - 3.2f, 0, -1.5f);
                tp.y = Mathf.Max(WorldMap.Height(site.x + tp.x, site.y + tp.z) - ground, -0.6f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 c = tp + new Vector3((i % 2 == 0 ? -1f : 1f) * 1.1f, 0, (i < 2 ? -1f : 1f) * 1.1f);
                    dark.Cylinder(c + Vector3.down * 0.6f, 0.08f, 0.08f, 4.0f, 6);
                    stone.Box(c + Vector3.down * 0.3f, new Vector3(0.5f, 0.7f, 0.5f), 0.04f);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    dark.Tube(new List<Vector3> { tp + new Vector3(-1.1f, 0.2f, s * 1.1f), tp + new Vector3(1.1f, 3.2f, s * 1.1f) }, 0.035f, 4, null, false);
                    dark.Tube(new List<Vector3> { tp + new Vector3(1.1f, 0.2f, s * 1.1f), tp + new Vector3(-1.1f, 3.2f, s * 1.1f) }, 0.035f, 4, null, false);
                    dark.Tube(new List<Vector3> { tp + new Vector3(s * 1.1f, 0.2f, -1.1f), tp + new Vector3(s * 1.1f, 3.2f, 1.1f) }, 0.035f, 4, null, false);
                }
                dark.Box(tp + Vector3.up * 3.42f, new Vector3(2.7f, 0.12f, 2.7f), 0.02f);
                rust.Cylinder(tp + Vector3.up * 3.48f, 1.45f, 1.45f, 2.2f, 18);
                rust.Sphere(tp + Vector3.up * 5.68f, new Vector3(1.45f, 0.42f, 1.45f), 18, 6);
                for (int q = 0; q < 3; q++) RobotParts.Torus(dark, tp + Vector3.up * (3.7f + q * 0.9f), Vector3.up, 1.47f, 0.035f, 18, 0);
                CageLadder(dark, tp + new Vector3(0, -0.2f, 1.45f), Vector3.forward, 6.1f);
                dark.Tube(new List<Vector3> { tp + new Vector3(1.0f, 3.4f, 0), tp + new Vector3(1.4f, 0.5f, 0.5f), hp + new Vector3(-HW - 0.05f, 0.5f, -1.0f) }, 0.06f, 6, null, false);
            }
            // Hofmauer aus Bruchstein mit Torpfosten, dem Gelände folgend
            {
                Vector2[] ring = { new Vector2(-9f, 9.5f), new Vector2(8.5f, 9.5f), new Vector2(8.5f, -7.5f), new Vector2(-12.5f, -7.5f), new Vector2(-12.5f, 9.5f), new Vector2(-9f, 9.5f) };
                for (int i = 0; i < ring.Length - 1; i++)
                {
                    Vector2 a2 = ring[i], b2 = ring[i + 1];
                    int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a2, b2) / 2.2f));
                    for (int q = 0; q < n; q++)
                    {
                        Vector2 m = Vector2.Lerp(a2, b2, (q + 0.5f) / n);
                        // Tor in der Vorderseite
                        if (i == 0 && Mathf.Abs(m.x - 0f) < 1.3f) continue;
                        Vector3 w = hp + new Vector3(m.x, 0, m.y);
                        w.y = WorldMap.Height(site.x + w.x, site.y + w.z) - ground;
                        if (w.y < -1.2f) continue;
                        stone.Push(); stone.Translate(w); stone.Rotate(0, Mathf.Atan2(b2.x - a2.x, b2.y - a2.y) * Mathf.Rad2Deg + rng.Range(-2f, 2f), rng.Range(-1.5f, 1.5f));
                        stone.Box(new Vector3(0, 0.25f, 0), new Vector3(0.55f, 1.5f + rng.Range(-0.12f, 0.12f), Vector2.Distance(a2, b2) / n + 0.06f), 0.06f);
                        stone.Box(new Vector3(0, 1.05f, 0), new Vector3(0.7f, 0.12f, Vector2.Distance(a2, b2) / n + 0.06f), 0.04f);
                        stone.Pop();
                    }
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 w = hp + new Vector3(s * 1.5f, 0, 9.5f);
                    w.y = WorldMap.Height(site.x + w.x, site.y + w.z) - ground;
                    stone.Box(w + Vector3.up * 0.7f, new Vector3(0.75f, 2.2f, 0.75f), 0.06f);
                    stone.Box(w + Vector3.up * 1.88f, new Vector3(0.95f, 0.16f, 0.95f), 0.04f);
                    dark.Cylinder(w + Vector3.up * 1.96f, 0.05f, 0.05f, 0.5f, 6);
                    lit.Sphere(w + Vector3.up * 2.56f, Vector3.one * 0.13f, 8, 6);
                }
            }
            // Trittplatten vom Haus zum Turm
            for (int i = 0; i < 11; i++)
            {
                float t = i / 10f;
                Vector3 p = Vector3.Lerp(hp + new Vector3(0, 0, HD + 2.2f), new Vector3(0, 0, 13.2f), t) + new Vector3(Mathf.Sin(t * Mathf.PI) * 1.2f, 0, Mathf.Sin(t * Mathf.PI) * 3.2f);
                p.y = WorldMap.Height(site.x + p.x, site.y + p.z) - ground + 0.03f;
                if (p.y < -0.8f) continue;
                stone.Push(); stone.Translate(p); stone.Rotate(rng.Range(-2f, 2f), rng.Range(0f, 360f), rng.Range(-2f, 2f));
                stone.Box(Vector3.zero, new Vector3(rng.Range(0.9f, 1.3f), 0.12f, rng.Range(0.7f, 1f)), 0.03f);
                stone.Pop();
            }
            // Beiboot kieloben auf Böcken
            {
                Vector3 bp = hp + new Vector3(5.2f, 0, 6.6f);
                bp.y = WorldMap.Height(site.x + bp.x, site.y + bp.z) - ground;
                wood.Push(); wood.Translate(bp); wood.Rotate(0, 24f, 0);
                for (int s = -1; s <= 1; s += 2)
                {
                    wood.Box(new Vector3(0, 0.42f, s * 1.1f), new Vector3(1.9f, 0.1f, 0.14f));
                    for (int q = -1; q <= 1; q += 2) wood.Tube(new List<Vector3> { new Vector3(q * 0.8f, 0.42f, s * 1.1f), new Vector3(q * 1.0f, -0.1f, s * 1.1f + 0.2f) }, 0.05f, 5, null, false);
                }
                wood.Pop();
                white.Push(); white.Translate(bp + Vector3.up * 0.48f); white.Rotate(0, 24f, 0);
                white.Sphere(new Vector3(0, 0.02f, 0), new Vector3(0.82f, 0.56f, 2.1f), 14, 8);
                white.Pop();
                red.Push(); red.Translate(bp + Vector3.up * 0.48f); red.Rotate(0, 24f, 0);
                red.Box(new Vector3(0, 0.57f, 0), new Vector3(0.07f, 0.07f, 3.9f), 0.02f);
                red.Pop();
            }
            // Requisiten: Brennstoff, Kisten, Stromerzeuger, Schaltkasten, Wellenbrecher
            {
                Vector3 g = hp + new Vector3(HW + 1.6f, 0, -2.4f);
                g.y = WorldMap.Height(site.x + g.x, site.y + g.z) - ground;
                PropAt(props, "Generator", g, 96f, ref rng);
                for (int i = 0; i < 5; i++)
                {
                    Vector3 p = hp + new Vector3(-HW - 1.2f - rng.Range(0f, 1.6f), 0, 2.2f + i * 0.75f + rng.Range(-0.1f, 0.1f));
                    p.y = WorldMap.Height(site.x + p.x, site.y + p.z) - ground;
                    PropAt(props, i < 3 ? "Fass" : "Kanister", p, rng.Range(0f, 360f), ref rng);
                }
                for (int i = 0; i < 3; i++)
                {
                    Vector3 p = hp + new Vector3(HW + 0.9f + rng.Range(0f, 0.6f), 0, 1.6f + i * 1.1f);
                    p.y = WorldMap.Height(site.x + p.x, site.y + p.z) - ground;
                    PropAt(props, i == 1 ? "Plastikkiste" : "Holzkiste", p, rng.Range(-20f, 20f), ref rng);
                }
                PropAt(props, "Schaltkasten", new Vector3(3.2f, 2.7f, 8.45f), 180f + 20f, ref rng);
                PropAt(props, "Altlaterne", hp + new Vector3(-3.4f, WorldMap.Height(site.x + hp.x - 3.4f, site.y + hp.z + 10.6f) - ground - hp.y, 10.6f), 0f, ref rng);
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI * 2f / 16f + rng.Range(-0.12f, 0.12f);
                    // zur Landseite (Haus) bleibt der Sockel frei
                    if (Mathf.Cos(a) < -0.45f && Mathf.Sin(a) > -0.5f) continue;
                    if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f)) < 30f) continue;
                    float r = rng.Range(14.5f, 18.5f);
                    Vector3 p = dirOf(a) * r;
                    p.y = WorldMap.Height(site.x + p.x, site.y + p.z) - ground - rng.Range(0.2f, 0.9f);
                    PropAt(props, rng.Chance(0.5f) ? "Moosfels" : "Findling", p, rng.Range(0f, 360f), ref rng, rng.Range(1.3f, 2.4f), rng.Range(-10f, 10f), rng.Range(-10f, 10f));
                }
            }

            Emit(root.transform, "Leuchtturm Weiss", white, Forge.LoadMat("LackWeiss"));
            Emit(root.transform, "Leuchtturm Rot", red, Forge.LoadMat("LackRot"));
            Emit(root.transform, "Leuchtturm Stahl", dark, Forge.LoadMat("StahlDunkel"));
            Emit(root.transform, "Leuchtturm Stein", stone, Forge.LoadMat("BetonRoh"));
            Emit(root.transform, "Leuchtturm Putz", plaster, Forge.LoadMat("Putz"));
            Emit(root.transform, "Leuchtturm Ziegel", brick, Forge.LoadMat("Ziegel"));
            Emit(root.transform, "Leuchtturm Holz", wood, Forge.LoadMat("HolzGrau"));
            Emit(root.transform, "Leuchtturm Tank", rust, Forge.LoadMat("Rost"));
            Emit(root.transform, "Leuchtturm Riffelblech", grate, Forge.LoadMat("Riffelblech"));
            Emit(root.transform, "Leuchtturm Kollektoren", solar, Forge.LoadMat("Solarzelle"), false);
            Emit(root.transform, "Leuchtturm Scheiben", pane, Forge.LoadMat("RoboGlas"), false);
            EmitGlow(root.transform, "Leuchtturm Glas", glass, Forge.LoadMat("Laternenglas"));
            EmitGlow(root.transform, "Leuchtturm Lampe", lamp, Forge.LoadMat("LeuchtturmLicht"));
            EmitGlow(root.transform, "Leuchtturm Fensterlicht", lit, Forge.LoadMat("LichtWarm"));
            EmitGlow(root.transform, "Leuchtturm Warnlicht", warn, Forge.LoadMat("LichtWarnRot"));

            // Das Feuer dreht sich noch
            var fire = Forge.Child(root.transform, "Leuchtfeuer", new Vector3(0, H + 2.7f, 0));
            var spin = fire.AddComponent<Spinner>();
            spin.degreesPerSecond = 22f;
            var beam = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
            {
                // zwei Lichtkegel als gekreuzte Flächen, zur Spitze hin ausblendend
                const float len = 620f;
                for (int k = 0; k < 2; k++)
                {
                    Vector3 side = k == 0 ? Vector3.up : Vector3.right;
                    Color near = new Color(1, 1, 1, 0.55f), far = new Color(1, 1, 1, 0f);
                    Vector3 a = side * 1.2f, b = side * 26f + Vector3.forward * s * len;
                    beam.QuadColored(-a, a, b, new Vector3(-b.x, -b.y, b.z), Vector3.up, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), near, near, far, far);
                    beam.QuadColored(new Vector3(-b.x, -b.y, b.z), b, a, -a, Vector3.down, new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0), far, far, near, near);
                }
                var spot = Forge.Child(fire.transform, "Strahler " + s, Vector3.zero, Quaternion.LookRotation(Vector3.forward * s + Vector3.down * 0.04f)).AddComponent<Light>();
                spot.type = LightType.Spot; spot.color = new Color(1f, 0.95f, 0.75f); spot.intensity = 9000f; spot.range = 520f; spot.spotAngle = 9f; spot.innerSpotAngle = 5f; spot.shadows = LightShadows.None;
            }
            EmitGlow(fire.transform, "Lichtkegel", beam, Forge.LoadMat("Lichtkegel"));
            PointLight(root.transform, "Lampenschein", new Vector3(0, H + 2.7f, 0), new Color(1f, 0.93f, 0.7f), 300f, 60f);
            PointLight(root.transform, "Fensterschein", hp + new Vector3(0, 2.4f, HD + 1.2f), new Color(1f, 0.75f, 0.45f), 30f, 14f);
            PointLight(root.transform, "Tuerschein", new Vector3(0, 5.2f, 10.2f), new Color(1f, 0.75f, 0.45f), 24f, 12f);
            MapMarker.Add(root, MarkerKind.Landmark, true, false);
        }
    }
}
