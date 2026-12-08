using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Die Landekapsel: versengte Hülle, Kabine mit Sitz, aufschwingende Luke.</summary>
    public static class PodForge
    {
        public const string Folder = "Assets/Game/Prefabs/Welt";
        public const string MeshFolder = "Assets/Game/Art/Meshes/Kapsel";
        const int Segs = 20;
        const int DoorFrom = 4, DoorTo = 6;          // Segmente der Luke (um +Z herum)
        const float DoorY0 = 0.5f, DoorY1 = 2.5f;

        // Außenprofil (Radius, Höhe)
        static readonly Vector2[] Outer =
        {
            new Vector2(0.0f, -0.32f), new Vector2(0.85f, -0.26f), new Vector2(1.3f, -0.08f), new Vector2(1.46f, 0.2f), new Vector2(1.44f, 0.5f),
            new Vector2(1.32f, 1.3f), new Vector2(1.14f, 2.1f), new Vector2(0.98f, 2.5f), new Vector2(0.7f, 3.0f), new Vector2(0.46f, 3.2f), new Vector2(0.0f, 3.26f)
        };

        static float AngleOf(int seg) => (seg / (float)Segs) * Mathf.PI * 2f + Mathf.PI * 0.5f - (DoorFrom + (DoorTo - DoorFrom + 1) * 0.5f) / Segs * Mathf.PI * 2f;
        static Vector3 Dir(int seg) { float a = AngleOf(seg); return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); }

        static bool InDoor(int seg, float y0, float y1) => seg >= DoorFrom && seg <= DoorTo && y0 >= DoorY0 - 0.01f && y1 <= DoorY1 + 0.01f;

        /// <summary>Hüllensegmente, wahlweise nur die Luke oder alles außer der Luke. inner: Innenwand (nach innen gewandt).</summary>
        static void Shell(MeshBuilder mb, bool door, bool inner, float inset)
        {
            // Profil so unterteilen, dass die Lukenkanten auf Ringen liegen
            var prof = new List<Vector2>();
            for (int i = 0; i < Outer.Length - 1; i++)
            {
                Vector2 a = Outer[i], b = Outer[i + 1];
                prof.Add(a);
                foreach (float cut in new[] { DoorY0, DoorY1 })
                    if (a.y < cut - 0.001f && b.y > cut + 0.001f) prof.Add(Vector2.Lerp(a, b, (cut - a.y) / (b.y - a.y)));
            }
            prof.Add(Outer[Outer.Length - 1]);
            for (int r = 0; r < prof.Count - 1; r++)
            {
                Vector2 p0 = prof[r], p1 = prof[r + 1];
                float r0 = Mathf.Max(0f, p0.x - inset), r1 = Mathf.Max(0f, p1.x - inset);
                float y0 = p0.y + (inner ? inset * 0.6f : 0f) * (r == 0 ? 1f : 0f), y1 = p1.y;
                if (inner && (p0.y < 0.3f || p1.y > 3.05f)) continue;   // Boden und Decke der Kabine kommen separat
                Vector2 tan = (p1 - p0).normalized;
                for (int s = 0; s < Segs; s++)
                {
                    bool isDoor = InDoor(s, p0.y, p1.y);
                    if (isDoor != door) continue;
                    Vector3 d0 = Dir(s), d1 = Dir(s + 1);
                    Vector3 a = d0 * r0 + Vector3.up * y0, b = d0 * r1 + Vector3.up * y1, c = d1 * r1 + Vector3.up * y1, d = d1 * r0 + Vector3.up * y0;
                    Vector3 mid = ((d0 + d1) * 0.5f).normalized;
                    Vector3 n = (mid * tan.y + Vector3.up * -tan.x).normalized;
                    // Versengung: unten stark, nach oben auslaufend
                    float g0 = Mathf.Clamp01(1.1f - p0.y / 1.5f), g1 = Mathf.Clamp01(1.1f - p1.y / 1.5f);
                    var c0 = new Color(0.1f, Mathf.Lerp(1f, 0.6f, g0), inner ? 0.1f : g0, 0f);
                    var c1 = new Color(0.1f, Mathf.Lerp(1f, 0.6f, g1), inner ? 0.1f : g1, 0f);
                    if (!inner) mb.QuadColored(a, b, c, d, n, Vector2.zero, Vector2.up, Vector2.one, Vector2.right, c0, c1, c1, c0);
                    else mb.QuadColored(d, c, b, a, -n, Vector2.zero, Vector2.up, Vector2.one, Vector2.right, c0, c1, c1, c0);
                }
            }
        }

        /// <summary>Innenradius der Kabinenwand in gegebener Höhe.</summary>
        static float WallAt(float y)
        {
            for (int i = 0; i < Outer.Length - 1; i++)
                if (y >= Outer[i].y && y <= Outer[i + 1].y)
                    return Mathf.Lerp(Outer[i].x, Outer[i + 1].x, Mathf.InverseLerp(Outer[i].y, Outer[i + 1].y, y)) - 0.12f;
            return 0.5f;
        }

        static void Interior(Transform root, float floorY)
        {
            var paint = new RobotKit.Paint("RoboWeiss", "RoboOrange", "RoboRot", "RoboDunkel", "RoboGummi", "RoboStahl", "RoboLedCyan");
            var mb = RobotKit.New(0.37f);
            mb.Wear(0.16f);
            var marks = new MeshBuilder();
            const int Frame = RobotKit.Frame, Main = RobotKit.Main, Second = RobotKit.Second, Accent = RobotKit.Accent, Metal = RobotKit.Metal, Rubber = RobotKit.Rubber, Led = RobotKit.Led, Hazard = RobotKit.Hazard, Chrome = RobotKit.Chrome;

            // Spanten an den Segmentstößen, Ringspanten in drei Höhen (die Luke bleibt frei)
            for (int s = 0; s <= Segs; s++)
            {
                if (s > DoorFrom && s <= DoorTo) continue;
                Vector3 d = Dir(s);
                var rib = new List<Vector3>();
                for (float y = floorY; y <= 2.92f; y += 0.31f) rib.Add(d * (WallAt(y) - 0.015f) + Vector3.up * y);
                mb.Sub(Frame);
                mb.Tube(rib, 0.024f, 6, null, false);
            }
            foreach (float y in new[] { 0.95f, 1.72f, 2.46f })
                for (int s = 0; s < Segs; s++)
                {
                    if (s >= DoorFrom && s <= DoorTo && y > DoorY0 && y < DoorY1) continue;
                    mb.Sub(Frame);
                    mb.Tube(new List<Vector3> { Dir(s) * (WallAt(y) - 0.02f) + Vector3.up * y, Dir(s + 1) * (WallAt(y) - 0.02f) + Vector3.up * y }, 0.02f, 6, null, false);
                    RobotKit.Bolt(mb, (Dir(s) + Dir(s + 1)).normalized * (WallAt(y) - 0.045f) + Vector3.up * y, -(Dir(s) + Dir(s + 1)).normalized, 0.007f);
                }
            Vector3 At(int seg, float y, float inset) => ((Dir(seg) + Dir(seg + 1)) * 0.5f).normalized * (WallAt(y) - inset) + Vector3.up * y;
            Vector3 In(int seg) => -((Dir(seg) + Dir(seg + 1)) * 0.5f).normalized;

            // rechte Wand: Spind, Lüftung, Feuerlöscher
            RobotParts.Face(mb, At(0, 1.42f, 0.03f), In(0), Vector3.up); RobotParts.Hatch(mb, 0.3f, 0.44f, Main, 1f); mb.Pop();
            RobotParts.Face(mb, At(1, 1.42f, 0.03f), In(1), Vector3.up); RobotParts.Hatch(mb, 0.3f, 0.44f, Main, 1f); mb.Pop();
            RobotParts.Face(mb, At(0, 0.78f, 0.03f), In(0), Vector3.up); RobotParts.Vent(mb, 0.32f, 0.16f, 5, 1f); mb.Pop();
            RobotParts.Tank(mb, At(19, 0.62f, 0.1f), 0.055f, 0.36f, Accent);
            mb.Sub(Metal); mb.Box(At(19, 0.8f, 0.05f), new Vector3(0.14f, 0.03f, 0.14f));
            RobotParts.Decal(marks, At(0, 1.72f + 0.1f, 0.028f), In(0), Vector3.up, 0.03f, "WARTUNG", new Color(0.1f, 0.1f, 0.11f));
            // linke Wand: Sauerstoffflaschen mit Leitungen, Verbandkasten, Anzeigen
            for (int k = 0; k < 2; k++)
            {
                Vector3 p = At(10, 0.6f, 0.1f) + Vector3.Cross(Vector3.up, In(10)) * (k - 0.5f) * 0.17f;
                RobotParts.Tank(mb, p, 0.07f, 0.72f, Second);
                RobotParts.Hose(mb, p + Vector3.up * 0.74f, At(10, 2.3f, 0.05f) + Vector3.Cross(Vector3.up, In(10)) * (k - 0.5f) * 0.1f, In(10) * 0.05f, 0.012f);
            }
            RobotParts.Face(mb, At(11, 1.5f, 0.03f), In(11), Vector3.up);
            RobotParts.Plate(mb, 0.26f, 0.2f, 0.07f, Main, 0.005f);
            mb.Pop();
            RobotParts.Decal(marks, At(11, 1.5f, 0.03f) + In(11) * 0.072f, In(11), Vector3.up, 0.1f, MarkForge.Cross, new Color(0.62f, 0.08f, 0.06f));
            RobotParts.Face(mb, At(9, 1.5f, 0.03f), In(9), Vector3.up); RobotParts.LedRow(mb, 0.2f, 5, 0.012f); mb.Pop();
            RobotParts.Face(mb, At(9, 1.36f, 0.03f), In(9), Vector3.up); RobotParts.Lamp(mb, 0.04f, false); mb.Pop();
            RobotParts.Decal(marks, At(10, 1.52f, 0.028f), In(10), Vector3.up, 0.035f, "LUFT", new Color(0.1f, 0.1f, 0.11f));
            // hinter dem Sitz: Kabelbäume und Schaltschrank
            for (int seg = 13; seg <= 17; seg += 2)
            {
                RobotParts.Hose(mb, At(seg, 0.55f, 0.04f), At(seg, 2.7f, 0.04f), In(seg) * 0.03f, 0.016f);
                RobotParts.Hose(mb, At(seg, 0.6f, 0.04f) + Vector3.Cross(Vector3.up, In(seg)) * 0.05f, At(seg, 2.5f, 0.04f) + Vector3.Cross(Vector3.up, In(seg)) * 0.05f, In(seg) * 0.02f, 0.01f, RobotKit.Copper);
            }
            RobotParts.Face(mb, At(13, 1.9f, 0.03f), In(13), Vector3.up); RobotParts.Hatch(mb, 0.24f, 0.3f, Second, 1f); mb.Pop();
            RobotParts.Decal(marks, At(13, 2.12f, 0.028f), In(13), Vector3.up, 0.03f, "400 V", new Color(0.1f, 0.1f, 0.11f));
            RobotParts.Decal(marks, At(17, 2.0f, 0.028f), In(17), Vector3.up, 0.07f, MarkForge.Triangle, new Color(0.8f, 0.6f, 0.1f));
            // Haltegriffe beidseits der Luke, Warnband an der Schwelle
            foreach (int seg in new[] { DoorFrom - 1, DoorTo + 1 })
            {
                Vector3 n = In(seg);
                RobotParts.Handle(mb, At(seg, 1.15f, 0.03f), At(seg, 1.85f, 0.03f), n, 0.07f, 0.012f);
            }
            {
                Vector3 l = Dir(DoorFrom) * (WallAt(DoorY0) - 0.02f), r = Dir(DoorTo + 1) * (WallAt(DoorY0) - 0.02f);
                mb.Sub(Hazard);
                mb.Push(); mb.Translate((l + r) * 0.5f + Vector3.up * (DoorY0 + 0.006f)); mb.Rotate(Quaternion.LookRotation((r - l).normalized, Vector3.up));
                mb.Box(Vector3.zero, new Vector3(0.14f, 0.012f, Vector3.Distance(l, r)));
                mb.Pop();
            }
            // Deckenring mit Leuchtband und Lukenrad
            mb.Sub(Frame); mb.Cylinder(new Vector3(0, 2.9f, 0), 0.6f, 0.6f, 0.06f, 20);
            mb.Sub(Led); mb.Cylinder(new Vector3(0, 2.885f, 0), 0.52f, 0.52f, 0.016f, 20, true, false);
            mb.Sub(Frame); mb.Cylinder(new Vector3(0, 2.86f, 0), 0.44f, 0.44f, 0.05f, 20);
            RobotParts.Torus(mb, new Vector3(0, 2.76f, 0), Vector3.up, 0.16f, 0.014f, 16, Metal);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                mb.Tube(new List<Vector3> { new Vector3(0, 2.76f, 0), new Vector3(Mathf.Cos(a) * 0.16f, 2.76f, Mathf.Sin(a) * 0.16f) }, 0.01f, 5, null, false);
            }
            mb.Sub(Chrome); mb.Cylinder(new Vector3(0, 2.76f, 0), 0.02f, 0.02f, 0.1f, 8);
            // Sitz: Schienen, Dämpfer, Gurtschloss, Schulterpolster, Steuerknüppel an der Armlehne
            mb.Sub(Frame);
            for (int sx = -1; sx <= 1; sx += 2) mb.Box(new Vector3(sx * 0.24f, floorY + 0.03f, -0.74f), new Vector3(0.05f, 0.05f, 0.8f), 0.008f);
            for (int sx = -1; sx <= 1; sx += 2) RobotParts.Piston(mb, new Vector3(sx * 0.3f, floorY + 0.06f, -1.12f), new Vector3(sx * 0.26f, floorY + 0.9f, -1.02f), 0.022f, 0.4f);
            mb.Sub(Rubber);
            for (int sx = -1; sx <= 1; sx += 2) mb.Box(new Vector3(sx * 0.2f, floorY + 1.62f, -0.92f), new Vector3(0.16f, 0.2f, 0.09f), 0.03f);
            mb.Sub(Metal);
            mb.Box(new Vector3(0, floorY + 0.74f, -0.63f), new Vector3(0.09f, 0.07f, 0.03f), 0.008f);
            mb.Sub(Accent); mb.Box(new Vector3(0, floorY + 0.74f, -0.612f), new Vector3(0.045f, 0.035f, 0.012f), 0.004f);
            mb.Sub(Rubber);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                // Beckengurte
                mb.Push(); mb.Translate(sx * 0.17f, floorY + 0.66f, -0.66f); mb.Rotate(0, 0, sx * 28f);
                mb.Box(Vector3.zero, new Vector3(0.3f, 0.045f, 0.012f));
                mb.Pop();
            }
            mb.Sub(Frame); mb.Cylinder(new Vector3(0.38f, floorY + 0.6f, -0.52f), 0.014f, 0.012f, 0.14f, 8);
            mb.Sub(Rubber); mb.Sphere(new Vector3(0.38f, floorY + 0.76f, -0.52f), new Vector3(0.026f, 0.04f, 0.026f), 8, 6);
            mb.Sub(Led); mb.Box(new Vector3(0.38f, floorY + 0.795f, -0.52f), new Vector3(0.012f, 0.008f, 0.012f));
            // Schalttafeln: Tastenreihen, Kippschalter, Drehregler neben den Leuchtstreifen
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                Vector3 d = Dir(sgn < 0 ? DoorFrom - 1 : DoorTo + 2);
                mb.Push(); mb.Translate(d * 0.95f + Vector3.up * (floorY + 0.9f)); mb.Rotate(Quaternion.LookRotation(-d, Vector3.up) * Quaternion.Euler(-24f, 0, 0));
                mb.Sub(Frame); mb.Box(new Vector3(0, 0, 0.0f), new Vector3(0.56f, 0.4f, 0.02f), 0.006f);
                for (int i = 0; i < 6; i++)
                {
                    mb.Sub(i % 3 == 0 ? Accent : Metal);
                    mb.Box(new Vector3(-0.2f + i * 0.08f, -0.13f, 0.072f), new Vector3(0.03f, 0.022f, 0.016f), 0.003f);
                    mb.Sub(Chrome);
                    mb.Push(); mb.Translate(-0.2f + i * 0.08f, 0.15f, 0.07f); mb.Rotate(60f + (i % 2) * 50f, 0, 0); mb.Cylinder(Vector3.zero, 0.005f, 0.004f, 0.028f, 6); mb.Pop();
                }
                mb.Sub(Rubber);
                for (int i = 0; i < 2; i++) { mb.Push(); mb.Translate(0.2f, -0.02f + i * 0.07f, 0.07f); mb.Rotate(90f, 0, 0); mb.Cylinder(Vector3.zero, 0.02f, 0.017f, 0.02f, 10); mb.Pop(); }
                mb.Pop();
            }
            var go = Forge.Child(root, "Ausstattung");
            var mesh = Forge.SaveMesh(mb.ToMeshCompact("Kapselausstattung", paint.mats, out var used), MeshFolder, "Kapselausstattung");
            Forge.Render(go, mesh, used).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.layer = root.gameObject.layer;
            if (marks.VertexCount > 0)
            {
                var mg = Forge.Child(root, "Beschriftung");
                Forge.Render(mg, Forge.SaveMesh(marks.ToMesh("Kapselschrift"), MeshFolder, "Kapselschrift"), Forge.LoadMat("RoboSchrift")).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // Bodenblech
            var fl = new MeshBuilder();
            fl.color = new Color(0.3f, 0.9f, 0.5f, 0f);
            fl.Cylinder(new Vector3(0, floorY - 0.01f, 0), 1.3f, 1.3f, 0.016f, Segs);
            var fg = Forge.Child(root, "Bodenblech");
            Forge.Render(fg, Forge.SaveMesh(fl.ToMesh("Kapselboden"), MeshFolder, "Kapselboden"), Forge.LoadMat("Titandeck")).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public static GameObject Build()
        {
            var hullMat = new[] { Forge.LoadMat("LackWeiss"), Forge.LoadMat("Hitzeschild"), Forge.LoadMat("LackOrange"), Forge.LoadMat("StahlDunkel"), Forge.LoadMat("KapselInnen") };
            var root = new GameObject("Landekapsel");
            root.layer = LayerMask.NameToLayer("Welt");

            // ---------------- Hülle
            var hull = new MeshBuilder();
            hull.Sub(4); hull.Sub(0);
            hull.Seed(0.42f);
            Shell(hull, false, false, 0f);
            // Hitzeschild: die untersten Ringe gehören zum dunklen Material -> eigene Schale knapp darunter
            hull.Sub(1);
            hull.color = new Color(0.3f, 0.8f, 1f, 0f);
            hull.Lathe(new List<Vector2> { new Vector2(0f, -0.36f), new Vector2(0.88f, -0.3f), new Vector2(1.34f, -0.11f), new Vector2(1.5f, 0.2f), new Vector2(1.47f, 0.34f), new Vector2(1.44f, 0.34f) }, Segs, false);
            // Innenwand
            hull.Sub(4);
            hull.color = new Color(0f, 0.9f, 0.1f, 0f);
            Shell(hull, false, true, 0.12f);
            // Kabinenboden und Decke
            float floorY = 0.42f;
            hull.Disc(new Vector3(0, floorY, 0), 1.34f, Segs, true);
            hull.Disc(new Vector3(0, 2.97f, 0), 0.62f, Segs, false);
            // Laibung der Lukenöffnung
            hull.Sub(3);
            hull.color = new Color(0.4f, 0.8f, 0.3f, 0f);
            {
                Vector3 l = Dir(DoorFrom), r = Dir(DoorTo + 1);
                float ro0 = 1.44f, ro1 = 0.98f;
                Vector3 lo0 = l * ro0 + Vector3.up * DoorY0, lo1 = l * ro1 + Vector3.up * DoorY1;
                Vector3 li0 = l * (ro0 - 0.12f) + Vector3.up * DoorY0, li1 = l * (ro1 - 0.12f) + Vector3.up * DoorY1;
                Vector3 ro0v = r * ro0 + Vector3.up * DoorY0, ro1v = r * ro1 + Vector3.up * DoorY1;
                Vector3 ri0 = r * (ro0 - 0.12f) + Vector3.up * DoorY0, ri1 = r * (ro1 - 0.12f) + Vector3.up * DoorY1;
                hull.Quad(lo0, lo1, li1, li0); hull.Quad(li0, li1, lo1, lo0);
                hull.Quad(ri0, ri1, ro1v, ro0v); hull.Quad(ro0v, ro1v, ri1, ri0);
                hull.Quad(li0, ri0, ro0v, lo0); hull.Quad(lo0, ro0v, ri0, li0);        // Schwelle
                hull.Quad(lo1, ro1v, ri1, li1); hull.Quad(li1, ri1, ro1v, lo1);        // Sturz
            }
            // Zierband
            hull.Sub(2);
            hull.color = new Color(0.2f, 1f, 0.2f, 0f);
            for (int s = 0; s < Segs; s++)
            {
                if (s >= DoorFrom && s <= DoorTo) continue;
                Vector3 d0 = Dir(s), d1 = Dir(s + 1);
                float bandLow = 1.262f, bandHigh = 1.232f;
                Vector3 n = ((d0 + d1) * 0.5f).normalized;
                hull.Quad(d0 * bandLow + Vector3.up * 1.62f, d0 * bandHigh + Vector3.up * 1.76f, d1 * bandHigh + Vector3.up * 1.76f, d1 * bandLow + Vector3.up * 1.62f, n, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
            // Triebwerksdüsen und Lagekontrolle
            hull.Sub(3);
            hull.color = new Color(0.5f, 0.7f, 0.9f, 0f);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2f + Mathf.PI / 4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                hull.Push(); hull.Translate(d * 1.26f + Vector3.up * 0.42f); hull.Rotate(Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(118f, 0, 0));
                hull.Cylinder(Vector3.zero, 0.1f, 0.19f, 0.32f, 12, true, false);
                hull.Pop();
                hull.Box(d * 1.02f + Vector3.up * 2.52f, new Vector3(0.16f, 0.16f, 0.16f), 0.03f);
            }
            // Kappe mit Fallschirmbehälter und geknickter Antenne
            hull.Cylinder(new Vector3(0, 3.2f, 0), 0.4f, 0.34f, 0.16f, 14);
            hull.Tube(new List<Vector3> { new Vector3(0.2f, 3.3f, 0), new Vector3(0.22f, 3.75f, 0.02f), new Vector3(0.5f, 3.95f, 0.1f) }, 0.022f, 6, null, true);
            // Kabine: Sitz, Konsole, Rohre
            hull.Sub(3);
            hull.color = new Color(0.1f, 0.9f, 0.2f, 0f);
            hull.Box(new Vector3(0, floorY + 0.28f, -0.78f), new Vector3(0.62f, 0.5f, 0.5f), 0.06f);         // Sitzfläche
            hull.Push(); hull.Translate(0, floorY + 1.05f, -1.0f); hull.Rotate(-9f, 0, 0);
            hull.Box(Vector3.zero, new Vector3(0.6f, 1.25f, 0.2f), 0.07f);                                   // Lehne
            hull.Box(new Vector3(0, 0.72f, 0.04f), new Vector3(0.34f, 0.26f, 0.2f), 0.07f);                  // Kopfstütze
            hull.Pop();
            hull.Sub(2);
            for (int s = -1; s <= 1; s += 2)
            {
                hull.Box(new Vector3(s * 0.2f, floorY + 1.1f, -0.87f), new Vector3(0.07f, 1.0f, 0.03f), 0.01f);   // Gurte
                hull.Box(new Vector3(s * 0.38f, floorY + 0.56f, -0.72f), new Vector3(0.09f, 0.08f, 0.42f), 0.03f); // Armlehnen
            }
            hull.Sub(3);
            for (int s = -1; s <= 1; s += 2)
            {
                // Konsolen beidseits der Luke
                Vector3 d = Dir(s < 0 ? DoorFrom - 1 : DoorTo + 2);
                hull.Push(); hull.Translate(d * 1.02f + Vector3.up * (floorY + 0.9f)); hull.Rotate(Quaternion.LookRotation(-d, Vector3.up) * Quaternion.Euler(-24f, 0, 0));
                hull.Box(Vector3.zero, new Vector3(0.5f, 0.34f, 0.12f), 0.03f);
                hull.Pop();
                // Rohre an der Wand
                hull.Tube(new List<Vector3> { Dir(s < 0 ? 12 : 17) * 1.18f + Vector3.up * 0.6f, Dir(s < 0 ? 12 : 17) * 1.0f + Vector3.up * 2.0f, Dir(s < 0 ? 12 : 17) * 0.72f + Vector3.up * 2.85f }, 0.035f, 7, null, false);
            }
            var hullMesh = Forge.SaveMesh(hull.ToMeshCompact("Kapselhuelle", hullMat, out var hullUsed), MeshFolder, "Kapselhuelle");
            var hullGo = Forge.Child(root.transform, "Huelle");
            Forge.Render(hullGo, hullMesh, hullUsed);
            hullGo.AddComponent<MeshCollider>().sharedMesh = hullMesh;
            hullGo.layer = root.layer;

            // Glühender Rand des Hitzeschilds
            var glow = new MeshBuilder();
            glow.Lathe(new List<Vector2> { new Vector2(1.36f, -0.115f), new Vector2(1.52f, 0.2f), new Vector2(1.49f, 0.3f) }, Segs, false);
            var glowGo = Forge.Child(root.transform, "Glut");
            var glowR = Forge.Render(glowGo, Forge.SaveMesh(glow.ToMesh("Kapselglut"), MeshFolder, "Kapselglut"), Forge.LoadMat("Glut"));
            glowR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Leuchtstreifen der Konsolen
            var lights = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 d = Dir(s < 0 ? DoorFrom - 1 : DoorTo + 2);
                lights.Push(); lights.Translate(d * 0.955f + Vector3.up * (floorY + 0.93f)); lights.Rotate(Quaternion.LookRotation(-d, Vector3.up) * Quaternion.Euler(-24f, 0, 0));
                for (int k = 0; k < 3; k++) lights.Box(new Vector3(-0.15f + k * 0.15f, 0.06f, 0.062f), new Vector3(0.1f, 0.03f, 0.004f));
                lights.Box(new Vector3(0, -0.07f, 0.062f), new Vector3(0.4f, 0.05f, 0.004f));
                lights.Pop();
            }
            var lgo = Forge.Child(root.transform, "Konsolenlicht");
            Forge.Render(lgo, Forge.SaveMesh(lights.ToMesh("Kapselkonsolen"), MeshFolder, "Kapselkonsolen"), Forge.LoadMat("KapselCyan")).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // ---------------- Luke: Drehpunkt an der Oberkante
            Vector3 hingeDir = ((Dir(DoorFrom) + Dir(DoorTo + 1)) * 0.5f).normalized;     // = +Z
            Vector3 hingePos = hingeDir * 0.98f + Vector3.up * DoorY1;
            var hinge = Forge.Child(root.transform, "Luke", hingePos);
            var door = new MeshBuilder();
            door.Sub(4); door.Sub(0);
            door.Seed(0.9f);
            door.matrix = Matrix4x4.Translate(-hingePos);
            Shell(door, true, false, 0f);
            door.Sub(4);
            Shell(door, true, true, 0.1f);
            // Rahmen, Bullauge, Griffe
            door.Sub(3);
            door.color = new Color(0.4f, 0.8f, 0.3f, 0f);
            Vector3 mid = hingeDir * 1.26f + Vector3.up * 1.62f;
            door.Push(); door.Translate(mid); door.Rotate(Quaternion.LookRotation(hingeDir, Vector3.up) * Quaternion.Euler(-12.5f, 0, 0));
            door.Push(); door.Rotate(90f, 0, 0);
            door.Cylinder(new Vector3(0, -0.02f, 0), 0.24f, 0.22f, 0.07f, 16);
            door.Pop();
            door.Box(new Vector3(0, -0.62f, 0.0f), new Vector3(0.46f, 0.07f, 0.07f), 0.02f);
            door.Pop();
            var doorMesh = Forge.SaveMesh(door.ToMeshCompact("Kapselluke", hullMat, out var doorUsed), MeshFolder, "Kapselluke");
            var doorGo = Forge.Child(hinge.transform, "Blatt");
            Forge.Render(doorGo, doorMesh, doorUsed);
            doorGo.AddComponent<MeshCollider>().sharedMesh = doorMesh;
            doorGo.layer = root.layer;
            var rb = hinge.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            // Bullauge
            var port = new MeshBuilder();
            RobotKit.Disc(port, 0.19f, 16);
            var portGo = Forge.Child(hinge.transform, "Bullauge", mid - hingePos + hingeDir * 0.045f, Quaternion.LookRotation(hingeDir, Vector3.up) * Quaternion.Euler(-12.5f, 0, 0));
            Forge.Render(portGo, Forge.SaveMesh(port.ToMesh("Kapselbullauge"), MeshFolder, "Kapselbullauge"), Forge.LoadMat("FassadeGlas")).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Luke dreht um die waagerechte Achse quer zur Blickrichtung
            hinge.transform.localRotation = Quaternion.LookRotation(hingeDir, Vector3.up);
            doorGo.transform.localRotation = Quaternion.Inverse(hinge.transform.localRotation);
            portGo.transform.SetParent(hinge.transform, true);

            // ---------------- Ausstattung der Kabine: Spanten, Spinde, Sauerstoff, Schalttafeln, Gurtzeug, Bodenblech
            Interior(root.transform, floorY);

            // ---------------- Punkte und Licht
            var seat = Forge.Child(root.transform, "Sitzplatz", new Vector3(0, floorY + 0.02f, -0.3f), Quaternion.LookRotation(hingeDir, Vector3.up));
            var exit = Forge.Child(root.transform, "Ausstieg", hingeDir * 3.4f + Vector3.up * 0.3f);
            var steam = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                Vector3 d = Dir(i == 0 ? DoorFrom : (i == 1 ? DoorTo + 1 : DoorFrom + 1));
                steam[i] = Forge.Child(root.transform, "Dampf " + i, d * 1.35f + Vector3.up * (i == 2 ? 2.5f : 1.1f), Quaternion.LookRotation(d + Vector3.up * 0.3f)).transform;
            }
            var cabin = Forge.Child(root.transform, "Notlicht", new Vector3(0, 2.6f, -0.2f));
            var cl = cabin.AddComponent<Light>();
            cl.type = LightType.Point; cl.color = new Color(1f, 0.3f, 0.16f); cl.range = 4.5f; cl.intensity = 1f; cl.shadows = LightShadows.None;
            var bulb = new MeshBuilder();
            bulb.Sphere(Vector3.zero, new Vector3(0.07f, 0.04f, 0.07f), 10, 6);
            Forge.Render(Forge.Child(cabin.transform, "Lampe", new Vector3(0, 0.3f, 0)), Forge.SaveMesh(bulb.ToMesh("Kapsellampe"), MeshFolder, "Kapsellampe"), Forge.LoadMat("LichtWarnRot")).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var pod = root.AddComponent<LandingPod>();
            pod.hatch = hinge.transform;
            pod.seat = seat.transform;
            pod.exitPoint = exit.transform;
            pod.steamPoints = steam;
            pod.cabinLight = cl;
            pod.heatGlow = new Renderer[] { glowR };

            var prefab = Forge.SavePrefab(root, Folder, "Landekapsel");
            LibraryForge.Prefab("Landekapsel", prefab);
            AssetDatabase.SaveAssets();
            Forge.Log("Landekapsel gebaut");
            return prefab;
        }
    }
}
