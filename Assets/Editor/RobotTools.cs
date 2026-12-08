using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using static Y2555.EditorTools.RobotKit;
using static Y2555.EditorTools.RobotParts;

namespace Y2555.EditorTools
{
    /// <summary>Werkzeuge und Waffen der Baukasten-Roboter. Alles zeigt vom Drehpunkt aus entlang +Z.</summary>
    public static class RobotTools
    {
        static readonly Color White = new Color(0.86f, 0.85f, 0.8f), Black = new Color(0.07f, 0.07f, 0.08f);

        /// <summary>Ausleger: Schultertrommel, Doppelholm mit Stegen, Deckblech, Hubzylinder, Handgelenk.</summary>
        static void Boom(MeshBuilder tm, float al, float k, int slot)
        {
            Joint(tm, Vector3.zero, 0.055f * k, 0.08f * k);
            tm.Sub(Frame);
            for (int s = -1; s <= 1; s += 2) tm.Box(new Vector3(s * 0.024f * k, 0, al * 0.5f), new Vector3(0.012f * k, 0.05f * k, al), 0.004f * k);
            for (int i = 0; i < 3; i++) tm.Box(new Vector3(0, 0, al * (0.25f + i * 0.25f)), new Vector3(0.05f * k, 0.022f * k, 0.02f * k));
            tm.Sub(slot);
            tm.Box(new Vector3(0, 0.03f * k, al * 0.46f), new Vector3(0.066f * k, 0.02f * k, al * 0.62f), 0.007f * k);
            Bolt(tm, new Vector3(0, 0.04f * k, al * 0.2f), Vector3.up, 0.005f * k);
            Bolt(tm, new Vector3(0, 0.04f * k, al * 0.72f), Vector3.up, 0.005f * k);
            Piston(tm, new Vector3(0, -0.045f * k, 0.03f * k), new Vector3(0, -0.024f * k, al * 0.8f), 0.011f * k);
            Joint(tm, new Vector3(0, 0, al), 0.036f * k, 0.074f * k);
            Hose(tm, new Vector3(0.034f * k, 0.02f * k, 0.02f * k), new Vector3(0.034f * k, 0.012f * k, al * 0.92f), Vector3.down * 0.03f * k, 0.007f * k);
        }

        public static void Build(MeshBuilder tm, MeshBuilder decals, RobotSpec s, float tw, float tl, float k, ref Rng rng)
        {
            float al = 0.42f * k;
            switch (s.tool)
            {
                case ToolKind.Shears:
                {
                    Boom(tm, al, k, Second);
                    // Getriebekasten
                    tm.Sub(Second); tm.Box(new Vector3(0, 0, al + 0.06f * k), new Vector3(0.075f * k, 0.066f * k, 0.11f * k), 0.012f * k);
                    Face(tm, new Vector3(0, 0.034f * k, al + 0.06f * k), Vector3.up, Vector3.forward); Stripe(tm, 0.06f * k, 0.03f * k, 0.002f * k); tm.Pop();
                    tm.Sub(Accent); tm.Box(new Vector3(0, 0.02f * k, al + 0.28f * k), new Vector3(0.02f * k, 0.012f * k, 0.32f * k), 0.003f * k);
                    // Messerbalken mit Zähnen beidseits
                    tm.Sub(Metal);
                    tm.Box(new Vector3(0, 0.004f * k, al + 0.3f * k), new Vector3(0.03f * k, 0.006f * k, 0.38f * k));
                    tm.Box(new Vector3(0, -0.004f * k, al + 0.3f * k), new Vector3(0.03f * k, 0.006f * k, 0.38f * k));
                    for (int i = 0; i < 11; i++)
                        for (int sx = -1; sx <= 1; sx += 2)
                        {
                            tm.Push(); tm.Translate(sx * 0.024f * k, (i % 2 == 0 ? 0.004f : -0.004f) * k, al + 0.13f * k + i * 0.033f * k); tm.Rotate(0, 45f, 0);
                            tm.Box(Vector3.zero, new Vector3(0.022f * k, 0.005f * k, 0.022f * k));
                            tm.Pop();
                        }
                    break;
                }
                case ToolKind.Welder:
                {
                    Boom(tm, al, k, Main);
                    // Brenner: Griffstück, gebogener Hals, Kupferdüse, Blendschutz
                    tm.Sub(Frame); tm.Box(new Vector3(0, 0, al + 0.05f * k), new Vector3(0.05f * k, 0.05f * k, 0.1f * k), 0.012f * k);
                    tm.Sub(Metal);
                    tm.Tube(new List<Vector3> { new Vector3(0, 0, al + 0.1f * k), new Vector3(0, 0.0f, al + 0.16f * k), new Vector3(0, -0.02f * k, al + 0.21f * k), new Vector3(0, -0.05f * k, al + 0.24f * k) }, 0.011f * k, 8, null, false);
                    tm.Sub(Copper);
                    tm.Push(); tm.Translate(0, -0.05f * k, al + 0.24f * k); tm.Rotate(140f, 0, 0); tm.Cylinder(Vector3.zero, 0.015f * k, 0.008f * k, 0.045f * k, 8); tm.Pop();
                    tm.Sub(Glass);
                    tm.Push(); tm.Translate(0, 0.045f * k, al + 0.13f * k); tm.Rotate(-28f, 0, 0); tm.Box(Vector3.zero, new Vector3(0.1f * k, 0.07f * k, 0.006f * k), 0.002f * k); tm.Pop();
                    tm.Sub(Frame);
                    tm.Push(); tm.Translate(0, 0.045f * k, al + 0.128f * k); tm.Rotate(-28f, 0, 0); tm.Box(Vector3.zero, new Vector3(0.112f * k, 0.082f * k, 0.004f * k)); tm.Pop();
                    // Gasflasche unter dem Ausleger
                    tm.Push(); tm.Translate(0, -0.085f * k, 0.06f * k); tm.Rotate(90f, 0, 0); Tank(tm, Vector3.zero, 0.03f * k, al * 0.62f, Accent); tm.Pop();
                    Hose(tm, new Vector3(0, -0.085f * k, 0.06f * k + al * 0.66f), new Vector3(0, -0.02f * k, al + 0.02f * k), Vector3.down * 0.03f * k, 0.006f * k);
                    Hose(tm, new Vector3(-0.034f * k, 0.02f * k, 0.03f * k), new Vector3(-0.02f * k, 0.01f * k, al + 0.03f * k), Vector3.down * 0.04f * k, 0.006f * k, Copper);
                    break;
                }
                case ToolKind.Gripper:
                {
                    Boom(tm, al, k, Second);
                    tm.Sub(Metal);
                    tm.Push(); tm.Translate(0, 0, al + 0.02f * k); tm.Rotate(90f, 0, 0); tm.Cylinder(Vector3.zero, 0.034f * k, 0.03f * k, 0.03f * k, 12); tm.Pop();
                    tm.Sub(Second); tm.Box(new Vector3(0, 0, al + 0.07f * k), new Vector3(0.07f * k, 0.06f * k, 0.05f * k), 0.012f * k);
                    // drei Finger mit je zwei Gliedern
                    for (int i = 0; i < 3; i++)
                    {
                        tm.Push(); tm.Translate(0, 0, al + 0.09f * k); tm.Rotate(0, 0, i * 120f + 90f); tm.Translate(0.028f * k, 0, 0); tm.Rotate(0, 24f, 0);
                        tm.Sub(Frame); tm.Box(new Vector3(0, 0, 0.04f * k), new Vector3(0.016f * k, 0.026f * k, 0.08f * k), 0.004f * k);
                        Joint(tm, new Vector3(0, 0, 0.0f), 0.012f * k, 0.03f * k);
                        tm.Translate(0, 0, 0.08f * k); tm.Rotate(0, -46f, 0);
                        Joint(tm, Vector3.zero, 0.011f * k, 0.028f * k);
                        tm.Sub(Main); tm.Box(new Vector3(0, 0, 0.035f * k), new Vector3(0.014f * k, 0.024f * k, 0.07f * k), 0.004f * k);
                        tm.Sub(Rubber); tm.Box(new Vector3(-0.008f * k, 0, 0.045f * k), new Vector3(0.006f * k, 0.022f * k, 0.04f * k), 0.002f * k);
                        tm.Pop();
                    }
                    break;
                }
                case ToolKind.Basket:
                {
                    // Drahtkorb auf dem Rücken, voller Fundstücke
                    float bw = tw * 0.76f, bh = 0.26f * k, hw = bw * 0.5f;
                    tm.Sub(Frame);
                    tm.Box(new Vector3(0, 0.012f * k, 0), new Vector3(bw + 0.02f * k, 0.024f * k, bw + 0.02f * k), 0.006f * k);
                    tm.Sub(Metal);
                    var rim = new List<Vector3> { new Vector3(-hw, bh, -hw), new Vector3(hw, bh, -hw), new Vector3(hw, bh, hw), new Vector3(-hw, bh, hw), new Vector3(-hw, bh, -hw) };
                    tm.Tube(rim, 0.008f * k, 6, null, false);
                    var mid = new List<Vector3>();
                    foreach (var p in rim) mid.Add(new Vector3(p.x, bh * 0.52f, p.z));
                    tm.Tube(mid, 0.004f * k, 5, null, false);
                    for (int side = 0; side < 4; side++)
                        for (int i = 0; i <= 6; i++)
                        {
                            float t = -hw + i * bw / 6f;
                            Vector3 p = side == 0 ? new Vector3(t, 0, -hw) : side == 1 ? new Vector3(t, 0, hw) : side == 2 ? new Vector3(-hw, 0, t) : new Vector3(hw, 0, t);
                            tm.Cylinder(p + Vector3.up * 0.02f * k, (i == 0 || i == 6 ? 0.007f : 0.0035f) * k, (i == 0 || i == 6 ? 0.007f : 0.0035f) * k, bh - 0.02f * k, 5);
                        }
                    // Fundstücke: Zahnrad, Rohrstück, Spule, Platine, Dose
                    tm.Sub(Metal);
                    tm.Push(); tm.Translate(-hw * 0.4f, 0.07f * k, hw * 0.2f); tm.Rotate(62f, 20f, 0);
                    tm.Cylinder(Vector3.zero, 0.05f * k, 0.05f * k, 0.014f * k, 12);
                    for (int i = 0; i < 10; i++) { tm.Push(); tm.Rotate(0, i * 36f, 0); tm.Box(new Vector3(0.054f * k, 0.007f * k, 0), new Vector3(0.016f * k, 0.014f * k, 0.014f * k)); tm.Pop(); }
                    tm.Pop();
                    tm.Push(); tm.Translate(hw * 0.3f, 0.06f * k, -hw * 0.3f); tm.Rotate(80f, 50f, 0); tm.Cylinder(Vector3.zero, 0.024f * k, 0.024f * k, 0.16f * k, 8); tm.Pop();
                    tm.Sub(Copper);
                    tm.Push(); tm.Translate(hw * 0.36f, 0.05f * k, hw * 0.4f); tm.Rotate(10f, 0, 20f); tm.Cylinder(Vector3.zero, 0.032f * k, 0.032f * k, 0.05f * k, 10); tm.Pop();
                    tm.Sub(Accent);
                    tm.Push(); tm.Translate(-hw * 0.2f, 0.1f * k, -hw * 0.36f); tm.Rotate(30f, 40f, 12f); tm.Box(Vector3.zero, new Vector3(0.1f * k, 0.008f * k, 0.07f * k)); tm.Pop();
                    tm.Sub(Second);
                    tm.Push(); tm.Translate(0, 0.045f * k, 0); tm.Rotate(0, 30f, 84f); tm.Cylinder(Vector3.zero, 0.03f * k, 0.03f * k, 0.08f * k, 10); tm.Pop();
                    tm.Sub(Rubber);
                    Torus(tm, new Vector3(hw * 0.1f, 0.12f * k, hw * 0.1f), new Vector3(0.3f, 1f, 0.2f).normalized, 0.05f * k, 0.012f * k, 12, Rubber);
                    break;
                }
                case ToolKind.Crate:
                {
                    // Frachtkiste: Rippen, Eckbeschläge, Deckel mit Griffen, Spanngurte
                    float cw = tw * 0.86f, ch = 0.4f * k, cl = tl * 0.6f;
                    tm.Sub(Accent); tm.Box(new Vector3(0, ch * 0.5f, 0), new Vector3(cw, ch, cl), 0.02f * k);
                    tm.Sub(Second); tm.Box(new Vector3(0, ch * 0.94f, 0), new Vector3(cw + 0.016f * k, ch * 0.14f, cl + 0.016f * k), 0.014f * k);
                    tm.Sub(Frame);
                    for (int i = -1; i <= 1; i++)
                    {
                        tm.Box(new Vector3(i * cw * 0.3f, ch * 0.44f, cl * 0.5f), new Vector3(0.022f * k, ch * 0.8f, 0.012f * k), 0.003f * k);
                        tm.Box(new Vector3(i * cw * 0.3f, ch * 0.44f, -cl * 0.5f), new Vector3(0.022f * k, ch * 0.8f, 0.012f * k), 0.003f * k);
                    }
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int i = -1; i <= 1; i += 2) tm.Box(new Vector3(sx * cw * 0.5f, ch * 0.44f, i * cl * 0.26f), new Vector3(0.012f * k, ch * 0.8f, 0.022f * k), 0.003f * k);
                    tm.Sub(Metal);
                    for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = 0; sy <= 1; sy++)
                    for (int sz = -1; sz <= 1; sz += 2)
                        tm.Box(new Vector3(sx * cw * 0.5f, sy * ch + (sy == 0 ? 0.02f : -0.01f) * k, sz * cl * 0.5f), new Vector3(0.05f * k, 0.05f * k, 0.05f * k), 0.008f * k);
                    for (int sx = -1; sx <= 1; sx += 2) Handle(tm, new Vector3(sx * cw * 0.28f, ch * 1.01f, -cl * 0.12f), new Vector3(sx * cw * 0.28f, ch * 1.01f, cl * 0.12f), Vector3.up, 0.03f * k, 0.006f * k);
                    // Gurte mit Schnallen
                    tm.Sub(Rubber);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        tm.Box(new Vector3(0, ch * 0.5f, i * cl * 0.26f), new Vector3(cw + 0.012f * k, ch + 0.012f * k, 0.036f * k), 0.004f * k);
                        tm.Sub(Metal); tm.Box(new Vector3(cw * 0.5f + 0.008f * k, ch * 0.6f, i * cl * 0.26f), new Vector3(0.01f * k, 0.05f * k, 0.046f * k), 0.002f * k); tm.Sub(Rubber);
                    }
                    Face(tm, new Vector3(0, ch * 0.3f, cl * 0.5f + 0.001f), Vector3.forward, Vector3.up); Stripe(tm, cw * 0.52f, 0.03f * k, 0.002f * k); tm.Pop();
                    Decal(decals, new Vector3(cw * 0.5f + 0.001f, ch * 0.46f, 0), Vector3.right, Vector3.up, 0.05f * k, rng.Pick("WERK 2", "WERK 5", "LOS 88"), White);
                    Decal(decals, new Vector3(-cw * 0.5f - 0.001f, ch * 0.46f, 0), Vector3.left, Vector3.up, 0.07f * k, MarkForge.Arrow, White);
                    Decal(decals, new Vector3(cw * 0.16f, ch * 0.62f, -cl * 0.5f - 0.001f), Vector3.back, Vector3.up, 0.03f * k, MarkForge.Barcode, Black);
                    break;
                }
                case ToolKind.Lamp:
                {
                    // Scheinwerfer in einer Gabel: Kühlrippen, Reflektortopf, Schutzkorb, Griff
                    Joint(tm, Vector3.zero, 0.04f * k, 0.06f * k);
                    tm.Sub(Frame);
                    for (int sx = -1; sx <= 1; sx += 2) tm.Box(new Vector3(sx * 0.095f * k, 0, 0.05f * k), new Vector3(0.01f * k, 0.03f * k, 0.12f * k), 0.003f * k);
                    tm.Box(new Vector3(0, 0, -0.01f * k), new Vector3(0.2f * k, 0.026f * k, 0.014f * k), 0.003f * k);
                    tm.Push(); tm.Rotate(90f, 0, 0);
                    tm.Sub(Frame); tm.Cylinder(Vector3.zero, 0.05f * k, 0.09f * k, 0.14f * k, 16, true, false);
                    // Reflektor: nach innen gewölbter Spiegel, vorn offen
                    tm.Sub(Chrome);
                    tm.Lathe(new List<Vector2> { new Vector2(0.088f * k, 0.139f * k), new Vector2(0.074f * k, 0.1f * k), new Vector2(0.05f * k, 0.06f * k), new Vector2(0.02f * k, 0.04f * k), new Vector2(0, 0.036f * k) }, 16);
                    tm.Sub(Metal);
                    for (int i = 0; i < 4; i++) tm.Cylinder(new Vector3(0, 0.008f * k + i * 0.014f * k, 0), 0.066f * k + i * 0.006f * k, 0.066f * k + i * 0.006f * k, 0.004f * k, 14);
                    tm.Cylinder(new Vector3(0, 0.132f * k, 0), 0.096f * k, 0.096f * k, 0.014f * k, 16, false, false);
                    tm.Cylinder(new Vector3(0, -0.02f * k, 0), 0.03f * k, 0.03f * k, 0.03f * k, 8);
                    tm.Pop();
                    // Schutzkorb
                    tm.Sub(Metal);
                    Torus(tm, new Vector3(0, 0, 0.185f * k), Vector3.forward, 0.05f * k, 0.004f * k, 12);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI * 0.5f + 0.78f;
                        Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                        tm.Tube(new List<Vector3> { d * 0.094f * k + Vector3.forward * 0.146f * k, d * 0.086f * k + Vector3.forward * 0.172f * k, d * 0.05f * k + Vector3.forward * 0.185f * k }, 0.004f * k, 5, null, false);
                    }
                    Handle(tm, new Vector3(0, 0.07f * k, 0.03f * k), new Vector3(0, 0.086f * k, 0.12f * k), Vector3.up, 0.028f * k, 0.005f * k);
                    Hose(tm, new Vector3(0, -0.01f * k, -0.03f * k), new Vector3(-0.06f * k, -0.06f * k, -0.06f * k), Vector3.down * 0.02f * k, 0.007f * k);
                    break;
                }
                case ToolKind.Gun:
                case ToolKind.TwinGun:
                case ToolKind.Cannon:
                    Gun(tm, decals, s, k, ref rng);
                    break;
            }
        }

        /// <summary>
        /// Länge einer Waffe je Größeneinheit. Kampfmaschinen tragen lange Rohre, die weit über den Rumpf hinausragen –
        /// man soll schon am Umriss sehen, wer bewaffnet ist.
        /// </summary>
        public static float GunLength(RobotSpec s)
        {
            if (s.tool == ToolKind.Cannon) return 0.9f;
            if (s.cls == Y2555.Robots.RobotClass.Wasp) return 0.62f;
            return s.feral || s.armor ? 0.76f : 0.64f;
        }

        static void Gun(MeshBuilder tm, MeshBuilder decals, RobotSpec s, float k, ref Rng rng)
        {
            bool cannon = s.tool == ToolKind.Cannon;
            float gl = GunLength(s) * k, gr = (cannon ? 0.07f : 0.04f) * k;
            float rw = cannon ? 0.2f * k : 0.11f * k, rh = cannon ? 0.2f * k : 0.12f * k;
            Joint(tm, Vector3.zero, 0.07f * k, rw + 0.03f * k);
            // Verschlussgehäuse mit Deckel, Seitenplatten und Kühlschlitzen
            tm.Sub(Frame); tm.Box(new Vector3(0, 0, gl * 0.28f), new Vector3(rw, rh, gl * 0.62f), 0.02f * k);
            tm.Sub(Main); tm.Box(new Vector3(0, rh * 0.52f, gl * 0.25f), new Vector3(rw * 1.1f, rh * 0.3f, gl * 0.44f), 0.014f * k);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                tm.Sub(Second); tm.Box(new Vector3(sx * rw * 0.52f, -rh * 0.08f, gl * 0.3f), new Vector3(rw * 0.12f, rh * 0.62f, gl * 0.4f), 0.008f * k);
                Bolt(tm, new Vector3(sx * rw * 0.59f, rh * 0.12f, gl * 0.14f), Vector3.right * sx, 0.006f * k);
                Bolt(tm, new Vector3(sx * rw * 0.59f, rh * 0.12f, gl * 0.46f), Vector3.right * sx, 0.006f * k);
                Bolt(tm, new Vector3(sx * rw * 0.59f, -rh * 0.28f, gl * 0.14f), Vector3.right * sx, 0.006f * k);
                Bolt(tm, new Vector3(sx * rw * 0.59f, -rh * 0.28f, gl * 0.46f), Vector3.right * sx, 0.006f * k);
            }
            Face(tm, new Vector3(0, rh * 0.67f, gl * 0.16f), Vector3.up, Vector3.forward); Vent(tm, rw * 0.6f, gl * 0.14f, 4, k * 0.7f); tm.Pop();
            // Rohre: Seelenrohr, Kühlmantel mit Ringen, Mündungsbremse
            int barrels = s.tool == ToolKind.TwinGun ? 2 : 1;
            for (int i = 0; i < barrels; i++)
            {
                float ox = barrels == 2 ? (i == 0 ? -0.035f : 0.035f) * k : 0f;
                tm.Push(); tm.Translate(ox, 0, gl * 0.5f); tm.Rotate(90f, 0, 0);
                tm.Sub(Metal); tm.Cylinder(Vector3.zero, gr, gr * 0.92f, gl * 0.5f, 12);
                tm.Sub(Frame); tm.Cylinder(new Vector3(0, gl * 0.06f, 0), gr * 1.45f, gr * 1.35f, gl * 0.22f, 12);
                tm.Sub(Metal);
                for (int r = 0; r < 4; r++) tm.Cylinder(new Vector3(0, gl * (0.085f + r * 0.05f), 0), gr * 1.52f, gr * 1.52f, gl * 0.012f, 12, false, false);
                tm.Sub(Frame);
                tm.Cylinder(new Vector3(0, gl * 0.42f, 0), gr * 1.5f, gr * 1.5f, gl * 0.09f, 12);
                tm.Sub(Glass);
                tm.Cylinder(new Vector3(0, gl * 0.5f, 0), gr * 0.7f, gr * 0.7f, gl * 0.004f, 10);
                for (int r = 0; r < 2; r++) tm.Box(new Vector3(0, gl * (0.445f + r * 0.035f), 0), new Vector3(gr * 3.04f, gl * 0.016f, gr * 0.8f));
                tm.Pop();
            }
            // Munitionskasten mit Gurtzuführung
            tm.Sub(Second); tm.Box(new Vector3(-rw * 0.5f - 0.05f * k, -rh * 0.1f, gl * 0.2f), new Vector3(0.08f * k, rh * 0.9f, gl * 0.3f), 0.012f * k);
            tm.Sub(Metal);
            tm.Tube(new List<Vector3> { new Vector3(-rw * 0.5f - 0.05f * k, rh * 0.36f, gl * 0.2f), new Vector3(-rw * 0.5f - 0.04f * k, rh * 0.62f, gl * 0.22f), new Vector3(-rw * 0.2f, rh * 0.7f, gl * 0.26f) }, 0.016f * k, 6, null, false);
            Face(tm, new Vector3(-rw * 0.5f - 0.091f * k, -rh * 0.1f, gl * 0.2f), Vector3.left, Vector3.up); Stripe(tm, gl * 0.2f, 0.022f * k, 0.002f * k); tm.Pop();
            // Zieloptik
            LensBarrel(tm, new Vector3(rw * 0.3f, rh * 0.5f + 0.03f * k, gl * 0.2f), 0.017f * k, 0.09f * k);
            tm.Sub(Frame); tm.Box(new Vector3(rw * 0.3f, rh * 0.5f + 0.012f * k, gl * 0.24f), new Vector3(0.02f * k, 0.03f * k, 0.05f * k), 0.004f * k);
            tm.Sub(Glass); tm.Push(); tm.Translate(rw * 0.3f, rh * 0.5f + 0.03f * k, gl * 0.2f + 0.075f * k); Disc(tm, 0.015f * k, 10); tm.Pop();
            Hose(tm, new Vector3(0, -rh * 0.4f, 0.02f * k), new Vector3(-0.08f * k, -0.02f * k, -0.1f * k), Vector3.down * 0.04f * k, 0.012f * k);
            if (cannon)
            {
                // Rücklaufzylinder, Schutzschild, Warnanstrich
                for (int sx = -1; sx <= 1; sx += 2) Piston(tm, new Vector3(sx * gr * 1.7f, -gr * 0.4f, gl * 0.34f), new Vector3(sx * gr * 1.7f, -gr * 0.4f, gl * 0.8f), 0.016f * k, 0.5f);
                // Rohrblende: zwei Schrägplatten über und unter dem Rohr, seitliche Wangen
                tm.Push(); tm.Translate(0, 0, gl * 0.58f);
                tm.Sub(Main);
                tm.Push(); tm.Translate(0, gr * 2.2f, 0); tm.Rotate(-30f, 0, 0); tm.Box(Vector3.zero, new Vector3(rw * 1.5f, gr * 2.7f, 0.035f * k), 0.012f * k); tm.Pop();
                tm.Push(); tm.Translate(0, -gr * 2.2f, 0); tm.Rotate(30f, 0, 0); tm.Box(Vector3.zero, new Vector3(rw * 1.5f, gr * 2.7f, 0.035f * k), 0.012f * k); tm.Pop();
                tm.Sub(Second);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    tm.Push(); tm.Translate(sx * rw * 0.8f, 0, -0.03f * k); tm.Rotate(0, sx * -26f, 0);
                    tm.Box(Vector3.zero, new Vector3(0.035f * k, gr * 5f, rw * 0.5f), 0.012f * k);
                    tm.Pop();
                    Bolt(tm, new Vector3(sx * rw * 0.62f, gr * 2.4f, 0.02f * k), new Vector3(0, 0.5f, 0.86f), 0.012f * k);
                    Bolt(tm, new Vector3(sx * rw * 0.62f, -gr * 2.4f, 0.02f * k), new Vector3(0, -0.5f, 0.86f), 0.012f * k);
                }
                tm.Pop();
                tm.Sub(Hazard);
                tm.Push(); tm.Translate(0, 0, gl * 0.5f); tm.Rotate(90f, 0, 0); tm.Cylinder(new Vector3(0, gl * 0.36f, 0), gr * 1.06f, gr * 1.04f, gl * 0.05f, 12, false, false); tm.Pop();
                Decal(decals, new Vector3(rw * 0.56f + 0.001f, -rh * 0.08f, gl * 0.3f), Vector3.right, Vector3.up, 0.04f * k, "ACHTUNG", White);
            }
        }

        /// <summary>Schild am linken Arm schwerer Einheiten.</summary>
        public static void Shield(MeshBuilder lm, float k)
        {
            Joint(lm, Vector3.zero, 0.07f * k, 0.09f * k);
            lm.Sub(Frame); lm.Box(new Vector3(0, 0, 0.1f * k), new Vector3(0.05f * k, 0.06f * k, 0.2f * k), 0.01f * k);
            lm.Sub(Second); lm.Box(new Vector3(0, -0.02f * k, 0.2f * k), new Vector3(0.32f * k, 0.52f * k, 0.03f * k), 0.012f * k);
            lm.Sub(Main); lm.Box(new Vector3(0, 0.08f * k, 0.222f * k), new Vector3(0.26f * k, 0.22f * k, 0.02f * k), 0.008f * k);
            lm.Sub(Frame);
            for (int i = -1; i <= 1; i += 2) lm.Box(new Vector3(i * 0.1f * k, -0.14f * k, 0.22f * k), new Vector3(0.02f * k, 0.22f * k, 0.014f * k), 0.004f * k);
            lm.Sub(Glass); lm.Box(new Vector3(0, 0.1f * k, 0.234f * k), new Vector3(0.16f * k, 0.03f * k, 0.004f * k));
            Face(lm, new Vector3(0, -0.24f * k, 0.216f * k), Vector3.forward, Vector3.up); Stripe(lm, 0.3f * k, 0.03f * k, 0.002f * k); lm.Pop();
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2) Bolt(lm, new Vector3(sx * 0.13f * k, -0.02f * k + sy * 0.22f * k, 0.216f * k), Vector3.forward, 0.008f * k);
        }

        /// <summary>
        /// Angeschweißter Schrottpanzer der außer Kontrolle geratenen Maschinen: überlappende Bleche, Reste von Warnlack,
        /// quer aufgeschweißte Stäbe, Schweißraupen und Stacheln. size ist die Hülle, die dünnste Achse die Plattennormale.
        /// </summary>
        public static void ScrapPlate(MeshBuilder pm, Vector3 size, Vector3 outward, float k, ref Rng rng)
        {
            int thin = size.x <= size.y && size.x <= size.z ? 0 : (size.y <= size.z ? 1 : 2);
            int a1 = (thin + 1) % 3, a2 = (thin + 2) % 3;
            Vector3 n = Vector3.zero; n[thin] = outward[thin] >= 0f ? 1f : -1f;
            float t = size[thin];
            Vector3 V(float u, float v, float w) { Vector3 r = Vector3.zero; r[a1] = u; r[a2] = v; r[thin] = w * n[thin]; return r; }
            Vector3 S(float u, float v, float w) { Vector3 r = Vector3.zero; r[a1] = u; r[a2] = v; r[thin] = w; return r; }
            void Tilt(float deg) { Vector3 e = Vector3.zero; e[thin] = deg; pm.Rotate(e.x, e.y, e.z); }
            // Grundblech und zwei aufgedoppelte Bleche
            pm.Sub(Main);
            pm.Push(); pm.Translate(V(-size[a1] * 0.1f, 0, 0)); Tilt(rng.Range(-4f, 4f));
            pm.Box(Vector3.zero, S(size[a1] * 0.78f, size[a2] * 0.92f, t), 0.012f * k);
            pm.Pop();
            pm.Sub(Second);
            pm.Push(); pm.Translate(V(size[a1] * 0.24f, size[a2] * rng.Range(-0.14f, 0.14f), t * 0.7f)); Tilt(rng.Range(-13f, 13f));
            pm.Box(Vector3.zero, S(size[a1] * 0.5f, size[a2] * 0.62f, t * 0.7f), 0.01f * k);
            pm.Pop();
            pm.Sub(Main);
            pm.Push(); pm.Translate(V(-size[a1] * 0.26f, size[a2] * rng.Range(-0.2f, 0.2f), t * 0.75f)); Tilt(rng.Range(-20f, 20f));
            pm.Box(Vector3.zero, S(size[a1] * 0.3f, size[a2] * 0.4f, t * 0.5f), 0.008f * k);
            pm.Pop();
            // Rest eines Warnanstrichs
            pm.Sub(Hazard);
            pm.Push(); pm.Translate(V(size[a1] * rng.Range(-0.2f, 0.05f), size[a2] * 0.3f, t * 0.52f)); Tilt(rng.Range(-6f, 6f));
            pm.Box(Vector3.zero, S(size[a1] * 0.4f, size[a2] * 0.16f, 0.006f * k), 0.002f * k);
            pm.Pop();
            // quer aufgeschweißte Stäbe
            pm.Sub(Metal);
            for (int i = 0; i < 2; i++)
            {
                float u = size[a1] * (i == 0 ? -0.34f : 0.08f) + size[a1] * rng.Range(-0.05f, 0.05f);
                pm.Tube(new List<Vector3> { V(u, -size[a2] * 0.5f, t * 0.62f), V(u + size[a1] * rng.Range(-0.06f, 0.06f), size[a2] * 0.5f, t * 0.62f) }, 0.011f * k, 6, null, true);
            }
            // Schrauben in den Ecken, Schweißraupe am unteren Rand
            for (int i = 0; i < 4; i++)
                Bolt(pm, V((i % 2 == 0 ? -1f : 1f) * size[a1] * 0.34f - size[a1] * 0.1f, (i / 2 == 0 ? -1f : 1f) * size[a2] * 0.38f, t * 0.5f), n, 0.011f * k);
            var bead = new List<Vector3>();
            for (int i = 0; i <= 7; i++) bead.Add(V(Mathf.Lerp(-0.48f, 0.26f, i / 7f) * size[a1], -size[a2] * 0.46f, t * 0.5f));
            pm.Tube(bead, 0.009f * k, 5, tt => 0.7f + 0.6f * Mathf.Abs(Mathf.Sin(tt * 23f)), false);
            // Stacheln
            int spikes = rng.Range(2, 5);
            for (int i = 0; i < spikes; i++)
            {
                Vector3 p = V(size[a1] * rng.Range(-0.4f, 0.4f), size[a2] * rng.Range(-0.36f, 0.4f), t * 0.5f);
                Vector3 dir = (n + V(rng.Range(-0.3f, 0.3f), rng.Range(-0.3f, 0.3f), 0)).normalized;
                pm.Push(); pm.Translate(p); pm.Rotate(Quaternion.FromToRotation(Vector3.up, dir));
                pm.Cylinder(Vector3.zero, 0.02f * k, 0.002f * k, rng.Range(0.07f, 0.13f) * k, 6);
                pm.Cylinder(Vector3.zero, 0.028f * k, 0.022f * k, 0.008f * k, 6);
                pm.Pop();
            }
        }
    }
}
