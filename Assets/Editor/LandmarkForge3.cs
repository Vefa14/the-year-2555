using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.Minimap;
using Y2555.World;

namespace Y2555.EditorTools
{
    public static partial class LandmarkForge
    {
        /// <summary>Richtung von der Fabrik zur Zufahrt (nächster Highway-Ast).</summary>
        public static Vector3 FactoryFront(int index)
        {
            Vector2 site = WorldMap.Factories[index].pos;
            Vector2 best = Vector2.left; float bd = float.MaxValue;
            foreach (var line in WorldMap.Highways)
            {
                Vector2 end = line[line.Length - 1], before = line[line.Length - 2];
                float d = Vector2.Distance(end, site);
                if (d < bd) { bd = d; best = (before - end).normalized; }
            }
            return new Vector3(best.x, 0, best.y);
        }

        // ------------------------------------------------------------------ Fabriken

        static void BuildFactory(Transform parent, int index)
        {
            var f = WorldMap.Factories[index];
            float k = f.major ? 1.45f : 1f;
            float ground = WorldMap.FactoryGround(index);
            Vector3 origin = new Vector3(f.pos.x, ground, f.pos.y);
            Vector3 front = FactoryFront(index);
            Quaternion rot = Quaternion.LookRotation(front, Vector3.up);
            var root = Forge.Child(parent, "Fabrik " + f.name, origin, rot);
            var rng = new Rng(900 + index * 31);

            var walls = new MeshBuilder();
            var dark = new MeshBuilder();
            var glow = new MeshBuilder();
            var warn = new MeshBuilder();
            var flood = new MeshBuilder();
            walls.color = new Color(0.12f, 1f, 0.7f, 0f);
            dark.color = new Color(0.12f, 0.9f, 0.8f, 0f);

            // Haupthalle mit Sheddach, Tor nach vorn (+Z)
            float hw = 62f * k, hd = 40f * k, hh = 36f * k;
            Vector3 hall = new Vector3(0, 0, -20f * k);
            float gateW = 22f * k, gateH = 17f * k;
            // Wände: Front mit Toröffnung
            walls.Box(hall + new Vector3(0, hh / 2f, -hd), new Vector3(hw * 2f, hh, 3f), 0.4f);
            walls.Box(hall + new Vector3(-hw, hh / 2f, 0), new Vector3(3f, hh, hd * 2f), 0.4f);
            walls.Box(hall + new Vector3(hw, hh / 2f, 0), new Vector3(3f, hh, hd * 2f), 0.4f);
            float sideW = hw - gateW / 2f;
            walls.Box(hall + new Vector3(-(gateW / 2f + sideW / 2f), hh / 2f, hd), new Vector3(sideW, hh, 3f), 0.4f);
            walls.Box(hall + new Vector3(gateW / 2f + sideW / 2f, hh / 2f, hd), new Vector3(sideW, hh, 3f), 0.4f);
            walls.Box(hall + new Vector3(0, gateH + (hh - gateH) / 2f, hd), new Vector3(gateW, hh - gateH, 3f), 0.4f);
            // Boden und Sheddach
            walls.Box(hall + new Vector3(0, -1.5f, 0), new Vector3(hw * 2f + 8f, 3.4f, hd * 2f + 8f), 0.3f);
            int sheds = 6;
            for (int i = 0; i < sheds; i++)
            {
                float z0 = Mathf.Lerp(-hd, hd, (float)i / sheds), z1 = Mathf.Lerp(-hd, hd, (float)(i + 1) / sheds);
                Vector3 a = hall + new Vector3(-hw, hh, z0), b = hall + new Vector3(hw, hh, z0), c = hall + new Vector3(hw, hh, z1), d = hall + new Vector3(-hw, hh, z1);
                Vector3 ridge = Vector3.up * 8f * k;
                dark.Quad(a, a + ridge, b + ridge, b);                 // steile Glasseite
                dark.Quad(b, b + ridge, a + ridge, a);
                walls.Quad(a + ridge, d, c, b + ridge);                 // flache Seite
                walls.Quad(b + ridge, c, d, a + ridge);
                // glühende Oberlichter
                glow.Emit(1f);
                glow.Quad(a + new Vector3(4f, 1.5f * k, -0.2f), a + new Vector3(4f, 6.5f * k, -0.2f), b + new Vector3(-4f, 6.5f * k, -0.2f), b + new Vector3(-4f, 1.5f * k, -0.2f));
            }
            // Fassadenrippen und Rohrbündel
            for (int i = -4; i <= 4; i++)
            {
                if (Mathf.Abs(i * hw / 4.5f) < gateW * 0.6f) continue;
                dark.Box(hall + new Vector3(i * hw / 4.5f, hh / 2f, hd + 2f), new Vector3(2.2f, hh, 2.4f), 0.3f);
            }
            for (int s = -1; s <= 1; s += 2)
                dark.Tube(new List<Vector3> { hall + new Vector3(s * (hw + 4f), 4f, -hd), hall + new Vector3(s * (hw + 4f), hh * 0.7f, -hd * 0.3f), hall + new Vector3(s * (hw + 4f), hh * 0.7f, hd * 0.6f), hall + new Vector3(s * (hw + 14f), 3f, hd * 0.9f) }, 2.2f * k, 10, null, true);
            // Glühen im Tor: die Schmelze im Inneren
            glow.Quad(hall + new Vector3(-gateW / 2f, 0.5f, -hd + 4f), hall + new Vector3(-gateW / 2f, gateH * 0.9f, -hd + 4f), hall + new Vector3(gateW / 2f, gateH * 0.9f, -hd + 4f), hall + new Vector3(gateW / 2f, 0.5f, -hd + 4f));
            for (int i = 0; i < 5; i++)
            {
                // Schmelzöfen im Inneren
                Vector3 p = hall + new Vector3(Mathf.Lerp(-hw + 12f, hw - 12f, i / 4f), 0, -hd * 0.45f);
                dark.Cylinder(p, 6f * k, 4.5f * k, 16f * k, 12);
                glow.Cylinder(p + Vector3.up * 16f * k, 4.3f * k, 4.3f * k, 0.3f, 12);
            }

            // Nebenhalle
            Vector3 hall2 = new Vector3(-(hw + 46f * k), 0, -6f * k);
            walls.Box(hall2 + new Vector3(0, 12f * k, 0), new Vector3(60f * k, 24f * k, 46f * k), 0.8f);
            dark.Box(hall2 + new Vector3(0, 25f * k, 0), new Vector3(52f * k, 3f * k, 38f * k), 0.6f);
            for (int i = 0; i < 7; i++) glow.Box(hall2 + new Vector3(-24f * k + i * 8f * k, 16f * k, 23.2f * k), new Vector3(4.5f * k, 2.2f * k, 0.3f));

            // Schornsteine: von weitem sichtbar durch Glut und Warnlichter
            int stacks = f.major ? 6 : 4;
            var smokePoints = new List<Vector3>();
            var stackFeet = new List<Vector3>(); var stackRadius = new List<float>(); var stackHeight = new List<float>();
            for (int i = 0; i < stacks; i++)
            {
                float r = rng.Range(5f, 8f) * k, h = rng.Range(120f, 200f) * (f.major ? 1.2f : 1f);
                Vector3 p = new Vector3(hw + 26f * k + (i % 2) * 26f * k, 0, -hd + i * 20f * k - 10f * k);
                walls.Lathe(new List<Vector2> { new Vector2(r * 1.5f, 0), new Vector2(r * 1.15f, h * 0.12f), new Vector2(r, h * 0.5f), new Vector2(r * 0.78f, h) }, 14, true);
                // Lathe entsteht im Ursprung: nachträglich verschieben
                for (int v = walls.positions.Count - 15 * 4; v < walls.positions.Count; v++) walls.positions[v] += p;
                glow.Emit(1f);
                glow.Cylinder(p + Vector3.up * (h - 1.5f), r * 0.8f, r * 0.8f, 1.6f, 14, false, true);
                for (int b = 1; b <= 3; b++)
                {
                    float y = h * (0.4f + b * 0.18f);
                    float rr = Mathf.Lerp(r, r * 0.78f, (y - h * 0.5f) / (h * 0.5f)) + 0.25f;
                    warn.Seed(rng.Value);
                    warn.Cylinder(p + Vector3.up * y, rr, rr, 1.3f, 14, false, false);
                }
                smokePoints.Add(p + Vector3.up * h);
                stackFeet.Add(p); stackRadius.Add(r); stackHeight.Add(h);
            }
            // Kühlturm
            {
                Vector3 p = new Vector3(-(hw + 30f * k), 0, -(hd + 52f * k));
                var prof = new List<Vector2> { new Vector2(30f * k, 0), new Vector2(24f * k, 22f * k), new Vector2(20f * k, 46f * k), new Vector2(22f * k, 66f * k), new Vector2(25f * k, 78f * k) };
                int before = walls.positions.Count;
                walls.Lathe(prof, 20, true);
                for (int v = before; v < walls.positions.Count; v++) walls.positions[v] += p;
                glow.Cylinder(p + Vector3.up * 70f * k, 21f * k, 21f * k, 0.4f, 20, false, true);
                smokePoints.Add(p + Vector3.up * 78f * k);
            }

            // Fließband: aus dem Tor hinaus in den Hof
            float beltLen = 84f * k;
            Vector3 beltStart = hall + new Vector3(0, 2.2f, -hd + 14f), beltEnd = hall + new Vector3(0, 2.2f, hd + beltLen);
            dark.Box((beltStart + beltEnd) / 2f + Vector3.down * 0.5f, new Vector3(7f, 1f, Vector3.Distance(beltStart, beltEnd)), 0.2f);
            for (float z = beltStart.z; z < beltEnd.z; z += 9f)
            {
                dark.Box(new Vector3(-3.2f, 0.6f, z), new Vector3(0.7f, 1.4f, 0.7f));
                dark.Box(new Vector3(3.2f, 0.6f, z), new Vector3(0.7f, 1.4f, 0.7f));
            }
            // Rampe am Bandende
            walls.Push(); walls.Translate(beltEnd + new Vector3(0, -1.4f, 5f)); walls.Rotate(16f, 0, 0); walls.Box(Vector3.zero, new Vector3(7f, 0.5f, 11f)); walls.Pop();

            // Umfassungsmauer mit Lücken und Tor zur Zufahrt
            float yard = 150f * k;
            for (int side = 0; side < 4; side++)
            {
                Quaternion q = Quaternion.Euler(0, side * 90f, 0);
                for (float t = -yard; t < yard; t += 16f)
                {
                    if (side == 0 && Mathf.Abs(t + 8f) < 20f * k) continue;      // Tor
                    if (rng.Chance(0.12f)) continue;                             // eingestürzte Felder
                    Vector3 p = q * new Vector3(t + 8f, 4f, yard);
                    walls.Push(); walls.Translate(p); walls.Rotate(q * Quaternion.Euler(rng.Range(-3f, 3f), 0, rng.Range(-2f, 2f)));
                    walls.Box(Vector3.zero, new Vector3(15.4f, 8f + rng.Range(-1f, 1.5f), 1.4f), 0.2f);
                    walls.Pop();
                }
                // Flutlichtmasten an den Ecken
                Vector3 corner = q * new Vector3(yard - 6f, 0, yard - 6f);
                dark.Cylinder(corner, 0.9f, 0.5f, 34f, 8);
                dark.Box(corner + Vector3.up * 34f, new Vector3(7f, 2.4f, 1.2f), 0.2f);
                flood.Box(corner + Vector3.up * 34f + (q * new Vector3(-1, 0, -1)).normalized * 0.7f, new Vector3(6.2f, 1.8f, 0.3f));
            }
            // Torpfeiler
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 p = new Vector3(s * 21f * k, 0, yard);
                walls.Box(p + Vector3.up * 8f, new Vector3(5f, 16f, 5f), 0.5f);
                warn.Seed(rng.Value);
                warn.Sphere(p + Vector3.up * 17f, Vector3.one * 1.1f, 10, 8);
            }

            FactoryDress(root.transform, index, k, f.major, stackFeet, stackRadius, stackHeight, ref rng);
            Emit(root.transform, $"Fabrik{index} Mauern", walls, Forge.LoadMat("Fabrikwand"));
            Emit(root.transform, $"Fabrik{index} Stahl", dark, Forge.LoadMat("StahlDunkel"));
            EmitGlow(root.transform, $"Fabrik{index} Glut", glow, Forge.LoadMat("Glut"));
            EmitGlow(root.transform, $"Fabrik{index} Warnlicht", warn, Forge.LoadMat("LichtWarnRot"));
            EmitGlow(root.transform, $"Fabrik{index} Flutlicht", flood, Forge.LoadMat("LichtFlut"));

            // Rauch, Lichter, Band
            var smoke = GameLibrary.Prefab("Fabrikrauch");
            for (int i = 0; i < smokePoints.Count; i++)
            {
                if (smoke != null)
                {
                    var s = (GameObject)PrefabUtility.InstantiatePrefab(smoke, root.transform);
                    s.transform.localPosition = smokePoints[i];
                    s.transform.rotation = Quaternion.Euler(-90f, 0, 0);
                    s.transform.localScale = Vector3.one * (i == smokePoints.Count - 1 ? 2.4f : 1f) * k;
                }
                var lgo = Forge.Child(root.transform, "Glutlicht " + i, smokePoints[i] + Vector3.down * 4f);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(1f, 0.4f, 0.12f); l.range = 70f * k; l.intensity = 30f; l.shadows = LightShadows.None;
            }
            var gateLight = Forge.Child(root.transform, "Torglut", hall + new Vector3(0, 9f, hd - 6f)).AddComponent<Light>();
            gateLight.type = LightType.Point; gateLight.color = new Color(1f, 0.42f, 0.14f); gateLight.range = 80f * k; gateLight.intensity = 60f; gateLight.shadows = LightShadows.None;

            var line = root.AddComponent<FactoryLine>();
            line.start = Forge.Child(root.transform, "Band Anfang", beltStart).transform;
            line.end = Forge.Child(root.transform, "Band Ende", beltEnd).transform;
            line.models = index == 0 ? new[] { "Sentinel A", "Crusher", "Sentinel B", "Wasp A" } : (index == 1 ? new[] { "Sentinel B", "Wasp B", "Sentinel A" } : new[] { "Wasp A", "Sentinel A", "Wasp B" });
            line.interval = f.major ? 9f : 7f;

            MapMarker.Add(root, MarkerKind.Factory, true, true).enabled = false;
            if (f.major) BuildArena(root.transform, k, line);
        }

        // ------------------------------------------------------------------ THE TITAN

        static void BuildTitan(Transform parent)
        {
            Vector2 site = WorldMap.TitanSite;
            float ground = WorldMap.Height(site.x, site.y);
            var root = Forge.Child(parent, "THE TITAN", new Vector3(site.x, ground, site.y), Quaternion.Euler(0, 32f, 0));
            var hull = new MeshBuilder();
            var ribs = new MeshBuilder();
            var town = new MeshBuilder();
            var wood = new MeshBuilder();
            var lights = new MeshBuilder();
            var core = new MeshBuilder();
            var rng = new Rng(7771);
            hull.color = new Color(0.3f, 1f, 0.6f, 0.5f);
            ribs.color = new Color(0.4f, 1f, 0.6f, 0.6f);

            // Der Koloss liegt auf dem Rücken, Kopf Richtung +Z. Brustkorb: 110 m lang, 76 m breit, Rippen bis 46 m hoch.
            const float chestL = 110f, chestW = 38f;
            TitanBody(root.transform, core, ref rng);

            // Reaktorkern im Brustkorb: das Herz der Siedlung, glimmt noch
            // der Kern selbst kommt als eigenes, gedämpft glimmendes Teil; darum ein Käfig aus Ringen und Rippen
            var heart = new MeshBuilder();
            heart.Sphere(new Vector3(0, 19f, 6f), new Vector3(4.6f, 4.6f, 4.6f), 20, 12);
            EmitGlow(root.transform, "Titan Herz", heart, Forge.LoadMat("ReaktorGlut"));
            for (int ri = 0; ri < 3; ri++)
                RobotParts.Torus(town, new Vector3(0, 19f + (ri - 1) * 2.6f, 6f), Vector3.up, ri == 1 ? 5.3f : 4.5f, 0.3f, 24, 0);
            for (int ri = 0; ri < 8; ri++)
            {
                float ra = ri * Mathf.PI * 0.25f;
                Vector3 rd = new Vector3(Mathf.Cos(ra), 0, Mathf.Sin(ra));
                town.Tube(new List<Vector3> { new Vector3(0, 13.4f, 6f) + rd * 2.2f, new Vector3(0, 16.4f, 6f) + rd * 4.9f, new Vector3(0, 19f, 6f) + rd * 5.5f, new Vector3(0, 21.6f, 6f) + rd * 4.9f, new Vector3(0, 24.6f, 6f) + rd * 2.2f }, 0.22f, 6, null, true);
            }
            town.Cylinder(new Vector3(0, 24.4f, 6f), 2.4f, 1.2f, 1.6f, 12);
            town.color = new Color(0.4f, 0.9f, 0.6f, 0.2f);
            town.Cylinder(new Vector3(0, 6f, 6f), 10f, 8f, 7f, 14);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                town.Tube(new List<Vector3> { new Vector3(Mathf.Cos(a) * 9f, 12f, 6f + Mathf.Sin(a) * 9f), new Vector3(Mathf.Cos(a) * 7f, 19f, 6f + Mathf.Sin(a) * 7f), new Vector3(Mathf.Cos(a) * 4f, 26f, 6f + Mathf.Sin(a) * 4f) }, 0.8f, 6, null, true);
            }

            TitanTown(root.transform, town, wood, lights, ref rng);

            Emit(root.transform, "Titan Siedlung", town, Forge.LoadMat("Schrott"));
            Emit(root.transform, "Titan Stege", wood, Forge.LoadMat("Holz"));
            EmitGlow(root.transform, "Titan Lichter", lights, Forge.LoadMat("LichtWarm"));
            EmitGlow(root.transform, "Titan Kern", core, Forge.LoadMat("KapselCyan"));
            var cl = Forge.Child(root.transform, "Kernlicht", new Vector3(0, 21f, 6f)).AddComponent<Light>();
            cl.type = LightType.Point; cl.color = new Color(0.3f, 0.95f, 1f); cl.range = 60f; cl.intensity = 40f; cl.shadows = LightShadows.None;
            for (int i = 0; i < 4; i++)
            {
                var wl = Forge.Child(root.transform, "Lampenlicht " + i, new Vector3((i % 2 == 0 ? -1 : 1) * 16f, 12f, -34f + i * 22f)).AddComponent<Light>();
                wl.type = LightType.Point; wl.color = new Color(1f, 0.7f, 0.4f); wl.range = 26f; wl.intensity = 14f; wl.shadows = LightShadows.None;
            }
        }
    }
}
