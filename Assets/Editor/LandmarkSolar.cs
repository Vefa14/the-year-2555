using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.World;
using Y2555.Minimap;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Das Sonnenkraftwerk in der Wüste: nachgeführte Spiegelträger mit Sockel, Antriebskopf, Drehrohr und Rippen; in der Mitte
    /// der Sammelturm mit Empfänger, Steigleitungen und Bühnen, daneben Speichertanks, Maschinenhaus und Umspannfeld.
    /// </summary>
    public static partial class LandmarkForge
    {
        class SolarParts
        {
            public MeshBuilder cells = new MeshBuilder(), rust = new MeshBuilder(), steel = new MeshBuilder(), concrete = new MeshBuilder(), white = new MeshBuilder();
            public MeshBuilder dark = new MeshBuilder(), hazard = new MeshBuilder(), lamp = new MeshBuilder(), warn = new MeshBuilder(), pane = new MeshBuilder(), fence = new MeshBuilder(), marks = new MeshBuilder();
            public SolarParts()
            {
                cells.color = new Color(0.25f, 1f, 0.5f, 0f); rust.color = new Color(0.3f, 1f, 0.8f, 0f); steel.color = new Color(0.25f, 1f, 0.6f, 0f);
                concrete.color = new Color(0.2f, 1f, 0.7f, 0.1f); white.color = new Color(0.3f, 1f, 0.7f, 0f); dark.color = new Color(0.2f, 1f, 0.6f, 0f);
                hazard.color = new Color(0.3f, 1f, 0.5f, 0f);
            }
        }

        /// <summary>Ein Spiegelträger. state: 0 steht, 1 verklemmt, 2 versunken, 3 gestürzt.</summary>
        static void Heliostat(SolarParts sp, Vector3 p, Quaternion aim, int state, float sink, float lean, ref Rng rng)
        {
            const float postH = 5.4f;
            var all = new[] { sp.cells, sp.rust, sp.steel, sp.concrete, sp.dark, sp.hazard };
            foreach (var mb in all) { mb.Push(); mb.Translate(p + Vector3.down * sink); mb.Rotate(lean, 0, lean * 0.6f); }
            sp.cells.Seed(rng.Value);
            float headY = postH + 0.35f;
            if (state == 3)
            {
                // gestürzt: Stumpf mit ausgefranstem Rand, der Kopf liegt daneben im Sand
                sp.concrete.Box(new Vector3(0, -0.7f, 0), new Vector3(2.4f, 2.5f, 2.4f), 0.08f);
                sp.rust.Cylinder(new Vector3(0, 0.5f, 0), 0.42f, 0.4f, 1.1f, 12, true, false);
                for (int q = 0; q < 6; q++)
                {
                    float a = q * Mathf.PI / 3f + rng.Range(-0.2f, 0.2f);
                    sp.rust.Push(); sp.rust.Translate(Mathf.Cos(a) * 0.38f, 1.55f, Mathf.Sin(a) * 0.38f); sp.rust.Rotate(rng.Range(-30f, 30f), -a * Mathf.Rad2Deg, rng.Range(-25f, 25f));
                    sp.rust.Box(new Vector3(0, 0.15f, 0), new Vector3(0.05f, rng.Range(0.3f, 0.7f), 0.3f));
                    sp.rust.Pop();
                }
                headY = 0.55f;
                foreach (var mb in all) mb.Translate(rng.Range(2f, 4f), 0, rng.Range(-2f, 2f));
            }
            else
            {
                // Fundament mit Ankerbolzen, Stütze mit Flansch, Wartungsklappe, Schaltkasten und Kabelrohr
                sp.concrete.Box(new Vector3(0, -0.7f, 0), new Vector3(2.4f, 2.5f, 2.4f), 0.08f);
                sp.rust.Cylinder(new Vector3(0, 0.55f, 0), 0.66f, 0.66f, 0.09f, 12);
                for (int q = 0; q < 8; q++) { float a = (q + 0.5f) * Mathf.PI / 4f; sp.steel.Cylinder(new Vector3(Mathf.Cos(a) * 0.55f, 0.6f, Mathf.Sin(a) * 0.55f), 0.035f, 0.035f, 0.12f, 6); }
                sp.rust.Cylinder(new Vector3(0, 0.6f, 0), 0.42f, 0.33f, postH - 0.6f, 12);
                RobotParts.Torus(sp.rust, new Vector3(0, postH * 0.55f, 0), Vector3.up, 0.39f, 0.03f, 12, 0);
                sp.dark.Box(new Vector3(0, 1.35f, 0.4f), new Vector3(0.4f, 0.6f, 0.08f), 0.02f);
                sp.steel.Box(new Vector3(0.52f, 1.5f, 0), new Vector3(0.28f, 0.75f, 0.5f), 0.03f);
                sp.hazard.Box(new Vector3(0.665f, 1.72f, 0), new Vector3(0.01f, 0.16f, 0.3f));
                sp.dark.Tube(new List<Vector3> { new Vector3(0.52f, 1.12f, 0), new Vector3(0.56f, 0.7f, 0.1f), new Vector3(0.9f, 0.56f, 0.5f), new Vector3(1.6f, 0.2f, 0.9f) }, 0.045f, 5, null, false);
                // Antriebskopf mit Drehkranz
                sp.rust.Box(new Vector3(0, postH, 0), new Vector3(1.0f, 0.9f, 1.3f), 0.1f);
                sp.steel.Cylinder(new Vector3(0, postH - 0.55f, 0), 0.5f, 0.5f, 0.14f, 14);
                for (int s = -1; s <= 1; s += 2)
                {
                    sp.steel.Push(); sp.steel.Translate(s * 0.5f, postH + 0.3f, 0); sp.steel.Rotate(0, 0, 90f);
                    sp.steel.Cylinder(new Vector3(0, -0.14f, 0), 0.52f, 0.52f, 0.28f, 16);
                    sp.steel.Pop();
                    // Stellzylinder
                    sp.steel.Tube(new List<Vector3> { new Vector3(s * 0.3f, postH - 1.6f, -0.3f), new Vector3(s * 0.3f, postH - 0.2f, -1.0f) }, 0.07f, 6, null, true);
                }
            }
            // Spiegelrahmen: Drehrohr, Rippen als Dreiecksbinder, Pfetten, sechs Felder in Wannen
            foreach (var mb in all) { mb.Translate(0, headY, 0); mb.Rotate(aim); }
            sp.steel.Push(); sp.steel.Rotate(0, 0, 90f); sp.steel.Cylinder(new Vector3(0, -7.6f, 0), 0.2f, 0.2f, 15.2f, 10); sp.steel.Pop();
            for (int q = -2; q <= 2; q++)
            {
                float x = q * 3.6f;
                sp.rust.Box(new Vector3(x, 0.16f, 0), new Vector3(0.12f, 0.1f, 9.2f));
                for (int s = -1; s <= 1; s += 2)
                {
                    sp.rust.Tube(new List<Vector3> { new Vector3(x, -0.42f, 0), new Vector3(x, 0.12f, s * 4.45f) }, 0.045f, 5, null, false);
                    sp.rust.Tube(new List<Vector3> { new Vector3(x, -0.42f, 0), new Vector3(x, 0.12f, s * 2.2f) }, 0.035f, 5, null, false);
                }
                sp.rust.Box(new Vector3(x, -0.2f, 0), new Vector3(0.1f, 0.5f, 0.3f));
            }
            for (int q = 0; q < 4; q++) sp.rust.Box(new Vector3(0, 0.23f, -3.45f + q * 2.3f), new Vector3(15.3f, 0.06f, 0.1f));
            for (int cx = 0; cx < 3; cx++)
            for (int cz = 0; cz < 2; cz++)
            {
                Vector3 c = new Vector3(-5.05f + cx * 5.05f, 0.29f, -2.3f + cz * 4.6f);
                sp.steel.Box(c, new Vector3(4.94f, 0.05f, 4.49f));
                if (rng.Chance(state == 0 ? 0.06f : 0.22f))
                {
                    // gesprungenes Feld: ein Rest hängt noch in der Wanne
                    if (rng.Chance(0.6f)) { sp.cells.Push(); sp.cells.Translate(c + new Vector3(rng.Range(-1f, 1f), 0.035f, rng.Range(-1f, 1f))); sp.cells.Rotate(rng.Range(-3f, 3f), rng.Range(0f, 90f), 0); sp.cells.Box(Vector3.zero, new Vector3(rng.Range(1.2f, 2.4f), 0.02f, rng.Range(1f, 2f))); sp.cells.Pop(); }
                    continue;
                }
                sp.cells.Box(c + Vector3.up * 0.035f, new Vector3(4.8f, 0.02f, 4.35f));
            }
            foreach (var mb in all) mb.Pop();
        }

        static void BuildSolarField(Transform parent)
        {
            Vector2 site = WorldMap.SolarFieldSite;
            float ground = WorldMap.Height(site.x, site.y);
            var root = Forge.Child(parent, "Solarfeld", new Vector3(site.x, ground, site.y), Quaternion.Euler(0, -14f, 0));
            var props = Forge.Child(root.transform, "Solarfeld Dinge").transform;
            var sp = new SolarParts();
            var rng = new Rng(7200);
            System.Func<Vector3, float> terrain = lp => { Vector3 w = root.transform.TransformPoint(lp); return WorldMap.Height(w.x, w.z) - ground; };
            Vector3 sun = new Vector3(-0.42f, 0.66f, -0.62f).normalized;
            Vector3 receiver = new Vector3(0, 52f, 0);
            int standing = 0;
            for (int ix = -5; ix <= 5; ix++)
            for (int iz = -4; iz <= 4; iz++)
            {
                // die Mitte bleibt frei für Turm, Tanks und Maschinenhaus
                if (Mathf.Abs(ix) <= 1 && Mathf.Abs(iz) <= 1) continue;
                if (rng.Chance(0.12f)) continue;
                Vector3 p = new Vector3(ix * 24f + rng.Range(-1f, 1f), 0, iz * 19f + rng.Range(-1f, 1f));
                p.y = terrain(p);
                float roll = rng.Value;
                int state = 0; float sink = 0f, lean = 0f;
                // der Spiegel halbiert den Winkel zwischen Sonne und Empfänger
                Vector3 n = (sun + (receiver - p).normalized).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, n).normalized;
                Quaternion aim = Quaternion.LookRotation(Vector3.Cross(right, n), n);
                if (roll < 0.15f) { state = 3; aim = Quaternion.Euler(rng.Range(-9f, 9f), rng.Range(0f, 360f), rng.Range(-7f, 7f)); }
                else if (roll < 0.33f) { state = 1; aim = Quaternion.Euler(rng.Range(-80f, 40f), rng.Range(-60f, 60f), 0); lean = rng.Range(-12f, 12f); }
                else if (roll < 0.43f) { state = 2; sink = rng.Range(2f, 4f); lean = rng.Range(-8f, 8f); }
                else standing++;
                Heliostat(sp, p, aim, state, sink, lean, ref rng);
            }

            // ---------------------------------------------------------------- Sammelturm
            var c = sp.concrete; var st = sp.steel; var dk = sp.dark;
            c.Lathe(new List<Vector2> { new Vector2(6.2f, -3f), new Vector2(5.8f, 0.6f), new Vector2(5.3f, 2.2f), new Vector2(3.7f, 14f), new Vector2(2.95f, 40f), new Vector2(2.95f, 46.4f) }, 24, true);
            for (float y = 4f; y < 46f; y += 3.6f)
            {
                float r = y < 14f ? Mathf.Lerp(5.3f, 3.7f, (y - 2.2f) / 11.8f) : Mathf.Lerp(3.7f, 2.95f, Mathf.Clamp01((y - 14f) / 26f));
                c.Cylinder(new Vector3(0, y, 0), r + 0.035f, r + 0.03f, 0.14f, 24, false, false);
            }
            // Tür im Turmfuß
            dk.Box(new Vector3(0, 1.7f, 5.52f), new Vector3(1.5f, 2.6f, 0.5f), 0.04f);
            sp.hazard.Box(new Vector3(0, 3.15f, 5.6f), new Vector3(1.8f, 0.22f, 0.4f), 0.02f);
            c.Box(new Vector3(0, 0.25f, 6.6f), new Vector3(2.6f, 0.5f, 2.2f), 0.04f);
            // Bühnen
            RingDeck(dk, new Vector3(0, 14f, 0), 3.7f, 1.3f);
            RingDeck(dk, new Vector3(0, 30f, 0), 3.26f, 1.2f);
            RingDeck(dk, new Vector3(0, 46.4f, 0), 2.95f, 2.2f);
            // Steigleitern in zwei Abschnitten
            {
                Vector3 d = new Vector3(Mathf.Cos(2.2f), 0, Mathf.Sin(2.2f));
                Vector3 s0 = (Vector3.up - d * ((5.3f - 3.7f) / 11.8f)).normalized, o0 = Vector3.Cross(Vector3.Cross(s0, d), s0).normalized;
                dk.Push(); dk.Translate(d * 5.25f + Vector3.up * 2.4f); dk.Rotate(Quaternion.LookRotation(o0, s0)); CageLadder(dk, Vector3.zero, Vector3.forward, 11.7f); dk.Pop();
                Vector3 s1 = (Vector3.up - d * ((3.7f - 2.95f) / 26f)).normalized, o1 = Vector3.Cross(Vector3.Cross(s1, d), s1).normalized;
                dk.Push(); dk.Translate(d * 3.72f + Vector3.up * 14.1f); dk.Rotate(Quaternion.LookRotation(o1, s1)); CageLadder(dk, Vector3.zero, Vector3.forward, 15.8f); dk.Pop();
                dk.Push(); dk.Translate(d * 3.27f + Vector3.up * 30.1f); dk.Rotate(Quaternion.LookRotation(o1, s1)); CageLadder(dk, Vector3.zero, Vector3.forward, 16.2f); dk.Pop();
            }
            // Steigleitungen: heißes und kaltes Salz, ummantelt, mit Schellen und Dehnungsbögen
            for (int s = -1; s <= 1; s += 2)
            {
                float a = -1.3f + s * 0.32f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var path = new List<Vector3> { d * 9.5f + Vector3.up * 1.1f, d * 6.6f + Vector3.up * 1.1f, d * 5.9f + Vector3.up * 2.6f };
                for (float y = 6f; y <= 46f; y += 4f)
                {
                    float r = y < 14f ? Mathf.Lerp(5.3f, 3.7f, (y - 2.2f) / 11.8f) : Mathf.Lerp(3.7f, 2.95f, Mathf.Clamp01((y - 14f) / 26f));
                    // Dehnungsbogen auf halber Höhe
                    float loop = Mathf.Abs(y - 26f) < 0.1f ? 0.9f : 0f;
                    path.Add(d * (r + 0.55f + loop) + Vector3.up * y);
                }
                path.Add(d * 2.3f + Vector3.up * 48.4f);
                sp.white.Tube(path, 0.34f, 10, null, true);
                for (int q = 3; q < path.Count - 1; q++)
                {
                    RobotParts.Torus(st, path[q], Vector3.up, 0.36f, 0.035f, 12, 0);
                    st.Tube(new List<Vector3> { path[q], path[q] - d * 0.6f }, 0.04f, 4, null, false);
                }
            }
            // Empfänger: Hitzeschilde, glühender Mantel hinter Rippen, Dachbühne mit Kranausleger und Warnlicht
            st.Cylinder(new Vector3(0, 46.9f, 0), 3.55f, 3.55f, 1.2f, 20);
            sp.lamp.Cylinder(new Vector3(0, 48.1f, 0), 3.15f, 3.15f, 7.5f, 20, false, false);
            for (int q = 0; q < 20; q++)
            {
                float a = q * Mathf.PI / 10f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                st.Push(); st.Translate(d * 3.2f + Vector3.up * 51.85f); st.Rotate(0, 90f - a * Mathf.Rad2Deg, 0); st.Box(Vector3.zero, new Vector3(0.09f, 7.5f, 0.22f)); st.Pop();
            }
            for (int q = 0; q < 3; q++) RobotParts.Torus(st, new Vector3(0, 49.6f + q * 2.2f, 0), Vector3.up, 3.3f, 0.05f, 24, 0);
            st.Cylinder(new Vector3(0, 55.6f, 0), 3.6f, 3.3f, 1.2f, 20);
            dk.Cylinder(new Vector3(0, 56.8f, 0), 4.2f, 4.2f, 0.16f, 20);
            RingRail(dk, new Vector3(0, 56.96f, 0), 4.1f, 1.2f, 16);
            dk.Box(new Vector3(0, 57.8f, 0), new Vector3(1.6f, 1.7f, 1.6f), 0.05f);
            // Kranausleger als Fachwerk
            {
                Vector3 a0 = new Vector3(0.6f, 58.7f, 0), a1 = new Vector3(8.2f, 60.4f, 0);
                for (int s = -1; s <= 1; s += 2) dk.Tube(new List<Vector3> { a0 + Vector3.forward * s * 0.35f, a1 + Vector3.forward * s * 0.12f }, 0.06f, 5, null, false);
                dk.Tube(new List<Vector3> { a0 + Vector3.up * 0.9f, a1 + Vector3.up * 0.15f }, 0.06f, 5, null, false);
                for (int q = 0; q < 8; q++)
                {
                    float t0 = q / 8f, t1 = (q + 1) / 8f;
                    int s = q % 2 == 0 ? 1 : -1;
                    dk.Tube(new List<Vector3> { Vector3.Lerp(a0 + Vector3.up * 0.9f, a1 + Vector3.up * 0.15f, t0), Vector3.Lerp(a0 + Vector3.forward * s * 0.35f, a1 + Vector3.forward * s * 0.12f, t1) }, 0.03f, 4, null, false);
                    dk.Tube(new List<Vector3> { Vector3.Lerp(a0 + Vector3.forward * s * 0.35f, a1 + Vector3.forward * s * 0.12f, t1), Vector3.Lerp(a0 + Vector3.up * 0.9f, a1 + Vector3.up * 0.15f, t1) }, 0.03f, 4, null, false);
                }
                dk.Tube(new List<Vector3> { a1, a1 + Vector3.down * 9f }, 0.03f, 4, null, false);
                dk.Box(a1 + Vector3.down * 9.3f, new Vector3(0.4f, 0.6f, 0.25f), 0.05f);
            }
            dk.Cylinder(new Vector3(-1.2f, 58.6f, -1.2f), 0.05f, 0.03f, 3.4f, 6);
            sp.warn.Sphere(new Vector3(-1.2f, 62.1f, -1.2f), Vector3.one * 0.2f, 8, 6);

            // ---------------------------------------------------------------- Speichertanks
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 tp = new Vector3(-13.5f, 0, s * 9.5f - 2f);
                tp.y = terrain(tp) - 0.2f;
                c.Cylinder(tp + Vector3.down * 2.5f, 6.5f, 6.3f, 3f, 24);
                sp.white.Cylinder(tp + Vector3.up * 0.5f, 5.6f, 5.6f, 8f, 28);
                sp.white.Sphere(tp + Vector3.up * 8.5f, new Vector3(5.6f, 1.3f, 5.6f), 28, 6);
                for (int q = 0; q < 5; q++) RobotParts.Torus(st, tp + Vector3.up * (0.9f + q * 1.9f), Vector3.up, 5.63f, 0.06f, 28, 0);
                RingRail(dk, tp + Vector3.up * 8.5f, 5.3f, 1.1f, 20);
                CageLadder(dk, tp + new Vector3(0, 0.5f, s * 5.6f), Vector3.forward * s, 8.3f);
                // Rohranschluss mit Schieber
                Vector3 n0 = tp + new Vector3(5.6f, 1.6f, 0);
                st.Tube(new List<Vector3> { n0, n0 + Vector3.right * 1.6f, n0 + new Vector3(2.6f, -0.5f, -s * 1.2f) }, 0.3f, 10, null, true);
                st.Cylinder(n0 + new Vector3(0.8f, 0.3f, 0), 0.07f, 0.07f, 0.9f, 6);
                RobotParts.Torus(sp.hazard, n0 + new Vector3(0.8f, 1.2f, 0), Vector3.up, 0.32f, 0.035f, 12, 0);
                RobotParts.Decal(sp.marks, tp + new Vector3(Mathf.Cos(0.9f) * 5.62f, 5.2f, s * Mathf.Sin(0.9f) * 5.62f), new Vector3(Mathf.Cos(0.9f), 0, s * Mathf.Sin(0.9f)), Vector3.up, 1.1f, "ACHTUNG", new Color(0.75f, 0.1f, 0.06f));
                // Mannloch
                dk.Push(); dk.Translate(tp + new Vector3(0, 1.3f, -s * 5.6f)); dk.Rotate(s * 90f, 0, 0); dk.Cylinder(Vector3.zero, 0.45f, 0.45f, 0.12f, 14);
                for (int q = 0; q < 10; q++) { float a = q * Mathf.PI / 5f; dk.Cylinder(new Vector3(Mathf.Cos(a) * 0.38f, 0.12f, Mathf.Sin(a) * 0.38f), 0.03f, 0.03f, 0.04f, 5); }
                dk.Pop();
            }

            // ---------------------------------------------------------------- Maschinenhaus
            {
                Vector3 hp = new Vector3(15f, 0, -7f);
                hp.y = terrain(hp) - 0.15f;
                c.Box(hp + Vector3.down * 1.4f, new Vector3(17f, 3f, 10f), 0.1f);
                c.Box(hp + Vector3.up * 3.2f, new Vector3(16f, 6.4f, 9f), 0.06f);
                // Wandpfeiler
                for (int q = 0; q < 5; q++) for (int s = -1; s <= 1; s += 2) c.Box(hp + new Vector3(-8f + q * 4f, 3.2f, s * 4.55f), new Vector3(0.5f, 6.4f, 0.22f), 0.04f);
                // Pultdach mit Aufkantung, Lüfter, Abgasrohre
                st.Push(); st.Translate(hp + Vector3.up * 6.75f); st.Rotate(3.5f, 0, 0); st.Box(Vector3.zero, new Vector3(16.8f, 0.24f, 9.8f), 0.04f);
                for (float x = -8f; x <= 8.01f; x += 1f) st.Box(new Vector3(x, 0.15f, 0), new Vector3(0.06f, 0.08f, 9.8f));
                st.Pop();
                for (int q = 0; q < 4; q++)
                {
                    Vector3 v = hp + new Vector3(-5.4f + q * 3.6f, 6.9f, 1.2f);
                    dk.Cylinder(v, 0.7f, 0.7f, 0.6f, 14);
                    dk.Cylinder(v + Vector3.up * 0.75f, 0.9f, 0.5f, 0.22f, 14);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    sp.rust.Cylinder(hp + new Vector3(s * 6.6f, 6.6f, -3f), 0.3f, 0.3f, 4.6f, 10);
                    sp.rust.Cylinder(hp + new Vector3(s * 6.6f, 11.2f, -3f), 0.44f, 0.36f, 0.3f, 10);
                }
                // Rolltor, Tür, Fensterband
                dk.Box(hp + new Vector3(-3f, 2.1f, 4.52f), new Vector3(4.4f, 4.2f, 0.16f), 0.02f);
                for (int q = 0; q < 10; q++) dk.Box(hp + new Vector3(-3f, 0.3f + q * 0.42f, 4.61f), new Vector3(4.3f, 0.06f, 0.04f));
                sp.hazard.Box(hp + new Vector3(-3f, 4.35f, 4.55f), new Vector3(4.8f, 0.3f, 0.2f), 0.02f);
                dk.Box(hp + new Vector3(3.2f, 1.1f, 4.52f), new Vector3(1.1f, 2.2f, 0.12f), 0.02f);
                for (int q = 0; q < 5; q++)
                {
                    dk.Box(hp + new Vector3(1.4f + q * 1.35f, 4.9f, 4.52f), new Vector3(1.25f, 0.9f, 0.12f), 0.02f);
                    sp.pane.Box(hp + new Vector3(1.4f + q * 1.35f, 4.9f, 4.57f), new Vector3(1.08f, 0.72f, 0.05f));
                }
                sp.lamp.Box(hp + new Vector3(-3f, 4.75f, 4.72f), new Vector3(0.6f, 0.14f, 0.12f));
                // Rohrbrücke vom Turm zum Maschinenhaus
                for (int q = 0; q < 3; q++)
                {
                    Vector3 b = new Vector3(6.6f + q * 2.6f, 0, -6.4f + q * 0.3f);
                    b.y = terrain(b);
                    st.Box(b + Vector3.up * 1.5f, new Vector3(0.16f, 3.2f, 0.16f));
                    st.Box(b + Vector3.up * 3.05f, new Vector3(0.2f, 0.14f, 2.2f));
                }
                for (int s = -1; s <= 1; s += 2)
                    sp.white.Tube(new List<Vector3> { new Vector3(4.4f, 2.6f, -5.6f + s * 0.6f), new Vector3(5.8f, 3.4f, -6.3f + s * 0.6f), new Vector3(hp.x - 8.4f, 3.4f, hp.z + 0.6f + s * 0.6f), new Vector3(hp.x - 7.9f, 3.4f, hp.z + 0.6f + s * 0.6f) }, 0.3f, 10, null, true);
                // Kühler neben dem Haus
                for (int q = 0; q < 2; q++)
                {
                    Vector3 k = hp + new Vector3(10.6f, 0, -2.6f + q * 4.4f);
                    k.y = terrain(k);
                    st.Box(k + Vector3.up * 1.3f, new Vector3(3.6f, 2.2f, 3.6f), 0.08f);
                    dk.Cylinder(k + Vector3.up * 2.4f, 1.5f, 1.5f, 0.35f, 18);
                    for (int f = 0; f < 6; f++) { dk.Push(); dk.Translate(k + Vector3.up * 2.8f); dk.Rotate(0, f * 60f, 14f); dk.Box(new Vector3(0.75f, 0, 0), new Vector3(1.3f, 0.03f, 0.34f)); dk.Pop(); }
                    for (int f = 0; f < 4; f++) st.Cylinder(k + new Vector3((f % 2 == 0 ? -1.6f : 1.6f), -0.4f, (f < 2 ? -1.6f : 1.6f)), 0.09f, 0.09f, 0.7f, 6);
                }
            }

            // ---------------------------------------------------------------- Umspannfeld mit Zaun
            {
                Vector3 up = new Vector3(13f, 0, 12f);
                up.y = terrain(up);
                c.Box(up + Vector3.down * 0.6f, new Vector3(13f, 1.4f, 9f), 0.05f);
                for (int q = 0; q < 2; q++)
                {
                    Vector3 t = up + new Vector3(-3f + q * 6f, 0.1f, 0);
                    st.Box(t + Vector3.up * 1.3f, new Vector3(2.6f, 2.4f, 1.8f), 0.08f);
                    for (int f = 0; f < 9; f++) for (int s = -1; s <= 1; s += 2) st.Box(t + new Vector3(-1.04f + f * 0.26f, 1.2f, s * 1.14f), new Vector3(0.05f, 1.9f, 0.5f));
                    st.Cylinder(t + new Vector3(0.9f, 2.5f, 0), 0.32f, 0.32f, 0.9f, 10);
                    for (int i = 0; i < 3; i++)
                    {
                        // Durchführungen: Isolatoren mit Schirmen
                        Vector3 b = t + new Vector3(-0.8f + i * 0.5f, 2.5f, 0);
                        sp.rust.Cylinder(b, 0.07f, 0.05f, 1.3f, 8);
                        for (int d = 0; d < 6; d++) sp.rust.Cylinder(b + Vector3.up * (0.15f + d * 0.18f), 0.17f, 0.08f, 0.07f, 10);
                    }
                    RobotParts.Decal(sp.marks, t + new Vector3(0, 1.5f, 0.905f), Vector3.forward, Vector3.up, 0.34f, "400 V", new Color(0.9f, 0.75f, 0.1f));
                }
                // Portal mit Sammelschienen
                for (int s = -1; s <= 1; s += 2)
                {
                    st.Box(up + new Vector3(s * 6f, 3.3f, -3.4f), new Vector3(0.22f, 6.4f, 0.22f));
                    for (int q = 0; q < 6; q++) st.Tube(new List<Vector3> { up + new Vector3(s * 6f - 0.3f, 0.3f + q, -3.4f), up + new Vector3(s * 6f + 0.3f, 1.3f + q, -3.4f) }, 0.025f, 4, null, false);
                }
                st.Box(up + new Vector3(0, 6.5f, -3.4f), new Vector3(12.4f, 0.26f, 0.26f));
                for (int i = 0; i < 3; i++)
                {
                    Vector3 b = up + new Vector3(-4f + i * 4f, 6.35f, -3.4f);
                    for (int d = 0; d < 5; d++) sp.rust.Cylinder(b + Vector3.down * (0.2f + d * 0.2f), 0.06f, 0.16f, 0.08f, 10);
                    dk.Tube(new List<Vector3> { b + Vector3.down * 1.25f, b + new Vector3(0.3f, -2.2f, 1.4f), up + new Vector3(-3f + (i % 2) * 6f - 0.8f + i * 0.25f, 3.9f, 0.1f) }, 0.025f, 4, null, false);
                }
                // Maschendrahtzaun mit Pfosten und Stacheldrahtauslegern
                Vector2[] ring = { new Vector2(-7.5f, -5.5f), new Vector2(7.5f, -5.5f), new Vector2(7.5f, 5.5f), new Vector2(-7.5f, 5.5f), new Vector2(-7.5f, -5.5f) };
                for (int i = 0; i < 4; i++)
                {
                    Vector2 a2 = ring[i], b2 = ring[i + 1];
                    int n = Mathf.RoundToInt(Vector2.Distance(a2, b2) / 2.5f);
                    for (int q = 0; q < n; q++)
                    {
                        Vector3 a = up + new Vector3(Mathf.Lerp(a2.x, b2.x, (float)q / n), 0.1f, Mathf.Lerp(a2.y, b2.y, (float)q / n));
                        Vector3 b = up + new Vector3(Mathf.Lerp(a2.x, b2.x, (q + 1f) / n), 0.1f, Mathf.Lerp(a2.y, b2.y, (q + 1f) / n));
                        st.Cylinder(a, 0.04f, 0.04f, 2.5f, 6);
                        // Tor: ein Feld der Vorderseite steht offen
                        if (i == 2 && q == n / 2) continue;
                        float len = Vector3.Distance(a, b);
                        sp.fence.Quad(a, a + Vector3.up * 2.3f, b + Vector3.up * 2.3f, b, Vector3.Cross(Vector3.up, b - a).normalized, new Vector2(0, 0), new Vector2(0, 2.3f), new Vector2(len, 2.3f), new Vector2(len, 0));
                        sp.fence.Quad(b, b + Vector3.up * 2.3f, a + Vector3.up * 2.3f, a, -Vector3.Cross(Vector3.up, b - a).normalized, new Vector2(len, 0), new Vector2(len, 2.3f), new Vector2(0, 2.3f), new Vector2(0, 0));
                        st.Tube(new List<Vector3> { a + Vector3.up * 2.3f, b + Vector3.up * 2.3f }, 0.02f, 4, null, false);
                    }
                }
            }

            // Kabelkanäle: Betondeckel in vier Strängen hinaus ins Feld
            for (int line = 0; line < 4; line++)
            {
                float a = line * Mathf.PI * 0.5f + 0.5f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (float r = 9f; r < 96f; r += 1.32f)
                {
                    if (rng.Chance(0.07f)) continue;
                    Vector3 p = d * r;
                    p.y = terrain(p) + 0.04f;
                    c.Push(); c.Translate(p); c.Rotate(rng.Range(-2f, 2f), 90f - a * Mathf.Rad2Deg + rng.Range(-3f, 3f), rng.Range(-2f, 2f));
                    c.Box(Vector3.zero, new Vector3(0.95f, 0.12f, 1.26f), 0.02f);
                    c.Pop();
                }
            }

            // Requisiten am Turmfuß
            {
                Vector3[] spots = { new Vector3(3.6f, 0, 8.4f), new Vector3(5f, 0, 8.9f), new Vector3(-3.5f, 0, 8f), new Vector3(-5.2f, 0, 7.2f), new Vector3(2.2f, 0, 10.4f), new Vector3(7.6f, 0, 3.8f) };
                string[] kinds = { "Fass", "Fass", "Holzkiste", "Kanister", "Altreifen", "Schaltkasten" };
                for (int i = 0; i < spots.Length; i++)
                {
                    Vector3 p = spots[i]; p.y = terrain(p);
                    PropAt(props, kinds[i], p, rng.Range(0f, 360f), ref rng);
                }
                Vector3 g = new Vector3(-6.5f, 0, -8f); g.y = terrain(g);
                PropAt(props, "Generator", g, 40f, ref rng);
                Vector3 w = new Vector3(22f, 0, 3f); w.y = terrain(w);
                PropAt(props, "Wagen unter Plane", w, 110f, ref rng);
            }

            Emit(root.transform, "Solarfeld Gestelle", sp.rust, Forge.LoadMat("Rost"));
            Emit(root.transform, "Solarfeld Stahl", sp.steel, Forge.LoadMat("Stahl"));
            Emit(root.transform, "Solarfeld Dunkelstahl", sp.dark, Forge.LoadMat("StahlDunkel"));
            Emit(root.transform, "Solarfeld Beton", sp.concrete, Forge.LoadMat("Beton"));
            Emit(root.transform, "Solarfeld Tanks", sp.white, Forge.LoadMat("LackWeiss"));
            Emit(root.transform, "Solarfeld Warnfarbe", sp.hazard, Forge.LoadMat("Warnlack"), false);
            Emit(root.transform, "Solarfeld Zellen", sp.cells, Forge.LoadMat("Solarzelle"), false);
            Emit(root.transform, "Solarfeld Scheiben", sp.pane, Forge.LoadMat("RoboGlas"), false);
            Emit(root.transform, "Solarfeld Zaun", sp.fence, Forge.LoadMat("Maschendraht"), false);
            if (sp.marks.VertexCount > 0) EmitGlow(root.transform, "Solarfeld Schrift", sp.marks, Forge.LoadMat("RoboSchrift"));
            EmitGlow(root.transform, "Solarfeld Sammler", sp.lamp, Forge.LoadMat("LichtFlut"));
            EmitGlow(root.transform, "Solarfeld Warnlicht", sp.warn, Forge.LoadMat("LichtWarnRot"));
            PointLight(root.transform, "Sammlerlicht", new Vector3(0, 55f, 0), new Color(1f, 0.9f, 0.7f), 420f, 120f);
            MapMarker.Add(root, MarkerKind.Landmark, true, false);
            Forge.Log($"Solarfeld: {standing} Spiegel stehen noch");
        }
    }
}
