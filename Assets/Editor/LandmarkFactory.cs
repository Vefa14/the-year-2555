using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Ausbau der Fabriken auf Augenhöhe: Stahlrahmen vor den Hallenwänden, Schiebetore mit Warnanstrich, Rohrbrücken,
    /// Leitern, Wandlüfter, Sockel, Tanklager, Stacheldraht, Bühnen an den Schornsteinen, Beschriftung, Lagergut im Hof.
    /// </summary>
    public static partial class LandmarkForge
    {
        class FactoryParts
        {
            public MeshBuilder concrete = new MeshBuilder(), steel = new MeshBuilder(), rust = new MeshBuilder(), hazard = new MeshBuilder(), pipe = new MeshBuilder(), tank = new MeshBuilder(), brick = new MeshBuilder();
            public MeshBuilder lamp = new MeshBuilder(), marks = new MeshBuilder(), blue = new MeshBuilder(), red = new MeshBuilder(), melt = new MeshBuilder();
            public readonly List<Vector3> hallLights = new List<Vector3>();
            public Transform props;
            public FactoryParts()
            {
                concrete.color = new Color(0.2f, 1f, 0.6f, 0.15f); steel.color = new Color(0.25f, 1f, 0.6f, 0f); rust.color = new Color(0.4f, 1f, 0.8f, 0f);
                hazard.color = new Color(0.3f, 1f, 0.5f, 0f); pipe.color = new Color(0.3f, 1f, 0.6f, 0f); tank.color = new Color(0.3f, 1f, 0.7f, 0.05f); brick.color = new Color(0.2f, 1f, 0.7f, 0.1f);
                blue.color = new Color(0.3f, 1f, 0.7f, 0f); red.color = new Color(0.3f, 1f, 0.7f, 0f);
            }
        }

        static void FactoryProp(FactoryParts fp, string prefix, Vector3 pos, float yaw, ref Rng rng, float scale = 1f)
        {
            var list = PropForge.LoadAll(prefix);
            if (list == null || list.Count == 0) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(list[rng.Range(0, list.Count)], fp.props);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * scale;
        }

        /// <summary>Steigleiter mit Rückenschutz an einer Wand; normal zeigt von der Wand weg.</summary>
        static void CageLadder(MeshBuilder mb, Vector3 foot, Vector3 normal, float height)
        {
            Vector3 side = Vector3.Cross(Vector3.up, normal).normalized;
            Vector3 b = foot + normal * 0.35f;
            for (int s = -1; s <= 1; s += 2) mb.Box(b + side * s * 0.3f + Vector3.up * height * 0.5f, new Vector3(0.07f, height, 0.07f));
            for (float y = 0.4f; y < height; y += 0.32f) mb.Tube(new List<Vector3> { b + side * 0.3f + Vector3.up * y, b - side * 0.3f + Vector3.up * y }, 0.02f, 4, null, false);
            for (float y = 2.6f; y < height; y += 1.1f)
            {
                var hoop = new List<Vector3>();
                for (int i = 0; i <= 8; i++)
                {
                    float a = i * Mathf.PI / 8f;
                    hoop.Add(b + side * Mathf.Cos(a) * 0.42f + normal * Mathf.Sin(a) * 0.7f + Vector3.up * y);
                }
                mb.Tube(hoop, 0.022f, 4, null, false);
            }
            for (int i = 1; i < 8; i += 2)
            {
                float a = i * Mathf.PI / 8f;
                Vector3 o = side * Mathf.Cos(a) * 0.42f + normal * Mathf.Sin(a) * 0.7f;
                mb.Box(b + o + Vector3.up * (2.6f + (height - 2.6f) * 0.5f), new Vector3(0.03f, height - 2.6f, 0.03f));
            }
            for (float y = 3f; y < height; y += 6f) mb.Box(foot + normal * 0.17f + Vector3.up * y, new Vector3(0.7f, 0.06f, 0.36f));
        }

        /// <summary>Rundbühne mit Geländer um einen Schornstein oder Tank.</summary>
        static void RingDeck(MeshBuilder mb, Vector3 center, float inner, float width)
        {
            float outer = inner + width;
            mb.Cylinder(center + Vector3.down * 0.12f, outer, outer, 0.12f, 20);
            RobotParts.Torus(mb, center + Vector3.up * 1.1f, Vector3.up, outer - 0.05f, 0.035f, 24, 0);
            RobotParts.Torus(mb, center + Vector3.up * 0.55f, Vector3.up, outer - 0.05f, 0.025f, 24, 0);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                mb.Box(center + d * (outer - 0.05f) + Vector3.up * 0.55f, new Vector3(0.05f, 1.1f, 0.05f));
                mb.Tube(new List<Vector3> { center + d * inner + Vector3.down * 1.4f, center + d * (outer - 0.1f) + Vector3.down * 0.1f }, 0.05f, 4, null, false);
            }
        }

        /// <summary>Halleninneres: Dachbinder, Kranbahn mit Laufkatze, Laufsteg, Ofenbühnen mit Beschickung, Schmelzrinnen, Leitstand, Hallenlampen.</summary>
        static void FactoryInterior(FactoryParts fp, float k, ref Rng rng)
        {
            float hw = 62f * k, hd = 40f * k, hh = 36f * k;
            Vector3 hall = new Vector3(0, 0, -20f * k);
            // Hallenboden: Betonplatte in Feldern mit Dehnfugen
            {
                int fx = 8, fz = 6;
                float sx = (hw * 2f - 3.4f) / fx, sz = (hd * 2f - 3.4f) / fz;
                for (int ix = 0; ix < fx; ix++)
                    for (int iz = 0; iz < fz; iz++)
                        fp.concrete.Box(hall + new Vector3(-hw + 1.7f + (ix + 0.5f) * sx, 0.2f + ((ix + iz) % 3) * 0.012f, -hd + 1.7f + (iz + 0.5f) * sz), new Vector3(sx - 0.07f, 0.1f, sz - 0.07f));
            }
            // Dachbinder: Fachwerkträger quer über die Halle
            int trusses = 7;
            for (int i = 0; i < trusses; i++)
            {
                float z = hall.z + Mathf.Lerp(-hd + 5f, hd - 5f, (float)i / (trusses - 1));
                float y0 = hh - 5.5f * k, y1 = hh - 1.2f;
                fp.steel.Box(new Vector3(0, y0, z), new Vector3(hw * 2f - 3f, 0.6f, 0.6f));
                fp.steel.Box(new Vector3(0, y1, z), new Vector3(hw * 2f - 3f, 0.5f, 0.5f));
                int bays = 14;
                for (int b = 0; b < bays; b++)
                {
                    float xa = Mathf.Lerp(-hw + 2f, hw - 2f, (float)b / bays), xb = Mathf.Lerp(-hw + 2f, hw - 2f, (float)(b + 1) / bays);
                    fp.steel.Tube(new List<Vector3> { new Vector3(xa, b % 2 == 0 ? y0 : y1, z), new Vector3(xb, b % 2 == 0 ? y1 : y0, z) }, 0.16f, 5, null, false);
                }
                // Hallenlampen: Glocken an Pendeln
                for (int l = -2; l <= 2; l++)
                {
                    if (i % 2 == 1) continue;
                    Vector3 lp = new Vector3(l * hw * 0.36f, y0 - 3.5f, z);
                    fp.steel.Cylinder(lp, 0.05f, 0.05f, 3.5f, 5);
                    fp.steel.Cylinder(lp + Vector3.down * 0.9f, 1.3f, 0.3f, 0.9f, 12);
                    fp.lamp.Cylinder(lp + Vector3.down * 0.95f, 1.1f, 1.1f, 0.06f, 12);
                    if (l != -2 && l != 2 && i % 4 == 0) fp.hallLights.Add(lp + Vector3.down * 2.5f);
                }
            }
            // Kranbahn: Schienen auf Konsolen entlang der Längswände, Brücke mit Laufkatze und Haken über den Öfen
            float railY = hh * 0.66f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                fp.steel.Box(new Vector3(sx * (hw - 4f), railY, hall.z), new Vector3(1.2f, 1.6f, hd * 2f - 6f), 0.08f);
                for (int c = 0; c <= 8; c++)
                {
                    float z = hall.z + Mathf.Lerp(-hd + 4f, hd - 4f, c / 8f);
                    fp.steel.Box(new Vector3(sx * (hw - 2.8f), railY - 2f, z), new Vector3(2.6f, 2.4f, 0.8f), 0.06f);
                    fp.steel.Tube(new List<Vector3> { new Vector3(sx * (hw - 1.6f), railY - 6.5f, z), new Vector3(sx * (hw - 4f), railY - 1f, z) }, 0.2f, 5, null, false);
                }
            }
            float bridgeZ = hall.z - hd * 0.45f + rng.Range(4f, 12f);
            for (int g = -1; g <= 1; g += 2) fp.hazard.Box(new Vector3(0, railY + 1.8f, bridgeZ + g * 2.2f), new Vector3(hw * 2f - 8f, 2.2f, 0.7f), 0.06f);
            for (int sx = -1; sx <= 1; sx += 2) fp.steel.Box(new Vector3(sx * (hw - 4.4f), railY + 1.4f, bridgeZ), new Vector3(2.2f, 2.6f, 6.4f), 0.1f);
            float trolleyX = rng.Range(-hw * 0.5f, hw * 0.5f);
            fp.steel.Box(new Vector3(trolleyX, railY + 3.4f, bridgeZ), new Vector3(5f, 2f, 5.4f), 0.12f);
            for (int c = -1; c <= 1; c += 2) fp.steel.Cylinder(new Vector3(trolleyX + c * 0.5f, railY - 12f, bridgeZ), 0.09f, 0.09f, 14.4f, 5);
            fp.steel.Box(new Vector3(trolleyX, railY - 12.6f, bridgeZ), new Vector3(2.4f, 1.4f, 1.4f), 0.2f);
            fp.steel.Tube(new List<Vector3> { new Vector3(trolleyX, railY - 13.2f, bridgeZ), new Vector3(trolleyX, railY - 15f, bridgeZ), new Vector3(trolleyX + 0.9f, railY - 16f, bridgeZ), new Vector3(trolleyX + 1.3f, railY - 15f, bridgeZ) }, 0.26f, 7, null, true);
            // Laufsteg an der Rückwand mit Geländer und Treppe
            float walkY = 12f * k, walkZ = hall.z - hd + 3.2f;
            fp.steel.Box(new Vector3(0, walkY, walkZ), new Vector3(hw * 2f - 10f, 0.2f, 2.6f));
            for (float x = -hw + 6f; x <= hw - 6f; x += 6f)
            {
                fp.steel.Box(new Vector3(x, walkY + 0.6f, walkZ + 1.25f), new Vector3(0.08f, 1.2f, 0.08f));
                fp.steel.Tube(new List<Vector3> { new Vector3(x, walkY - 0.1f, walkZ - 1.1f), new Vector3(x, walkY - 3f, walkZ - 2.6f) }, 0.12f, 5, null, false);
            }
            fp.steel.Box(new Vector3(0, walkY + 1.2f, walkZ + 1.25f), new Vector3(hw * 2f - 10f, 0.08f, 0.08f));
            fp.steel.Box(new Vector3(0, walkY + 0.65f, walkZ + 1.25f), new Vector3(hw * 2f - 10f, 0.05f, 0.05f));
            {
                Vector3 a = new Vector3(hw - 9f, walkY, walkZ + 1.6f), b = new Vector3(hw - 9f, 0.2f, walkZ + 1.6f + walkY * 1.25f);
                int steps = Mathf.RoundToInt(walkY / 0.25f);
                for (int st = 0; st < steps; st++) fp.steel.Box(Vector3.Lerp(a, b, (st + 0.5f) / steps), new Vector3(2f, 0.06f, 0.34f));
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    fp.steel.Tube(new List<Vector3> { a + new Vector3(sx, 1.1f, 0), b + new Vector3(sx, 1.1f, 0) }, 0.04f, 5, null, false);
                    fp.steel.Tube(new List<Vector3> { a + new Vector3(sx, -0.15f, 0), b + new Vector3(sx, -0.15f, 0) }, 0.1f, 5, null, false);
                }
            }
            // Öfen: Bühne, Beschickungsrohr vom Dach, Abstich mit Rinne zum Band
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = hall + new Vector3(Mathf.Lerp(-hw + 12f, hw - 12f, i / 4f), 0, -hd * 0.45f);
                RingDeck(fp.steel, p + Vector3.up * 9f * k, 5.4f * k, 1.6f);
                fp.pipe.Tube(new List<Vector3> { p + Vector3.up * 16f * k, p + Vector3.up * (hh - 7f * k), p + new Vector3(0, hh - 5f * k, -4f) }, 1.3f * k, 10, null, true);
                for (int b = 0; b < 3; b++) fp.steel.Cylinder(p + Vector3.up * (3f + b * 5f) * k, 6.1f * k - b * 0.45f * k, 6.05f * k - b * 0.45f * k, 0.5f, 14, false, false);
                fp.hazard.Cylinder(p + Vector3.up * 0.6f, 6.4f * k, 6.3f * k, 1.2f, 14, false, false);
                // Abstichloch und Rinne
                Vector3 tap = p + new Vector3(0, 2.2f, 5.6f * k);
                fp.steel.Box(tap, new Vector3(2.2f, 1.6f, 1.2f), 0.1f);
                fp.melt.Box(tap + new Vector3(0, 0, 0.62f), new Vector3(1.2f, 0.8f, 0.05f));
                Vector3 end = hall + new Vector3(p.x * 0.18f, 0.5f, -hd + 16f);
                float len = Vector3.Distance(tap, end);
                var cq = Quaternion.LookRotation((end - tap).normalized, Vector3.up);
                fp.concrete.Push(); fp.concrete.Translate((tap + end) * 0.5f + Vector3.down * 0.5f); fp.concrete.Rotate(cq);
                fp.concrete.Box(new Vector3(-0.8f, 0, 0), new Vector3(0.4f, 0.9f, len));
                fp.concrete.Box(new Vector3(0.8f, 0, 0), new Vector3(0.4f, 0.9f, len));
                fp.concrete.Box(new Vector3(0, -0.3f, 0), new Vector3(1.4f, 0.3f, len));
                fp.concrete.Pop();
                fp.melt.Push(); fp.melt.Translate((tap + end) * 0.5f + Vector3.down * 0.42f); fp.melt.Rotate(cq);
                fp.melt.Box(Vector3.zero, new Vector3(1.1f, 0.12f, len));
                fp.melt.Pop();
            }
            // Leitstand auf Stelzen mit Fensterband
            {
                Vector3 c = hall + new Vector3(-hw + 14f, 8f * k, hd - 12f);
                fp.steel.Box(c, new Vector3(10f, 4.6f, 7f), 0.15f);
                fp.lamp.Box(c + new Vector3(0, 0.5f, -3.52f), new Vector3(8.4f, 1.5f, 0.06f));
                fp.lamp.Box(c + new Vector3(5.02f, 0.5f, 0), new Vector3(0.06f, 1.5f, 5.4f));
                for (int q = 0; q < 4; q++) fp.steel.Box(c + new Vector3((q % 2 == 0 ? -1 : 1) * 4.4f, -c.y * 0.5f - 1.1f, (q / 2 == 0 ? -1 : 1) * 3f), new Vector3(0.4f, c.y - 2.3f, 0.4f));
                CageLadder(fp.steel, new Vector3(c.x + 5.3f, 0, c.z + 2f), Vector3.right, c.y - 2.3f);
            }
            // Bodenmarkierung: Fahrwege mit Warnstreifen
            for (int sx = -1; sx <= 1; sx += 2) fp.hazard.Box(hall + new Vector3(sx * 9f, 0.24f, 6f), new Vector3(0.5f, 0.02f, hd * 1.5f));
            // Halbzeug und Formkästen an den Wänden
            // nur entlang der Längswände: die Hallenmitte bleibt frei (Kampfplatz, Fahrwege, Sicht)
            for (int i = 0; i < 12; i++)
            {
                float x = (rng.Chance(0.5f) ? -1f : 1f) * (hw - rng.Range(5f, 9f));
                Vector3 p = hall + new Vector3(x, 0.2f, rng.Range(-hd * 0.2f, hd - 8f));
                int stack = rng.Range(1, 3);
                for (int st = 0; st < stack; st++)
                {
                    fp.rust.Push(); fp.rust.Translate(p + Vector3.up * (0.6f + st * 1.25f)); fp.rust.Rotate(0, rng.Range(-8f, 8f), 0);
                    fp.rust.Box(Vector3.zero, new Vector3(4.2f, 1.2f, 2.4f), 0.06f);
                    fp.rust.Pop();
                }
            }
        }

        static void FactoryDress(Transform root, int index, float k, bool major, List<Vector3> stackFeet, List<float> stackRadius, List<float> stackHeight, ref Rng rng)
        {
            var fp = new FactoryParts { props = Forge.Child(root, "Lagergut").transform };
            float hw = 62f * k, hd = 40f * k, hh = 36f * k;
            Vector3 hall = new Vector3(0, 0, -20f * k);
            float gateW = 22f * k, gateH = 17f * k;
            float front = hall.z + hd + 1.5f;

            // ---------------- Sockel und Stahlrahmen vor den Hallenwänden
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side % 2 == 0;
                float len = alongX ? hw * 2f : hd * 2f;
                Vector3 n = side == 0 ? Vector3.forward : side == 1 ? Vector3.right : side == 2 ? Vector3.back : Vector3.left;
                Vector3 along = Vector3.Cross(Vector3.up, n);
                Vector3 mid = hall + n * ((alongX ? hd : hw) + 1.6f);
                // Betonsockel
                fp.concrete.Push(); fp.concrete.Translate(mid + Vector3.up * 1.3f + n * 0.25f); fp.concrete.Rotate(Quaternion.LookRotation(n));
                if (side == 0)
                {
                    float sw = (len - gateW) * 0.5f - 0.4f;
                    fp.concrete.Box(new Vector3(-(gateW * 0.5f + sw * 0.5f + 0.4f), 0, 0), new Vector3(sw, 2.6f, 0.9f), 0.12f);
                    fp.concrete.Box(new Vector3(gateW * 0.5f + sw * 0.5f + 0.4f, 0, 0), new Vector3(sw, 2.6f, 0.9f), 0.12f);
                }
                else fp.concrete.Box(Vector3.zero, new Vector3(len + 1f, 2.6f, 0.9f), 0.12f);
                fp.concrete.Pop();
                // Stützen und Riegel
                int bays = Mathf.RoundToInt(len / (9f * k));
                for (int i = 0; i <= bays; i++)
                {
                    float t = -len * 0.5f + i * len / bays;
                    if (side == 0 && Mathf.Abs(t) < gateW * 0.5f + 1f) continue;
                    Vector3 p = mid + along * t;
                    fp.steel.Box(p + Vector3.up * hh * 0.5f + n * 0.5f, new Vector3(alongX ? 0.6f : 0.9f, hh, alongX ? 0.9f : 0.6f), 0.06f);
                    fp.steel.Box(p + Vector3.up * 0.25f + n * 0.5f, new Vector3(1.4f, 0.5f, 1.4f), 0.05f);
                    // Diagonale in jedem zweiten Feld
                    if (i < bays && i % 2 == 0 && !(side == 0 && Mathf.Abs(t + len / bays * 0.5f) < gateW * 0.5f + len / bays * 0.5f))
                        fp.steel.Tube(new List<Vector3> { p + Vector3.up * 3f + n * 0.5f, p + along * len / bays + Vector3.up * (hh * 0.45f) + n * 0.5f }, 0.14f, 5, null, false);
                }
                for (int g = 1; g <= 3; g++)
                {
                    float y = hh * g / 3.2f;
                    if (side == 0)
                    {
                        float sw = (len - gateW) * 0.5f;
                        if (y < gateH + 1f)
                        {
                            fp.steel.Box(mid + along * -(gateW * 0.5f + sw * 0.5f) + Vector3.up * y + n * 0.45f, alongX ? new Vector3(sw, 0.5f, 0.3f) : new Vector3(0.3f, 0.5f, sw));
                            fp.steel.Box(mid + along * (gateW * 0.5f + sw * 0.5f) + Vector3.up * y + n * 0.45f, alongX ? new Vector3(sw, 0.5f, 0.3f) : new Vector3(0.3f, 0.5f, sw));
                            continue;
                        }
                    }
                    fp.steel.Box(mid + Vector3.up * y + n * 0.45f, alongX ? new Vector3(len, 0.5f, 0.3f) : new Vector3(0.3f, 0.5f, len));
                }
                // Rohrbündel entlang der Wand auf Konsolen
                if (side != 0)
                {
                    float py = hh * 0.56f;
                    for (int q = 0; q < 3; q++)
                        fp.pipe.Tube(new List<Vector3> { mid + along * -len * 0.48f + Vector3.up * (py + q * 0.9f) + n * (1.4f + q * 0.1f), mid + along * len * 0.48f + Vector3.up * (py + q * 0.9f) + n * (1.4f + q * 0.1f) }, 0.32f - q * 0.06f, 8, null, true);
                    for (int i = 0; i <= bays; i++)
                    {
                        Vector3 p = mid + along * (-len * 0.5f + i * len / bays);
                        fp.steel.Box(p + Vector3.up * (py - 0.5f) + n * 1.2f, alongX ? new Vector3(0.2f, 0.2f, 1.6f) : new Vector3(1.6f, 0.2f, 0.2f));
                        fp.steel.Tube(new List<Vector3> { p + Vector3.up * (py - 2.2f) + n * 0.5f, p + Vector3.up * (py - 0.5f) + n * 1.9f }, 0.07f, 4, null, false);
                    }
                    // Wandlüfter und Steigleiter
                    for (int v = 0; v < 3; v++)
                    {
                        Vector3 p = mid + along * (len * (-0.3f + v * 0.3f)) + Vector3.up * hh * 0.82f + n * 0.3f;
                        fp.steel.Push(); fp.steel.Translate(p); fp.steel.Rotate(Quaternion.LookRotation(n));
                        fp.steel.Box(Vector3.zero, new Vector3(3.4f, 3.4f, 0.5f), 0.06f);
                        fp.steel.Push(); fp.steel.Rotate(90f, 0, 0); fp.steel.Cylinder(new Vector3(0, 0.1f, 0), 1.45f, 1.45f, 0.5f, 16); fp.steel.Pop();
                        for (int b = 0; b < 6; b++) { fp.steel.Push(); fp.steel.Translate(0, 0, 0.62f); fp.steel.Rotate(0, 0, b * 30f); fp.steel.Box(Vector3.zero, new Vector3(2.8f, 0.07f, 0.05f)); fp.steel.Pop(); }
                        fp.steel.Pop();
                    }
                    CageLadder(fp.steel, mid + along * (len * 0.42f) + n * 0.4f, n, hh + 1f);
                }
            }

            // ---------------- Schiebetor: zwei Flügel, halb aufgefahren, Laufschiene, Warnanstrich, Strahler
            for (int s = -1; s <= 1; s += 2)
            {
                float open = s < 0 ? 0.72f : 0.35f;
                float leafW = gateW * 0.52f;
                Vector3 c = new Vector3(s * (gateW * 0.5f - leafW * 0.5f + leafW * open), gateH * 0.5f, front + 0.9f + (s < 0 ? 0f : 0.5f));
                fp.rust.Box(c, new Vector3(leafW, gateH, 0.4f), 0.05f);
                for (int r = 0; r < 4; r++) fp.steel.Box(c + new Vector3(0, -gateH * 0.5f + (r + 0.5f) * gateH / 4f, 0.25f), new Vector3(leafW, 0.3f, 0.2f));
                for (int r = -1; r <= 1; r++) fp.steel.Box(c + new Vector3(r * leafW * 0.33f, 0, 0.25f), new Vector3(0.3f, gateH, 0.2f));
                fp.hazard.Box(c + new Vector3(0, -gateH * 0.5f + 0.9f, 0.23f), new Vector3(leafW - 0.2f, 1.6f, 0.06f));
                fp.hazard.Box(c + new Vector3(-s * (leafW * 0.5f - 0.45f), 0.6f, 0.23f), new Vector3(0.8f, gateH - 3f, 0.06f));
            }
            fp.steel.Box(new Vector3(0, gateH + 0.8f, front + 1.2f), new Vector3(gateW * 2.2f, 0.7f, 1.4f), 0.06f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = new Vector3(-gateW * 0.5f + (i + 0.5f) * gateW / 5f, gateH + 2.6f, front + 1.6f);
                fp.steel.Box(p, new Vector3(1.6f, 1f, 0.7f), 0.08f);
                fp.lamp.Box(p + new Vector3(0, -0.52f, 0.1f), new Vector3(1.3f, 0.06f, 0.5f));
            }
            RobotParts.Decal(fp.marks, new Vector3(0, gateH + 6.5f * k, front + 0.2f), Vector3.forward, Vector3.up, 5.5f * k, "WERK " + (index == 0 ? "2" : "5"), new Color(0.75f, 0.72f, 0.66f));
            RobotParts.Decal(fp.marks, new Vector3(-gateW * 0.9f, 4.2f, front + 1.1f), Vector3.forward, Vector3.up, 1.1f, "ACHTUNG", new Color(0.8f, 0.6f, 0.1f));
            RobotParts.Decal(fp.marks, new Vector3(-gateW * 0.9f, 2.6f, front + 1.1f), Vector3.forward, Vector3.up, 1.6f, MarkForge.Triangle, new Color(0.8f, 0.6f, 0.1f));

            // ---------------- Rohrbrücke von der Haupthalle zur Nebenhalle
            {
                Vector3 a = hall + new Vector3(-hw - 2f, hh * 0.5f, -6f * k), b = new Vector3(-(hw + 16f * k), 22f * k, -6f * k);
                for (int q = 0; q < 4; q++)
                    fp.pipe.Tube(new List<Vector3> { a + new Vector3(0, (q / 2) * 1.4f, (q % 2) * 1.6f - 0.8f), b + new Vector3(0, (q / 2) * 1.4f, (q % 2) * 1.6f - 0.8f) }, 0.5f, 8, null, true);
                for (int i = 0; i <= 3; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / 3f);
                    fp.steel.Box(new Vector3(p.x, p.y * 0.5f - 0.6f, p.z), new Vector3(0.5f, p.y - 1.2f, 0.5f), 0.04f);
                    fp.steel.Box(new Vector3(p.x, p.y - 1.1f, p.z), new Vector3(0.6f, 0.4f, 4.4f), 0.04f);
                }
            }

            // ---------------- Tanklager neben der Halle
            {
                Vector3 tc = new Vector3(hw + 24f * k, 0, hall.z + hd + 26f * k);
                fp.concrete.Box(tc + new Vector3(0, 0.3f, 0), new Vector3(42f * k, 0.6f, 20f * k), 0.1f);
                fp.concrete.Box(tc + new Vector3(0, 0.9f, 10f * k), new Vector3(42f * k, 1.2f, 0.4f), 0.05f);
                fp.concrete.Box(tc + new Vector3(0, 0.9f, -10f * k), new Vector3(42f * k, 1.2f, 0.4f), 0.05f);
                for (int i = 0; i < 3; i++)
                {
                    float r = (4.4f + (i == 1 ? 1.2f : 0f)) * k, h = (11f + i * 2.5f) * k;
                    Vector3 p = tc + new Vector3((i - 1) * 13f * k, 0.6f, 0);
                    var mb = i == 1 ? fp.blue : fp.tank;
                    mb.Cylinder(p, r, r, h, 20);
                    mb.Lathe(new List<Vector2> { new Vector2(r, 0), new Vector2(r * 0.8f, r * 0.2f), new Vector2(r * 0.4f, r * 0.32f), new Vector2(0, r * 0.36f) }, 20);
                    for (int v = mb.positions.Count - 21 * 4; v < mb.positions.Count; v++) mb.positions[v] += p + Vector3.up * h;
                    for (int b = 1; b <= 3; b++) fp.steel.Cylinder(p + Vector3.up * (h * b / 4f), r + 0.08f, r + 0.08f, 0.25f, 20, false, false);
                    RingDeck(fp.steel, p + Vector3.up * (h + 0.2f), r * 0.55f, r * 0.5f);
                    CageLadder(fp.steel, p + Vector3.forward * r, Vector3.forward, h + 1.2f);
                    fp.pipe.Tube(new List<Vector3> { p + new Vector3(0, 1.2f, -r), p + new Vector3(0, 1.2f, -r - 3f), p + new Vector3(-6f * k, 1.2f, -r - 3f) }, 0.28f, 7, null, false);
                    fp.hazard.Cylinder(p + Vector3.up * 1.6f, r + 0.03f, r + 0.03f, 0.8f, 20, false, false);
                    RobotParts.Decal(fp.marks, p + new Vector3(0, h * 0.62f, r + 0.05f), Vector3.forward, Vector3.up, 1.8f * k, i == 0 ? "KÜHLMITTEL" : (i == 1 ? "ÖL" : "ABGAS"), new Color(0.1f, 0.1f, 0.11f));
                }
            }

            // ---------------- Schornsteine: Bühnen, Leitern, Warnbänder, Fuß
            for (int i = 0; i < stackFeet.Count; i++)
            {
                Vector3 p = stackFeet[i];
                float r = stackRadius[i], h = stackHeight[i];
                fp.concrete.Cylinder(p, r * 1.75f, r * 1.6f, 3f, 16);
                for (int b = 1; b <= 2; b++)
                {
                    float y = h * (0.34f + b * 0.3f);
                    float rr = Mathf.Lerp(r, r * 0.78f, Mathf.Clamp01((y - h * 0.5f) / (h * 0.5f))) + (y < h * 0.5f ? Mathf.Lerp(r * 0.15f, 0f, y / (h * 0.5f)) : 0f);
                    RingDeck(fp.steel, p + Vector3.up * y, rr + 0.05f, 1.6f);
                }
                CageLadder(fp.steel, p + Vector3.right * (r * 1.2f), Vector3.right, h * 0.64f);
                fp.pipe.Tube(new List<Vector3> { p + new Vector3(-r * 1.3f, 2f, 0), p + new Vector3(-r * 1.3f, h * 0.3f, 0), p + new Vector3(-r * 1.05f, h * 0.34f, 0) }, 0.35f, 7, null, false);
            }

            // ---------------- Fließband: Seitenwangen, Rollen, Bedienpult, Portalleuchten
            {
                float beltLen = 84f * k;
                float z0 = hall.z - hd + 14f, z1 = hall.z + hd + beltLen;
                for (int s = -1; s <= 1; s += 2)
                {
                    fp.steel.Box(new Vector3(s * 3.7f, 2.5f, (z0 + z1) * 0.5f), new Vector3(0.25f, 0.9f, z1 - z0), 0.04f);
                    fp.hazard.Box(new Vector3(s * 3.84f, 2.5f, (z0 + z1) * 0.5f), new Vector3(0.04f, 0.5f, z1 - z0));
                }
                for (float z = z0 + 1f; z < z1; z += 1.5f)
                {
                    fp.pipe.Push(); fp.pipe.Translate(0, 2.05f, z); fp.pipe.Rotate(0, 0, 90f); fp.pipe.Cylinder(new Vector3(0, -3.4f, 0), 0.18f, 0.18f, 6.8f, 8); fp.pipe.Pop();
                }
                for (float z = hall.z + hd + 12f; z < z1; z += 22f)
                {
                    for (int s = -1; s <= 1; s += 2) fp.steel.Box(new Vector3(s * 5.5f, 4.5f, z), new Vector3(0.4f, 9f, 0.4f), 0.04f);
                    fp.steel.Box(new Vector3(0, 9f, z), new Vector3(11.6f, 0.5f, 0.5f), 0.04f);
                    fp.lamp.Box(new Vector3(0, 8.7f, z), new Vector3(4f, 0.1f, 0.5f));
                }
                fp.steel.Box(new Vector3(6.5f, 0.9f, hall.z + hd + 20f), new Vector3(1.2f, 1.8f, 0.8f), 0.05f);
                fp.lamp.Box(new Vector3(6.5f, 1.5f, hall.z + hd + 20.42f), new Vector3(0.8f, 0.3f, 0.02f));
            }

            // ---------------- Mauerkrone mit Stacheldraht, Wachpodeste am Tor
            {
                float yard = 150f * k;
                for (int side = 0; side < 4; side++)
                {
                    Quaternion q = Quaternion.Euler(0, side * 90f, 0);
                    for (int strand = 0; strand < 2; strand++)
                    {
                        var wire = new List<Vector3>();
                        for (float t = -yard; t <= yard; t += 1.2f)
                        {
                            float a = t * 2.6f + strand * 1.6f;
                            wire.Add(q * new Vector3(t + 8f, 8.9f + Mathf.Sin(a) * 0.38f, yard + Mathf.Cos(a) * 0.38f));
                        }
                        fp.steel.Tube(wire, 0.03f, 3, null, false);
                    }
                    for (float t = -yard; t < yard; t += 16f) fp.concrete.Box(q * new Vector3(t, 4.6f, yard), new Vector3(1.2f, 9.6f, 1.8f), 0.08f);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = new Vector3(s * 30f * k, 0, yard - 5f);
                    fp.steel.Box(p + Vector3.up * 5f, new Vector3(4f, 0.25f, 4f));
                    for (int c = 0; c < 4; c++) fp.steel.Box(p + new Vector3((c % 2 == 0 ? -1 : 1) * 1.8f, 2.5f, (c / 2 == 0 ? -1 : 1) * 1.8f), new Vector3(0.25f, 5f, 0.25f));
                    fp.rust.Box(p + new Vector3(0, 6.2f, -1.9f), new Vector3(4f, 2.2f, 0.12f));
                    fp.rust.Box(p + new Vector3(s * 1.9f, 6.2f, 0), new Vector3(0.12f, 2.2f, 4f));
                    fp.rust.Box(p + Vector3.up * 8.2f, new Vector3(4.8f, 0.15f, 4.8f));
                    for (int c = 0; c < 4; c++) fp.steel.Box(p + new Vector3((c % 2 == 0 ? -1 : 1) * 1.9f, 6.7f, (c / 2 == 0 ? -1 : 1) * 1.9f), new Vector3(0.14f, 3f, 0.14f));
                    CageLadder(fp.steel, p + new Vector3(-s * 2.1f, 0, 0), new Vector3(-s, 0, 0), 5.2f);
                    fp.lamp.Box(p + new Vector3(0, 8.05f, 1.6f), new Vector3(1.4f, 0.1f, 0.5f));
                }
            }

            // ---------------- Lagergut im Hof: Container, Fässer, Kisten, Reifen
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = new Vector3(rng.Range(-hw * 1.6f, hw * 1.5f), 0, hall.z + hd + rng.Range(14f, 80f) * k);
                if (Mathf.Abs(p.x) < 12f) p.x += Mathf.Sign(p.x + 0.01f) * 16f;
                float yaw = rng.Range(-12f, 12f) + (rng.Chance(0.5f) ? 90f : 0f);
                var mb = i % 3 == 0 ? fp.blue : (i % 3 == 1 ? fp.red : fp.rust);
                int stack = rng.Chance(0.35f) ? 2 : 1;
                for (int s = 0; s < stack; s++)
                {
                    mb.Push(); mb.Translate(p + Vector3.up * (1.3f + s * 2.62f)); mb.Rotate(0, yaw + s * rng.Range(-4f, 4f), 0);
                    mb.Box(Vector3.zero, new Vector3(2.44f, 2.6f, 6.06f), 0.04f);
                    mb.Pop();
                    fp.steel.Push(); fp.steel.Translate(p + Vector3.up * (1.3f + s * 2.62f)); fp.steel.Rotate(0, yaw, 0);
                    for (int c = 0; c < 4; c++) fp.steel.Box(new Vector3((c % 2 == 0 ? -1 : 1) * 1.2f, 0, (c / 2 == 0 ? -1 : 1) * 3.01f), new Vector3(0.14f, 2.62f, 0.14f));
                    for (int d = -1; d <= 1; d += 2) fp.steel.Box(new Vector3(d * 0.4f, 0, 3.06f), new Vector3(0.06f, 2.3f, 0.06f));
                    fp.steel.Pop();
                }
                for (int j = 0; j < 4; j++)
                    FactoryProp(fp, j % 2 == 0 ? "Fass" : (j == 1 ? "Holzkiste" : "Altreifen"), p + Quaternion.Euler(0, yaw, 0) * new Vector3(2.2f + rng.Range(0f, 1.6f), 0.02f, rng.Range(-3f, 3f)), rng.Range(0f, 360f), ref rng);
            }
            FactoryProp(fp, "Generator", new Vector3(-gateW * 1.2f, 0.02f, front + 6f), 0f, ref rng, 1.2f);
            FactoryProp(fp, "Gasflasche", new Vector3(-gateW * 1.2f - 1.8f, 0.02f, front + 5f), 30f, ref rng);

            FactoryInterior(fp, k, ref rng);
            if (fp.melt.VertexCount > 0) EmitGlow(root, $"Fabrik{index} Schmelze", fp.melt, Forge.LoadMat("Glut"));
            for (int i = 0; i < fp.hallLights.Count; i++)
            {
                var l = Forge.Child(root, "Hallenlampe " + i, fp.hallLights[i]).AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.32f); l.range = 34f * k; l.intensity = 26f; l.shadows = LightShadows.None;
            }
            Emit(root, $"Fabrik{index} Beton", fp.concrete, Forge.LoadMat("Beton"));
            Emit(root, $"Fabrik{index} Rahmen", fp.steel, Forge.LoadMat("StahlDunkel"));
            Emit(root, $"Fabrik{index} Tore", fp.rust, Forge.LoadMat("WellblechRost"));
            Emit(root, $"Fabrik{index} Warnlack", fp.hazard, Forge.LoadMat("Warnlack"), false);
            Emit(root, $"Fabrik{index} Rohre", fp.pipe, Forge.LoadMat("Rost"));
            Emit(root, $"Fabrik{index} Tanks", fp.tank, Forge.LoadMat("Wellblech"));
            Emit(root, $"Fabrik{index} Blau", fp.blue, Forge.LoadMat("ContainerBlau"));
            Emit(root, $"Fabrik{index} Rot", fp.red, Forge.LoadMat("ContainerRot"));
            EmitGlow(root, $"Fabrik{index} Strahler", fp.lamp, Forge.LoadMat("LichtFlut"));
            if (fp.marks.VertexCount > 0) EmitGlow(root, $"Fabrik{index} Schrift", fp.marks, Forge.LoadMat("RoboSchrift"));
        }
    }
}
