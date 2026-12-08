using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.Enemies;
using Y2555.World;

namespace Y2555.EditorTools
{
    public static partial class LandmarkForge
    {
        /// <summary>Mittelpunkt der Gießhalle im Koordinatensystem der Fabrik.</summary>
        public static Vector3 ArenaLocal(float k) => new Vector3(31.5f * k, 0.2f, -6f * k);

        /// <summary>Weltposition der Arena von THE WARDEN.</summary>
        public static Vector3 ArenaWorld()
        {
            var f = WorldMap.Factories[0];
            float k = f.major ? 1.45f : 1f;
            Vector3 origin = new Vector3(f.pos.x, WorldMap.FactoryGround(0), f.pos.y);
            return origin + Quaternion.LookRotation(FactoryFront(0), Vector3.up) * ArenaLocal(k);
        }

        /// <summary>Die Gießhalle der größten Fabrik: Ring aus Säulen, glühende Rinnen im Boden, in der Mitte ruht THE WARDEN.</summary>
        static void BuildArena(Transform factory, float k, FactoryLine line)
        {
            Vector3 c = ArenaLocal(k);
            var root = Forge.Child(factory, "Giesshalle", c);
            var steel = new MeshBuilder();
            var wall = new MeshBuilder();
            var hazard = new MeshBuilder();
            var glow = new MeshBuilder();
            var plate = new MeshBuilder();
            var cable = new MeshBuilder();
            var lampGlow = new MeshBuilder();
            var rebar = new MeshBuilder();
            steel.color = new Color(0.1f, 1f, 0.6f, 0f);
            wall.color = new Color(0.12f, 1f, 0.7f, 0f);
            plate.color = new Color(0.25f, 1f, 0.7f, 0f);
            rebar.color = new Color(0.6f, 1f, 0.7f, 0f);
            hazard.color = new Color(0.3f, 1f, 0.6f, 0f);
            const float R = 30f, ringR = 24f;
            const float top = 0.3f;

            // Bodenplatte: Stahlscheibe, darauf Riffelblechfelder zwischen Fugen
            steel.Cylinder(new Vector3(0, -0.2f, 0), R, R - 0.4f, 0.5f, 48);
            foreach (float r in new[] { 12.5f, 17.5f, 22.5f, 27.2f })
                steel.Lathe(new List<Vector2> { new Vector2(r + 0.07f, top), new Vector2(r + 0.07f, top + 0.035f), new Vector2(r - 0.07f, top + 0.035f), new Vector2(r - 0.07f, top) }, 48, false);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                steel.Push(); steel.Translate(d * 18.6f + Vector3.up * (top + 0.017f)); steel.Rotate(0, -a * Mathf.Rad2Deg, 0);
                steel.Box(Vector3.zero, new Vector3(17.2f, 0.035f, 0.12f));
                steel.Pop();
                // Schraubenköpfe an den Feldecken
                foreach (float r in new[] { 12.9f, 17.1f, 17.9f, 22.1f, 22.9f, 26.8f })
                    for (int s = -1; s <= 1; s += 2)
                        steel.Cylinder(d * r + Vector3.Cross(Vector3.up, d) * s * 0.3f + Vector3.up * top, 0.07f, 0.06f, 0.035f, 6);
            }
            for (int i = 0; i < 48; i++)
            {
                if (i % 2 == 1) continue;
                float a0 = i * Mathf.PI * 2f / 48f, a1 = (i + 1) * Mathf.PI * 2f / 48f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                hazard.Quad(d0 * (R - 2.2f) + Vector3.up * 0.32f, d0 * (R - 0.8f) + Vector3.up * 0.32f, d1 * (R - 0.8f) + Vector3.up * 0.32f, d1 * (R - 2.2f) + Vector3.up * 0.32f);
            }
            // Ablaufroste zwischen den Rinnen
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                plate.Push(); plate.Translate(d * 15f + Vector3.up * (top + 0.02f)); plate.Rotate(0, -a * Mathf.Rad2Deg, 0);
                plate.Box(Vector3.zero, new Vector3(2.4f, 0.04f, 1.2f));
                plate.Pop();
                steel.Push(); steel.Translate(d * 15f + Vector3.up * (top + 0.025f)); steel.Rotate(0, -a * Mathf.Rad2Deg, 0);
                steel.Box(new Vector3(0, 0, 0.64f), new Vector3(2.6f, 0.06f, 0.1f)); steel.Box(new Vector3(0, 0, -0.64f), new Vector3(2.6f, 0.06f, 0.1f));
                steel.Box(new Vector3(1.25f, 0, 0), new Vector3(0.1f, 0.06f, 1.3f)); steel.Box(new Vector3(-1.25f, 0, 0), new Vector3(0.1f, 0.06f, 1.3f));
                steel.Pop();
            }

            // Glühende Rinnen mit Rändern, Stegen und Einlaufhaube
            glow.Emit(1f);
            for (int i = 0; i < 6; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 3f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), s = Vector3.Cross(Vector3.up, d) * 0.28f;
                glow.Quad(d * 8f - s + Vector3.up * 0.33f, d * 8f + s + Vector3.up * 0.33f, d * (R - 3f) + s + Vector3.up * 0.33f, d * (R - 3f) - s + Vector3.up * 0.33f);
                steel.Push(); steel.Translate(d * (R * 0.5f + 2.5f) + Vector3.up * 0.34f); steel.Rotate(0, -a * Mathf.Rad2Deg, 0);
                steel.Box(new Vector3(0, 0, 0.42f), new Vector3(R - 11f, 0.1f, 0.16f));
                steel.Box(new Vector3(0, 0, -0.42f), new Vector3(R - 11f, 0.1f, 0.16f));
                for (float x = -(R - 11f) * 0.5f + 1f; x < (R - 11f) * 0.5f; x += 2.4f) steel.Box(new Vector3(x, 0.03f, 0), new Vector3(0.14f, 0.07f, 0.9f));
                // Einlaufhaube am äußeren Ende
                steel.Box(new Vector3((R - 11f) * 0.5f + 0.7f, 0.45f, 0), new Vector3(1.5f, 1.0f, 1.5f), 0.1f);
                steel.Box(new Vector3((R - 11f) * 0.5f + 0.7f, 1.1f, 0), new Vector3(0.6f, 0.5f, 0.6f), 0.05f);
                steel.Pop();
                hazard.Push(); hazard.Translate(d * (R * 0.5f + 2.5f) + Vector3.up * 0.34f); hazard.Rotate(0, -a * Mathf.Rad2Deg, 0);
                hazard.Box(new Vector3((R - 11f) * 0.5f + 0.7f, 0.12f, 0), new Vector3(1.54f, 0.2f, 1.54f), 0.02f);
                hazard.Pop();
            }
            for (int i = 0; i < 40; i++)
            {
                float a0 = i * Mathf.PI * 2f / 40f, a1 = (i + 1) * Mathf.PI * 2f / 40f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                glow.Quad(d0 * 7.6f + Vector3.up * 0.33f, d0 * 8.2f + Vector3.up * 0.33f, d1 * 8.2f + Vector3.up * 0.33f, d1 * 7.6f + Vector3.up * 0.33f);
                // Stege über der Ringrinne
                if (i % 2 == 0) { steel.Push(); steel.Translate(d0 * 7.9f + Vector3.up * 0.36f); steel.Rotate(0, -a0 * Mathf.Rad2Deg, 0); steel.Box(Vector3.zero, new Vector3(0.9f, 0.07f, 0.14f)); steel.Pop(); }
            }
            steel.Lathe(new List<Vector2> { new Vector2(7.58f, top), new Vector2(7.58f, top + 0.1f), new Vector2(7.42f, top + 0.1f), new Vector2(7.42f, top) }, 40, false);
            steel.Lathe(new List<Vector2> { new Vector2(8.38f, top), new Vector2(8.38f, top + 0.1f), new Vector2(8.22f, top + 0.1f), new Vector2(8.22f, top) }, 40, false);

            // Dock in der Mitte: hier ruht der Wächter. Achteckbühne mit Warnkante, Haltearmen, Versorgungsleitungen und Bodenleuchten
            steel.Cylinder(new Vector3(0, 0.3f, 0), 6.6f, 6f, 0.45f, 8);
            hazard.Cylinder(new Vector3(0, 0.62f, 0), 6.12f, 6.02f, 0.14f, 8, false, false);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                steel.Tube(new List<Vector3> { d * 6.2f + Vector3.up * 0.6f, d * 6.6f + Vector3.up * 3.4f, d * 5f + Vector3.up * 4.6f }, 0.32f, 8, null, true);
                hazard.Box(d * 5f + Vector3.up * 4.6f, new Vector3(0.9f, 0.5f, 0.9f), 0.08f);
                // Fußplatte, Gelenk, Stellzylinder
                steel.Push(); steel.Translate(d * 6.25f + Vector3.up * 0.55f); steel.Rotate(0, -a * Mathf.Rad2Deg, 0);
                steel.Box(new Vector3(0, 0.1f, 0), new Vector3(1.5f, 0.3f, 1.3f), 0.06f);
                steel.Pop();
                steel.Sphere(d * 6.6f + Vector3.up * 3.4f, Vector3.one * 0.46f, 10, 8);
                steel.Tube(new List<Vector3> { d * 7.2f + Vector3.up * 0.7f, d * 6.95f + Vector3.up * 3.0f }, 0.13f, 8, null, true);
                steel.Tube(new List<Vector3> { d * 7.05f + Vector3.up * 2.0f, d * 6.95f + Vector3.up * 3.1f }, 0.07f, 6, null, false);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                // Versorgungsleitungen: dicke Schläuche aus Bodendosen hinauf zur Bühne
                Vector3 socket = d * 9.6f + Vector3.up * top;
                steel.Cylinder(socket, 0.34f, 0.3f, 0.22f, 10);
                cable.Tube(new List<Vector3> { socket + Vector3.up * 0.2f, d * 9.0f + Vector3.up * 0.75f, d * 7.6f + Vector3.up * 0.95f, d * 6.5f + Vector3.up * 0.82f, d * 6.05f + Vector3.up * 0.6f }, i % 2 == 0 ? 0.11f : 0.075f, 7, null, false);
                lampGlow.Cylinder(d * 5.2f + Vector3.up * 0.75f, 0.16f, 0.16f, 0.03f, 10);
                steel.Cylinder(d * 5.2f + Vector3.up * 0.74f, 0.22f, 0.22f, 0.03f, 10);
            }

            // Säulenring: Deckung gegen Geschütze, Mörser und den Strahl
            var rng = new Rng(4711);
            var beaconMesh = new MeshBuilder();
            var lightSpots = new List<Vector3>();
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * ringR;
                bool broken = i == 2 || i == 5;
                float h = broken ? rng.Range(3.6f, 5.5f) : 15f;
                float yaw = -a * Mathf.Rad2Deg + rng.Range(-6f, 6f);
                foreach (var mb in new[] { wall, steel, hazard, cable, rebar, lampGlow }) { mb.Push(); mb.Translate(p); mb.Rotate(0, yaw, 0); }
                // Sockel mit Rammschutz, Schaft mit gefasten Kanten, Kopfplatte
                wall.Box(new Vector3(0, 0.9f, 0), new Vector3(3.6f, 1.4f, 3.6f), 0.2f);
                wall.Box(new Vector3(0, h * 0.5f + 0.3f, 0), new Vector3(2.7f, h, 2.7f), 0.22f);
                hazard.Box(new Vector3(0, 1.75f, 0), new Vector3(2.76f, 0.5f, 2.76f), 0.02f);
                for (int q = 0; q < 4; q++)
                {
                    float cx = q % 2 == 0 ? -1f : 1f, cz = q < 2 ? -1f : 1f;
                    // Kantenschutz aus Winkelstahl bis auf Kranhöhe, Rammbügel am Sockel
                    steel.Box(new Vector3(cx * 1.3f, Mathf.Min(h, 4.6f) * 0.5f + 1.6f, cz * 1.3f), new Vector3(0.2f, Mathf.Min(h, 4.6f) - 0.4f, 0.2f), 0.03f);
                    steel.Tube(new List<Vector3> { new Vector3(cx * 1.95f, 0.3f, cz * 1.2f), new Vector3(cx * 2.05f, 1.0f, cz * 1.2f), new Vector3(cx * 2.05f, 1.0f, cz * 0.2f) }, 0.07f, 6, null, false);
                }
                for (float y = 2.6f; y < h - 0.5f; y += 3.4f)
                {
                    // Spannbänder mit Schraubenköpfen
                    steel.Box(new Vector3(0, y, 0), new Vector3(2.9f, 0.3f, 2.9f), 0.05f);
                    for (int q = 0; q < 4; q++)
                        for (int e = -1; e <= 1; e++)
                        {
                            Vector3 n = Quaternion.Euler(0, q * 90f, 0) * Vector3.forward, t = Quaternion.Euler(0, q * 90f, 0) * Vector3.right;
                            steel.Sphere(n * 1.46f + t * e * 0.9f + Vector3.up * y, Vector3.one * 0.07f, 6, 4);
                        }
                }
                // Kabelpritsche und Leitungen an der Außenseite
                steel.Box(new Vector3(0.7f, h * 0.5f + 1.2f, -1.42f), new Vector3(0.5f, h - 1.6f, 0.08f));
                cable.Tube(new List<Vector3> { new Vector3(0.58f, 1.7f, -1.5f), new Vector3(0.58f, h * 0.5f, -1.52f), new Vector3(0.58f, h + 0.2f, -1.5f) }, 0.05f, 5, null, false);
                cable.Tube(new List<Vector3> { new Vector3(0.78f, 1.7f, -1.5f), new Vector3(0.8f, h * 0.5f, -1.53f), new Vector3(0.78f, h + 0.2f, -1.5f) }, 0.035f, 5, null, false);
                steel.Box(new Vector3(0.7f, 2.3f, -1.5f), new Vector3(0.7f, 0.9f, 0.3f), 0.03f);
                if (!broken)
                {
                    wall.Box(new Vector3(0, h + 0.5f, 0), new Vector3(3.4f, 0.9f, 3.4f), 0.16f);
                    for (int q = 0; q < 4; q++)
                    {
                        // Konsolen unter der Kopfplatte
                        Vector3 n = Quaternion.Euler(0, q * 90f, 0) * Vector3.forward;
                        steel.Tube(new List<Vector3> { n * 1.38f + Vector3.up * (h - 1.2f), n * 1.66f + Vector3.up * (h + 0.05f) }, 0.09f, 5, null, false);
                    }
                    // Hallenleuchte am Ausleger, zur Mitte gerichtet
                    steel.Tube(new List<Vector3> { new Vector3(-1.36f, 13.4f, 0), new Vector3(-3.4f, 13.9f, 0), new Vector3(-5.0f, 13.5f, 0) }, 0.09f, 6, null, false);
                    steel.Tube(new List<Vector3> { new Vector3(-1.36f, 14.6f, 0), new Vector3(-3.6f, 13.95f, 0) }, 0.03f, 4, null, false);
                    steel.Push(); steel.Translate(-5.2f, 13.25f, 0); steel.Rotate(0, 0, -28f); steel.Box(Vector3.zero, new Vector3(1.3f, 0.34f, 0.9f), 0.06f); steel.Pop();
                    lampGlow.Push(); lampGlow.Translate(-5.28f, 13.08f, 0); lampGlow.Rotate(0, 0, -28f); lampGlow.Box(Vector3.zero, new Vector3(1.1f, 0.04f, 0.72f)); lampGlow.Pop();
                }
                else
                {
                    // Bruchkante: verbogene Bewehrung ragt heraus
                    for (int q = 0; q < 9; q++)
                    {
                        Vector3 b = new Vector3(rng.Range(-1.1f, 1.1f), h + 0.2f, rng.Range(-1.1f, 1.1f));
                        Vector3 lean = new Vector3(rng.Range(-0.7f, 0.7f), 0, rng.Range(-0.7f, 0.7f));
                        rebar.Tube(new List<Vector3> { b + Vector3.down * 0.5f, b + Vector3.up * rng.Range(0.4f, 0.9f) + lean * 0.3f, b + Vector3.up * rng.Range(0.9f, 1.7f) + lean }, 0.035f, 5, null, false);
                    }
                    wall.Push(); wall.Translate(0, h + 0.2f, 0); wall.Rotate(rng.Range(-14f, 14f), rng.Range(0f, 90f), rng.Range(-14f, 14f));
                    wall.Box(new Vector3(0.3f, 0.1f, -0.2f), new Vector3(2.2f, 0.8f, 1.9f), 0.2f);
                    wall.Pop();
                }
                foreach (var mb in new[] { wall, steel, hazard, cable, rebar, lampGlow }) mb.Pop();
                if (broken)
                {
                    // abgebrochene Stücke am Boden, mit Bewehrung
                    for (int j = 0; j < 3; j++)
                    {
                        Vector3 q = p + new Vector3(rng.Range(-4f, 4f), 0.6f, rng.Range(-4f, 4f));
                        Quaternion rot = Quaternion.Euler(rng.Range(0, 80f), rng.Range(0, 360f), rng.Range(0, 60f));
                        Vector3 size = new Vector3(rng.Range(1.2f, 2.6f), rng.Range(0.8f, 1.6f), rng.Range(1.4f, 3f));
                        wall.Push(); wall.Translate(q); wall.Rotate(rot);
                        wall.Box(Vector3.zero, size, 0.14f);
                        wall.Pop();
                        rebar.Push(); rebar.Translate(q); rebar.Rotate(rot);
                        for (int e = 0; e < 4; e++)
                        {
                            Vector3 b = new Vector3(rng.Range(-0.4f, 0.4f) * size.x, rng.Range(-0.3f, 0.3f) * size.y, size.z * 0.5f);
                            rebar.Tube(new List<Vector3> { b - Vector3.forward * 0.3f, b + new Vector3(rng.Range(-0.2f, 0.2f), rng.Range(-0.1f, 0.3f), rng.Range(0.4f, 0.9f)) }, 0.03f, 4, null, false);
                        }
                        rebar.Pop();
                    }
                }
                else if (i % 2 == 0)
                {
                    beaconMesh.Seed(rng.Value);
                    beaconMesh.Cylinder(p + Vector3.up * (h + 0.95f), 0.5f, 0.42f, 0.7f, 12);
                    // Schutzkorb um das Warnlicht
                    for (int q = 0; q < 6; q++)
                    {
                        float ba = q * Mathf.PI / 3f;
                        Vector3 bd = new Vector3(Mathf.Cos(ba), 0, Mathf.Sin(ba));
                        steel.Tube(new List<Vector3> { p + bd * 0.62f + Vector3.up * (h + 0.95f), p + bd * 0.6f + Vector3.up * (h + 1.6f), p + bd * 0.2f + Vector3.up * (h + 1.95f) }, 0.025f, 4, null, false);
                    }
                    RobotParts.Torus(steel, p + Vector3.up * (h + 1.3f), Vector3.up, 0.62f, 0.022f, 12, 0);
                    lightSpots.Add(p * 0.72f + Vector3.up * 13f);
                }
            }

            // Kranbahn über der Halle: Fachwerkträger, Brücke, Laufkatze mit Seiltrommel, Hakenflasche, Ketten
            for (int s = -1; s <= 1; s += 2)
            {
                float len = R * 2f + 16f;
                steel.Box(new Vector3(0, 21f, s * 13f), new Vector3(len, 1.2f, 0.9f), 0.1f);
                steel.Box(new Vector3(0, 21.68f, s * 13f), new Vector3(len, 0.16f, 0.3f));
                steel.Tube(new List<Vector3> { new Vector3(-len * 0.5f, 18.9f, s * 13f), new Vector3(len * 0.5f, 18.9f, s * 13f) }, 0.14f, 6, null, true);
                int bays = 24;
                for (int q = 0; q < bays; q++)
                {
                    float x0 = -len * 0.5f + q * len / bays, x1 = x0 + len / bays;
                    steel.Tube(new List<Vector3> { new Vector3(x0, 20.4f, s * 13f), new Vector3((x0 + x1) * 0.5f, 18.9f, s * 13f), new Vector3(x1, 20.4f, s * 13f) }, 0.07f, 5, null, false);
                }
            }
            steel.Box(new Vector3(6f, 20.6f, 0), new Vector3(2.4f, 1.6f, 27f), 0.15f);
            for (int s = -1; s <= 1; s += 2)
            {
                hazard.Box(new Vector3(6f + s * 1.21f, 20.6f, 0), new Vector3(0.02f, 0.5f, 26f));
                // Geländer auf der Kranbrücke
                LineRail(steel, new Vector3(6f + s * 1.1f, 21.4f, -12.6f), new Vector3(6f + s * 1.1f, 21.4f, 12.6f), 1.0f, 1.8f);
            }
            steel.Box(new Vector3(6f, 19.4f, 3f), new Vector3(3f, 1.4f, 3.4f), 0.2f);
            steel.Push(); steel.Translate(6f, 19.1f, 3f); steel.Rotate(0, 0, 90f); steel.Cylinder(new Vector3(0, -1.2f, 0), 0.55f, 0.55f, 2.4f, 14); steel.Pop();
            for (int s = -1; s <= 1; s += 2) cable.Tube(new List<Vector3> { new Vector3(6f + s * 0.25f, 18.8f, 3f), new Vector3(6f + s * 0.25f, 11f, 3f) }, 0.05f, 6, null, false);
            hazard.Box(new Vector3(6f, 10.4f, 3f), new Vector3(1.2f, 1.2f, 0.5f), 0.12f);
            for (int s = -1; s <= 1; s += 2) { steel.Push(); steel.Translate(6f, 10.4f, 3f + s * 0.29f); steel.Rotate(90f, 0, 0); steel.Cylinder(new Vector3(0, -0.04f, 0), 0.48f, 0.48f, 0.08f, 14); steel.Pop(); }
            steel.Tube(new List<Vector3> { new Vector3(6f, 9.9f, 3f), new Vector3(6.5f, 9.0f, 3f), new Vector3(6f, 8.3f, 3f), new Vector3(5.5f, 8.8f, 3f) }, 0.16f, 8, null, true);
            // Ketten an der Brücke
            for (int q = 0; q < 4; q++)
            {
                float z = -9f + q * 4.4f, len2 = 3.5f + (q * 37 % 5) * 0.9f;
                for (float y = 0; y < len2; y += 0.22f)
                {
                    steel.Push(); steel.Translate(6.9f, 19.7f - y, z); steel.Rotate(0, ((int)(y / 0.22f) % 2) * 90f, 0);
                    steel.Box(Vector3.zero, new Vector3(0.13f, 0.24f, 0.035f));
                    steel.Pop();
                }
                steel.Tube(new List<Vector3> { new Vector3(6.9f, 19.7f - len2, z), new Vector3(7.08f, 19.45f - len2, z), new Vector3(6.9f, 19.25f - len2, z), new Vector3(6.75f, 19.42f - len2, z) }, 0.04f, 5, null, false);
            }
            // zweite Laufkatze mit Gießpfanne, hoch über dem freien Boden
            {
                Vector3 lp = new Vector3(-19f, 0, -8f);
                steel.Box(new Vector3(lp.x, 20.6f, 0), new Vector3(2f, 1.4f, 27f), 0.15f);
                steel.Box(new Vector3(lp.x, 19.5f, lp.z), new Vector3(2.6f, 1.2f, 3f), 0.2f);
                for (int s = -1; s <= 1; s += 2)
                {
                    cable.Tube(new List<Vector3> { new Vector3(lp.x, 18.9f, lp.z + s * 1.0f), new Vector3(lp.x, 15.3f, lp.z + s * 1.9f) }, 0.05f, 6, null, false);
                    // Gehänge: Bügel zu den Tragzapfen
                    steel.Tube(new List<Vector3> { new Vector3(lp.x, 15.4f, lp.z + s * 1.9f), new Vector3(lp.x, 12.2f, lp.z + s * 2.25f) }, 0.12f, 6, null, false);
                    steel.Push(); steel.Translate(lp.x, 12.2f, lp.z + s * 2.05f); steel.Rotate(90f, 0, 0); steel.Cylinder(new Vector3(0, -0.3f, 0), 0.3f, 0.3f, 0.6f, 10); steel.Pop();
                }
                steel.Box(new Vector3(lp.x, 15.4f, lp.z), new Vector3(0.4f, 0.4f, 4.2f), 0.08f);
                steel.Push(); steel.Translate(lp.x, 10.2f, lp.z);
                steel.Lathe(new List<Vector2> { new Vector2(0.2f, 0f), new Vector2(1.45f, 0.1f), new Vector2(1.6f, 0.5f), new Vector2(1.95f, 3.3f), new Vector2(2.05f, 3.4f), new Vector2(1.85f, 3.4f), new Vector2(1.5f, 0.7f), new Vector2(0.2f, 0.6f) }, 20, false);
                for (int q = 0; q < 3; q++) RobotParts.Torus(steel, new Vector3(0, 0.9f + q * 1.0f, 0), Vector3.up, 1.68f + q * 0.13f, 0.07f, 20, 0);
                steel.Box(new Vector3(1.95f, 3.2f, 0), new Vector3(0.7f, 0.3f, 0.7f), 0.08f);      // Ausguss
                steel.Pop();
                glow.Cylinder(new Vector3(lp.x, 12.9f, lp.z), 1.78f, 1.78f, 0.05f, 20, false, true);
            }

            Emit(root.transform, "Giesshalle Stahl", steel, Forge.LoadMat("StahlDunkel"));
            Emit(root.transform, "Giesshalle Saeulen", wall, Forge.LoadMat("BetonDunkel"));
            Emit(root.transform, "Giesshalle Warnfarbe", hazard, Forge.LoadMat("Warnlack"), false);
            Emit(root.transform, "Giesshalle Riffelblech", plate, Forge.LoadMat("Gitterrost"), false);
            Emit(root.transform, "Giesshalle Leitungen", cable, Forge.LoadMat("Kabel"), false);
            Emit(root.transform, "Giesshalle Bewehrung", rebar, Forge.LoadMat("Rost"), false);
            EmitGlow(root.transform, "Giesshalle Glut", glow, Forge.LoadMat("Glut"));
            EmitGlow(root.transform, "Giesshalle Leuchten", lampGlow, Forge.LoadMat("LichtWarm"));
            var beaconGo = EmitGlow(root.transform, "Giesshalle Warnlicht", beaconMesh, Forge.LoadMat("LichtWarnRot"));

            var lights = new List<Light>();
            foreach (var lp in lightSpots)
            {
                var l = Forge.Child(root.transform, "Hallenlicht " + lights.Count, lp).AddComponent<Light>();
                l.type = LightType.Point; l.range = 46f; l.intensity = 60f; l.color = new Color(1f, 0.45f, 0.16f); l.shadows = LightShadows.None;
                lights.Add(l);
            }

            var arena = root.AddComponent<WardenArena>();
            arena.lights = lights.ToArray();
            arena.beacons = new[] { beaconGo.GetComponent<Renderer>() };
            arena.line = line;
            arena.radius = R + 3f;
            // Raumklang der Gießhalle: Schüsse und Schritte hallen lange nach
            var reverb = root.AddComponent<AudioReverbZone>();
            reverb.reverbPreset = AudioReverbPreset.Hangar;
            reverb.minDistance = 34f; reverb.maxDistance = 58f;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RobotKit.PrefabFolder}/THE WARDEN.prefab");
            if (prefab == null) { Forge.Fail("THE WARDEN fehlt – erst die Gegner bauen"); return; }
            var boss = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            boss.transform.localPosition = new Vector3(0, 0.76f, 0);
            boss.transform.localRotation = Quaternion.Euler(0, 180f - Mathf.Atan2(c.x, c.z - 38f * k) * Mathf.Rad2Deg, 0);
            arena.warden = boss.GetComponent<Warden>();
        }
    }
}
