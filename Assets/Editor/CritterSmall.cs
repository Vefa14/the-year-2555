using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using Y2555.World;
using static Y2555.EditorTools.RobotKit;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Kleine Robotertiere im Detail: Maschinenvögel mit gefiederten, zweigliedrigen Schwingen, Krabben mit Scheren und
    /// Gliederbeinen, Fische mit beweglichem Gliederleib.
    /// </summary>
    public static class CritterSmall
    {
        static float Prof(float t, params float[] keys)
        {
            float f = Mathf.Clamp01(t) * (keys.Length - 1);
            int i = Mathf.Min((int)f, keys.Length - 2);
            return Mathf.Lerp(keys[i], keys[i + 1], Mathf.SmoothStep(0f, 1f, f - i));
        }

        /// <summary>
        /// Blechfeder: schmales, dachförmig gefaltetes Blatt von a nach b in der Ebene mit der Normalen up, beidseitig sichtbar.
        /// shaft &gt;= 0 legt einen Kiel aus diesem Werkstoff darauf.
        /// </summary>
        public static void Feather(MeshBuilder mb, Vector3 a, Vector3 b, float width, Vector3 up, float camber = 0.14f, float tipWidth = 0.2f, int steps = 3, int shaft = -1)
        {
            Vector3 axis = b - a;
            float len = axis.magnitude;
            if (len < 1e-5f) return;
            axis /= len;
            Vector3 side = Vector3.Cross(up, axis);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(Vector3.forward, axis);
            side.Normalize();
            up = Vector3.Cross(axis, side).normalized;
            const float thick = 0.0016f;
            int n = steps + 1;
            Vector3 pl = default, pr = default, pt = default, pb = default;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                float w = width * 0.5f * Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0f, 1f, t / 0.45f)) * Mathf.Lerp(1f, tipWidth, Mathf.SmoothStep(0f, 1f, (t - 0.62f) / 0.38f));
                Vector3 c = a + axis * (len * t);
                Vector3 l = c - side * w, r = c + side * w;
                Vector3 top = c + up * (w * camber + thick * 0.5f), bot = c + up * (w * camber - thick * 0.5f);
                if (i > 0)
                {
                    mb.Quad(pt, top, r, pr);
                    mb.Quad(pl, l, top, pt);
                    mb.Quad(pr, r, bot, pb);
                    mb.Quad(pb, bot, l, pl);
                }
                pl = l; pr = r; pt = top; pb = bot;
            }
            if (shaft >= 0)
            {
                int keep = mb.submesh;
                mb.Sub(shaft);
                float w0 = width * 0.5f * camber;
                mb.Tube(new List<Vector3> { a + up * (w0 * 0.3f + 0.001f), a + axis * (len * 0.5f) + up * (w0 + 0.0012f), a + axis * (len * 0.93f) + up * (w0 * 0.5f + 0.001f) }, Mathf.Max(width * 0.045f, 0.0016f), 4, t => 1f - t * 0.7f, false);
                mb.Sub(keep);
            }
        }

        static void Lod(GameObject root, float cull)
        {
            var lod = root.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(cull, root.GetComponentsInChildren<Renderer>()) });
            lod.RecalculateBounds();
        }

        // ------------------------------------------------------------------ Vogel

        public static void BuildBird(string name, int seed, Paint paint, string eye, float k)
        {
            var rng = new Rng(seed);
            var root = new GameObject(name);
            var c = root.AddComponent<Critter>();
            c.kind = CritterKind.Bird; c.speed = 9f; c.fleeSpeed = 17f; c.roam = 26f; c.bodyHeight = 0.128f * k;
            var body = Forge.Child(root.transform, "Leib");
            c.body = body.transform;

            // Rumpf: Tropfen aus Blech, Brustkiel, überlappende Rückenplatten
            var bm = New(rng.Value);
            bm.Wear(0.12f);
            bm.Sub(Main);
            System.Func<float, float> prof = t => Prof(t, 0.26f, 0.62f, 0.9f, 1f, 0.93f, 0.72f, 0.5f);
            var spine = new List<Vector3>();
            for (int i = 0; i <= 10; i++) { float t = i / 10f; spine.Add(new Vector3(0, Mathf.Sin(t * Mathf.PI) * 0.006f * k + t * 0.02f * k, Mathf.Lerp(-0.17f, 0.15f, t) * k)); }
            bm.Push(); bm.Scale(new Vector3(1f, 1.07f, 1f));
            bm.Tube(spine, 0.073f * k, 14, prof, true);
            bm.Pop();
            bm.Sub(Second);
            bm.Sphere(new Vector3(0, -0.018f, 0.03f) * k, new Vector3(0.066f, 0.071f, 0.122f) * k, 14, 8);
            for (int i = 0; i < 5; i++)
            {
                float t = 0.2f + i * 0.14f;
                float z = Mathf.Lerp(-0.17f, 0.15f, t) * k;
                float top = 0.073f * 1.07f * k * prof(t) + (Mathf.Sin(t * Mathf.PI) * 0.006f + t * 0.02f) * 1.07f * k;
                bm.Sub(i % 2 == 0 ? Second : Main);
                bm.Push(); bm.Translate(0, top + 0.0005f * k, z); bm.Rotate(-7f - i * 2f, 0, 0);
                bm.Box(Vector3.zero, new Vector3(0.082f * prof(t), 0.009f, 0.06f) * k, 0.004f * k);
                bm.Pop();
                Bolt(bm, new Vector3(0.026f * k * prof(t), top + 0.006f * k, z), Vector3.up, 0.0035f * k);
                Bolt(bm, new Vector3(-0.026f * k * prof(t), top + 0.006f * k, z), Vector3.up, 0.0035f * k);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Joint(bm, new Vector3(s * 0.056f, 0.04f, 0.03f) * k, 0.02f * k, 0.026f * k);
                RobotParts.Face(bm, new Vector3(s * 0.0715f, -0.004f, -0.035f) * k, Vector3.right * s, Vector3.up); RobotParts.Vent(bm, 0.05f * k, 0.026f * k, 3, k * 0.32f); bm.Pop();
                RobotParts.Hose(bm, new Vector3(s * 0.05f, 0.03f, 0.0f) * k, new Vector3(s * 0.022f, 0.012f, -0.15f) * k, new Vector3(s * 0.03f, 0.012f, 0) * k, 0.0045f * k, s < 0 ? Rubber : RobotKit.Copper);
            }
            bm.Sub(Frame);
            bm.Sphere(new Vector3(0, 0.008f, -0.162f) * k, Vector3.one * 0.02f * k, 8, 6);
            RobotParts.Torus(bm, new Vector3(0, 0.035f, 0.128f) * k, new Vector3(0, 0.25f, 1f).normalized, 0.04f * k, 0.007f * k, 12, Frame);
            CritterForge.Part(body.transform, name, "Rumpf", bm, paint);

            // Kopf: Schädel mit Kappe, Hakenschnabel, Augenfassungen, Nackenfedern
            var head = Forge.Child(body.transform, "Kopf", new Vector3(0, 0.052f, 0.152f) * k);
            c.head = head.transform;
            var hm = New(rng.Value);
            hm.Wear(0.1f);
            hm.Sub(Main);
            hm.Sphere(new Vector3(0, 0, 0.012f) * k, new Vector3(0.039f, 0.04f, 0.05f) * k, 14, 9);
            hm.Sub(Second);
            hm.Push(); hm.Translate(0, 0.017f * k, 0.004f * k); hm.Rotate(-14f, 0, 0);
            hm.Sphere(Vector3.zero, new Vector3(0.034f, 0.029f, 0.05f) * k, 12, 7);
            hm.Pop();
            hm.Sub(Accent);
            hm.Tube(new List<Vector3> { new Vector3(0, 0.0f, 0.046f) * k, new Vector3(0, -0.001f, 0.078f) * k, new Vector3(0, -0.009f, 0.104f) * k, new Vector3(0, -0.021f, 0.118f) * k }, 0.0175f * k, 7, t => 1f - t * 0.9f, true);
            hm.Tube(new List<Vector3> { new Vector3(0, -0.019f, 0.04f) * k, new Vector3(0, -0.021f, 0.074f) * k, new Vector3(0, -0.022f, 0.099f) * k }, 0.0115f * k, 6, t => 1f - t * 0.82f, true);
            RobotParts.Torus(hm, new Vector3(0, -0.007f, 0.05f) * k, Vector3.forward, 0.02f * k, 0.0045f * k, 12, Frame);
            hm.Sub(Rubber);
            for (int s = -1; s <= 1; s += 2) hm.Sphere(new Vector3(s * 0.009f, 0.008f, 0.07f) * k, new Vector3(0.003f, 0.003f, 0.007f) * k, 6, 4);      // Nasenlöcher
            hm.Sub(Frame);
            for (int s = -1; s <= 1; s += 2)
            {
                hm.Push(); hm.Translate(new Vector3(s * 0.032f, 0.009f, 0.026f) * k); hm.Rotate(0, s * 72f, 0); hm.Rotate(90f, 0, 0);
                hm.Cylinder(Vector3.zero, 0.0145f * k, 0.012f * k, 0.008f * k, 12);
                hm.Pop();
                Bolt(hm, new Vector3(s * 0.037f, 0.0f, -0.004f) * k, Vector3.right * s, 0.004f * k);
            }
            hm.Sub(Second);
            for (int i = -1; i <= 1; i++)
                Feather(hm, new Vector3(i * 0.011f, 0.03f, -0.018f) * k, new Vector3(i * 0.024f, 0.05f - Mathf.Abs(i) * 0.008f, -0.085f) * k, 0.02f * k, new Vector3(i * 0.3f, 1f, 0.3f), 0.2f, 0.15f, 2);
            CritterForge.Part(head.transform, name, "Schaedel", hm, paint);
            var em = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2) em.Sphere(new Vector3(s * 0.0375f, 0.0105f, 0.0285f) * k, Vector3.one * 0.0088f * k, 8, 6);
            CritterForge.Glow(head.transform, name, "Augen", em, eye);

            // Schwingen: Arm mit Armschwingen und Decken, Hand mit gefächerten Handschwingen
            var wings = new List<Transform>();
            var tips = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
            {
                string sideName = s < 0 ? "links" : "rechts";
                var w = Forge.Child(body.transform, "Fluegel " + sideName, new Vector3(s * 0.058f, 0.042f, 0.03f) * k);
                var wm = New(rng.Value);
                wm.Wear(0.1f);
                Vector3 wrist = new Vector3(s * 0.2f, 0, -0.012f) * k;
                wm.Sub(Frame);
                wm.Tube(new List<Vector3> { Vector3.zero, wrist * 0.5f + new Vector3(0, 0.002f, 0.014f) * k, wrist }, 0.0085f * k, 6, null, true);
                wm.Sub(Metal);
                wm.Sphere(wrist, Vector3.one * 0.0125f * k, 8, 6);
                RobotParts.Piston(wm, new Vector3(s * 0.012f, 0.003f, -0.02f) * k, wrist * 0.74f + new Vector3(0, 0.002f, -0.012f) * k, 0.0038f * k, 0.42f);
                wm.Sub(Second);
                for (int i = 0; i < 7; i++)
                {
                    float t = (i + 0.4f) / 7f;
                    Vector3 r0 = wrist * t + new Vector3(0, -0.003f - i * 0.0007f, -0.004f) * k;
                    float ang = s * (2f + t * 11f) * Mathf.Deg2Rad;
                    float len = (0.148f + 0.026f * Mathf.Sin(t * Mathf.PI)) * k;
                    Feather(wm, r0, r0 + new Vector3(Mathf.Sin(ang), 0, -Mathf.Cos(ang)) * len, 0.043f * k, new Vector3(s * 0.12f, 1f, 0), 0.13f, 0.45f, 3, i % 2 == 0 ? Metal : -1);
                }
                wm.Sub(Main);
                for (int i = 0; i < 6; i++)
                {
                    float t = (i + 0.5f) / 6f;
                    Vector3 r0 = wrist * t + new Vector3(0, 0.0055f, 0.014f) * k;
                    Feather(wm, r0, r0 + new Vector3(s * 0.008f, -0.0035f, -0.082f) * k, 0.047f * k, new Vector3(s * 0.1f, 1f, 0.05f), 0.22f, 0.5f, 2);
                }
                CritterForge.Part(w.transform, name, "Arm " + sideName, wm, paint);

                var hand = Forge.Child(w.transform, "Hand", wrist);
                var om = New(rng.Value);
                om.Wear(0.1f);
                Vector3 tip = new Vector3(s * 0.165f, 0, -0.05f) * k;
                om.Sub(Frame);
                om.Tube(new List<Vector3> { Vector3.zero, tip * 0.5f + new Vector3(0, 0.001f, 0.008f) * k, tip }, 0.0072f * k, 6, t => 1f - t * 0.5f, true);
                om.Sub(Second);
                for (int i = 0; i < 8; i++)
                {
                    float t = i / 7f;
                    Vector3 r0 = tip * (t * 0.94f) + new Vector3(0, -0.003f - i * 0.0007f, -0.003f) * k;
                    float ang = s * (13f + t * t * 60f) * Mathf.Deg2Rad;
                    float len = (0.165f + 0.075f * Mathf.Sin(t * Mathf.PI * 0.78f)) * k;
                    Feather(om, r0, r0 + new Vector3(Mathf.Sin(ang), 0, -Mathf.Cos(ang)) * len, 0.04f * k * (1f - t * 0.25f), new Vector3(s * 0.14f, 1f, 0), 0.12f, 0.16f, 3, Metal);
                }
                om.Sub(Main);
                for (int i = 0; i < 5; i++)
                {
                    float t = (i + 0.4f) / 5f;
                    Vector3 r0 = tip * t + new Vector3(0, 0.005f, 0.01f) * k;
                    float ang = s * (10f + t * 30f) * Mathf.Deg2Rad;
                    Feather(om, r0, r0 + new Vector3(Mathf.Sin(ang), -0.04f, -Mathf.Cos(ang)) * 0.07f * k, 0.04f * k, new Vector3(s * 0.1f, 1f, 0.05f), 0.22f, 0.4f, 2);
                }
                CritterForge.Part(hand.transform, name, "Hand " + sideName, om, paint);
                wings.Add(w.transform);
                tips.Add(hand.transform);
            }
            c.wings = wings.ToArray();
            c.wingTips = tips.ToArray();

            // Steuerfedern
            var tail = Forge.Child(body.transform, "Schwanz", new Vector3(0, 0.008f, -0.165f) * k);
            var tm = New(rng.Value);
            tm.Wear(0.1f);
            tm.Sub(Second);
            for (int i = -3; i <= 3; i++)
            {
                float ang = i * 8.5f * Mathf.Deg2Rad;
                float len = (0.2f - Mathf.Abs(i) * 0.014f) * k;
                Vector3 r0 = new Vector3(i * 0.005f, -Mathf.Abs(i) * 0.0012f, 0) * k;
                Feather(tm, r0, r0 + new Vector3(Mathf.Sin(ang), 0, -Mathf.Cos(ang)) * len, 0.042f * k, new Vector3(i * 0.05f, 1f, 0), 0.1f, 0.55f, 3, i % 2 == 0 ? Metal : -1);
            }
            tm.Sub(Main);
            for (int i = -1; i <= 1; i++)
                Feather(tm, new Vector3(i * 0.012f, 0.006f, 0.02f) * k, new Vector3(i * 0.02f, 0.003f, -0.07f) * k, 0.04f * k, Vector3.up, 0.2f, 0.5f, 2);
            CritterForge.Part(tail.transform, name, "Steuer", tm, paint);
            c.tail = tail.transform;

            // Fänge: Schenkel, Lauf, drei Zehen nach vorn, eine nach hinten
            var legs = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = Forge.Child(body.transform, s < 0 ? "Fang links" : "Fang rechts", new Vector3(s * 0.027f, -0.05f, -0.012f) * k);
                var lm = New(rng.Value);
                lm.Sub(Main);
                lm.Sphere(new Vector3(0, -0.006f, 0) * k, new Vector3(0.015f, 0.026f, 0.02f) * k, 8, 6);
                Vector3 knee = new Vector3(0, -0.034f, -0.01f) * k, foot = new Vector3(0, -0.074f, 0.004f) * k;
                lm.Sub(Metal);
                lm.Tube(new List<Vector3> { new Vector3(0, -0.01f, 0) * k, knee, foot }, 0.0048f * k, 5, null, false);
                lm.Sub(Frame);
                lm.Sphere(knee, Vector3.one * 0.007f * k, 6, 5);
                lm.Sphere(foot, Vector3.one * 0.0065f * k, 6, 5);
                lm.Sub(Accent);
                for (int toe = -1; toe <= 2; toe++)
                {
                    float yaw = toe == 2 ? 180f : toe * 30f;
                    float len = (toe == 2 ? 0.022f : 0.036f) * k;
                    Vector3 d = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    lm.Tube(new List<Vector3> { foot, foot + d * len * 0.6f + Vector3.up * 0.001f * k, foot + d * len + Vector3.down * 0.0035f * k }, 0.0036f * k, 5, t => 1f - t * 0.75f, false);
                }
                CritterForge.Part(leg.transform, name, s < 0 ? "Fang L" : "Fang R", lm, paint);
                legs.Add(leg.transform);
            }
            c.legs = legs.ToArray();

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.16f * k;
            CritterForge.Animal(root, 6f, 0.05f);
            Lod(root, 0.004f);
            CritterForge.Finish(root, name);
        }

        // ------------------------------------------------------------------ Krabbe

        public static void BuildCrab(string name, int seed, Paint paint, string eye, float k)
        {
            var rng = new Rng(seed);
            var root = new GameObject(name);
            var c = root.AddComponent<Critter>();
            c.kind = CritterKind.Crab; c.speed = 1.1f; c.fleeSpeed = 5f; c.roam = 9f; c.legSwing = 26f; c.kneeBend = 24f; c.bodyHeight = 0.17f * k;
            var body = Forge.Child(root.transform, "Leib", new Vector3(0, c.bodyHeight, 0));
            c.body = body.transform;

            // Panzer: flache Kuppel mit Stirnleiste, Schweißrippen, Randwulst, Dornen; darunter die Wanne mit den Hüftlagern
            var bm = New(rng.Value);
            bm.Wear(0.2f);
            Vector3 R = new Vector3(0.21f, 0.085f, 0.155f) * k;
            System.Func<float, float, float> dome = (x, z) => 0.012f * k + R.y * Mathf.Sqrt(Mathf.Max(0f, 1f - (x * x) / (R.x * R.x) - (z * z) / (R.z * R.z)));
            bm.Sub(Main);
            bm.Sphere(new Vector3(0, 0.012f * k, 0), R, 20, 10);
            bm.Sub(Second);
            bm.Box(new Vector3(0, 0.03f, 0.118f) * k, new Vector3(0.3f, 0.036f, 0.07f) * k, 0.014f * k);
            bm.Sub(Frame);
            for (int i = -1; i <= 1; i++)
            {
                float z = i * 0.062f * k;
                float half = R.x * Mathf.Sqrt(1f - (z * z) / (R.z * R.z)) * 0.97f;
                var rib = new List<Vector3>();
                for (int q = 0; q <= 12; q++) { float x = Mathf.Lerp(-half, half, q / 12f); rib.Add(new Vector3(x, dome(x, z) + 0.001f * k, z)); }
                bm.Tube(rib, 0.0055f * k, 5, null, false);
            }
            var rim = new List<Vector3>();
            for (int q = 0; q <= 28; q++) { float a = q / 28f * Mathf.PI * 2f; rim.Add(new Vector3(Mathf.Cos(a) * R.x * 0.985f, 0.012f * k, Mathf.Sin(a) * R.z * 0.985f)); }
            bm.Tube(rim, 0.011f * k, 6, null, false);
            bm.Box(new Vector3(0, -0.024f, -0.008f) * k, new Vector3(0.31f, 0.04f, 0.23f) * k, 0.014f * k);
            bm.Sub(Metal);
            for (int q = 0; q < 16; q++)
            {
                float a = q / 16f * Mathf.PI * 2f + 0.2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * R.x * 0.8f, 0, Mathf.Sin(a) * R.z * 0.8f);
                p.y = dome(p.x, p.z);
                Bolt(bm, p, new Vector3(p.x / (R.x * R.x), 2.5f / R.y, p.z / (R.z * R.z)).normalized, 0.006f * k);
            }
            for (int s = -1; s <= 1; s += 2)
                for (int q = 0; q < 3; q++)
                {
                    // Dornen am vorderen Rand
                    Vector3 p = new Vector3(s * (0.115f + q * 0.036f), 0.024f, 0.146f - q * 0.022f) * k;
                    bm.Push(); bm.Translate(p); bm.Rotate(Quaternion.LookRotation(new Vector3(s * (0.3f + q * 0.3f), 0.25f, 1f).normalized) * Quaternion.Euler(90f, 0, 0));
                    bm.Cylinder(Vector3.zero, 0.011f * k, 0.001f, (0.04f - q * 0.006f) * k, 6);
                    bm.Pop();
                }
            for (int q = 0; q < 3; q++) bm.Sphere(new Vector3(0, dome(0, (0.07f - q * 0.07f) * k) + 0.002f * k, (0.07f - q * 0.07f) * k), new Vector3(0.016f, 0.008f, 0.02f) * k, 8, 5);
            // Auspuff und Leitungen am Heck
            for (int s = -1; s <= 1; s += 2)
            {
                bm.Sub(Metal);
                bm.Push(); bm.Translate(new Vector3(s * 0.06f, 0.035f, -0.125f) * k); bm.Rotate(-52f, 0, 0);
                bm.Cylinder(Vector3.zero, 0.013f * k, 0.015f * k, 0.06f * k, 8);
                bm.Pop();
                RobotParts.Hose(bm, new Vector3(s * 0.1f, 0.03f, -0.1f) * k, new Vector3(s * 0.15f, -0.02f, -0.02f) * k, new Vector3(s * 0.02f, 0.01f, -0.02f) * k, 0.006f * k, s < 0 ? Rubber : RobotKit.Copper);
            }
            // Maul: Lüftungsgitter, zwei Kauplatten, Fühler
            RobotParts.Face(bm, new Vector3(0, -0.012f, 0.152f) * k, Vector3.forward, Vector3.up); RobotParts.Vent(bm, 0.11f * k, 0.034f * k, 4, k * 0.45f); bm.Pop();
            bm.Sub(Accent);
            for (int s = -1; s <= 1; s += 2)
            {
                bm.Push(); bm.Translate(new Vector3(s * 0.022f, -0.04f, 0.15f) * k); bm.Rotate(20f, s * -12f, 0);
                bm.Box(Vector3.zero, new Vector3(0.03f, 0.03f, 0.016f) * k, 0.005f * k);
                bm.Pop();
            }
            bm.Sub(Rubber);
            for (int s = -1; s <= 1; s += 2)
                bm.Tube(new List<Vector3> { new Vector3(s * 0.028f, 0.045f, 0.146f) * k, new Vector3(s * 0.045f, 0.085f, 0.21f) * k, new Vector3(s * 0.075f, 0.09f, 0.29f) * k }, 0.003f * k, 4, t => 1f - t * 0.6f, false);
            CritterForge.Part(body.transform, name, "Panzer", bm, paint);

            // Augenstiele mit Linsengehäuse
            var stalks = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
            {
                var st = Forge.Child(body.transform, s < 0 ? "Auge links" : "Auge rechts", new Vector3(s * 0.062f, 0.055f, 0.118f) * k);
                var sm = New(rng.Value);
                sm.Sub(Frame);
                sm.Tube(new List<Vector3> { Vector3.zero, new Vector3(s * 0.004f, 0.035f, 0.004f) * k, new Vector3(s * 0.006f, 0.066f, 0.006f) * k }, 0.006f * k, 6, null, false);
                sm.Sub(Metal);
                sm.Sphere(new Vector3(s * 0.006f, 0.074f, 0.006f) * k, new Vector3(0.017f, 0.015f, 0.019f) * k, 10, 7);
                RobotParts.Torus(sm, new Vector3(s * 0.006f, 0.074f, 0.022f) * k, Vector3.forward, 0.011f * k, 0.003f * k, 10, Frame);
                CritterForge.Part(st.transform, name, s < 0 ? "Stiel L" : "Stiel R", sm, paint);
                var gm = new MeshBuilder();
                gm.Sphere(new Vector3(s * 0.006f, 0.074f, 0.02f) * k, new Vector3(0.0095f, 0.0095f, 0.006f) * k, 8, 6);
                CritterForge.Glow(st.transform, name, s < 0 ? "Linse L" : "Linse R", gm, eye);
                stalks.Add(st.transform);
            }
            c.stalks = stalks.ToArray();

            // acht Gliederbeine: Hüftlager, Schenkel mit Schale, Kniegelenk, Schiene mit Stahlspitze
            var legs = new List<Transform>();
            var knees = new List<Transform>();
            float[] splay = { 30f, 9f, -12f, -34f };
            for (int i = 0; i < 8; i++)
            {
                float sx = i % 2 == 0 ? -1f : 1f; int row = i / 2;
                float reach = row == 0 || row == 3 ? 0.92f : 1f;
                var hip = Forge.Child(body.transform, "Bein " + i, new Vector3(sx * 0.15f, -0.02f, 0.08f - row * 0.058f) * k, Quaternion.Euler(0, -sx * splay[row], 0));
                Vector3 kneePos = new Vector3(sx * 0.15f * reach, 0.085f, 0) * k;
                var um = New(rng.Value);
                um.Wear(0.2f);
                um.Sub(Frame);
                um.Sphere(Vector3.zero, Vector3.one * 0.021f * k, 8, 6);
                um.Tube(new List<Vector3> { Vector3.zero, kneePos * 0.5f + new Vector3(0, 0.012f, 0) * k, kneePos }, 0.013f * k, 6, t => 1f - t * 0.25f, false);
                um.Sub(Main);
                um.Push(); um.Translate(kneePos * 0.52f + new Vector3(0, 0.016f, 0) * k); um.Rotate(0, 0, Mathf.Atan2(kneePos.y, kneePos.x) * Mathf.Rad2Deg);
                um.Box(Vector3.zero, new Vector3(kneePos.magnitude * 0.62f, 0.012f * k, 0.034f * k), 0.005f * k);
                um.Pop();
                RobotParts.Piston(um, new Vector3(sx * 0.012f, -0.014f, 0) * k, kneePos * 0.8f + new Vector3(0, -0.02f, 0) * k, 0.0045f * k, 0.4f);
                CritterForge.Part(hip.transform, name, "Schenkel " + i, um, paint);
                var knee = Forge.Child(hip.transform, "Knie " + i, kneePos);
                var lm = New(rng.Value);
                lm.Wear(0.24f);
                Vector3 tip = new Vector3(sx * 0.095f * reach, -0.235f, 0) * k;
                lm.Sub(Metal);
                lm.Push(); lm.Rotate(90f, 0, 0);
                lm.Cylinder(new Vector3(0, -0.014f * k, 0), 0.017f * k, 0.017f * k, 0.028f * k, 10);
                lm.Pop();
                lm.Sub(Frame);
                lm.Tube(new List<Vector3> { Vector3.zero, tip * 0.45f + new Vector3(sx * 0.016f, 0, 0) * k, tip * 0.86f }, 0.0115f * k, 6, t => 1f - t * 0.45f, false);
                lm.Sub(Second);
                lm.Push(); lm.Translate(tip * 0.36f + new Vector3(sx * 0.02f, 0, 0) * k); lm.Rotate(0, 0, Mathf.Atan2(tip.y, tip.x) * Mathf.Rad2Deg);
                lm.Box(Vector3.zero, new Vector3(tip.magnitude * 0.5f, 0.014f * k, 0.03f * k), 0.005f * k);
                lm.Pop();
                lm.Sub(RobotKit.Chrome);
                lm.Push(); lm.Translate(tip * 0.84f); lm.Rotate(Quaternion.FromToRotation(Vector3.up, tip.normalized));
                lm.Cylinder(Vector3.zero, 0.0075f * k, 0.0008f, tip.magnitude * 0.165f, 6);
                lm.Pop();
                CritterForge.Part(knee.transform, name, "Schiene " + i, lm, paint);
                legs.Add(hip.transform);
                knees.Add(knee.transform);
            }
            c.legs = legs.ToArray();
            c.knees = knees.ToArray();

            // Scheren: Oberarm, Unterarm, Scherenhand mit festem und beweglichem Finger; die rechte ist die große
            var claws = new List<Transform>();
            var pincers = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
            {
                float g = (s > 0 ? 1.32f : 0.9f) * k;
                var arm = Forge.Child(body.transform, s < 0 ? "Schere links" : "Schere rechts", new Vector3(s * 0.14f, -0.005f, 0.112f) * k, Quaternion.Euler(0, -s * 24f, 0));
                var am = New(rng.Value);
                am.Wear(0.22f);
                Vector3 elbow = new Vector3(s * 0.085f, 0.04f, 0.065f) * k, wrist = new Vector3(s * 0.06f, 0.012f, 0.15f) * k;
                am.Sub(Frame);
                am.Sphere(Vector3.zero, Vector3.one * 0.024f * k, 8, 6);
                am.Tube(new List<Vector3> { Vector3.zero, elbow, wrist }, 0.015f * k, 6, null, false);
                am.Sub(Metal);
                am.Sphere(elbow, Vector3.one * 0.021f * k, 8, 6);
                am.Sub(Accent);
                am.Push(); am.Translate((elbow + wrist) * 0.5f + new Vector3(0, 0.012f, 0) * k); am.Rotate(Quaternion.LookRotation((wrist - elbow).normalized));
                am.Box(Vector3.zero, new Vector3(0.036f * k, 0.03f * k, (wrist - elbow).magnitude * 0.7f), 0.01f * k);
                am.Pop();
                // Scherenhand
                Vector3 palm = wrist + new Vector3(0, 0, 0.045f * g);
                am.Sphere(palm, new Vector3(0.036f, 0.044f, 0.058f) * g, 12, 8);
                am.Tube(new List<Vector3> { palm + new Vector3(0, -0.018f, 0.03f) * g, palm + new Vector3(0, -0.026f, 0.085f) * g, palm + new Vector3(0, -0.016f, 0.14f) * g, palm + new Vector3(0, 0.0f, 0.168f) * g }, 0.02f * g, 7, t => 1f - t * 0.82f, true);
                am.Sub(Metal);
                for (int q = 0; q < 4; q++)
                {
                    am.Push(); am.Translate(palm + new Vector3(0, -0.012f + q * 0.002f, 0.07f + q * 0.022f) * g);
                    am.Cylinder(Vector3.zero, 0.0055f * g, 0.0006f, 0.012f * g, 5);
                    am.Pop();
                }
                Bolt(am, palm + new Vector3(s * 0.036f, 0.006f, 0.0f) * g, Vector3.right * s, 0.007f * g);
                Bolt(am, palm + new Vector3(-s * 0.036f, 0.006f, 0.0f) * g, Vector3.left * s, 0.007f * g);
                RobotParts.Hose(am, elbow + new Vector3(0, 0.02f, 0) * k, palm + new Vector3(0, 0.04f, -0.02f) * g, new Vector3(0, 0.014f, 0) * k, 0.0045f * k);
                CritterForge.Part(arm.transform, name, s < 0 ? "Arm L" : "Arm R", am, paint);
                var finger = Forge.Child(arm.transform, "Finger", palm + new Vector3(0, 0.022f, 0.028f) * g);
                var fm = New(rng.Value);
                fm.Wear(0.22f);
                fm.Sub(Frame);
                fm.Push(); fm.Rotate(0, 0, 90f); fm.Cylinder(new Vector3(0, -0.02f * g, 0), 0.012f * g, 0.012f * g, 0.04f * g, 8); fm.Pop();
                fm.Sub(Accent);
                fm.Tube(new List<Vector3> { new Vector3(0, 0.002f, -0.004f) * g, new Vector3(0, 0.012f, 0.05f) * g, new Vector3(0, 0.006f, 0.105f) * g, new Vector3(0, -0.012f, 0.138f) * g }, 0.016f * g, 7, t => 1f - t * 0.85f, true);
                fm.Sub(Metal);
                for (int q = 0; q < 3; q++)
                {
                    fm.Push(); fm.Translate(new Vector3(0, 0.0f - q * 0.001f, 0.045f + q * 0.024f) * g); fm.Rotate(180f, 0, 0);
                    fm.Cylinder(Vector3.zero, 0.005f * g, 0.0006f, 0.011f * g, 5);
                    fm.Pop();
                }
                CritterForge.Part(finger.transform, name, s < 0 ? "Finger L" : "Finger R", fm, paint);
                finger.transform.localRotation = Quaternion.Euler(-14f, 0, 0);
                claws.Add(arm.transform);
                pincers.Add(finger.transform);
            }
            c.claws = claws.ToArray();
            c.pincers = pincers.ToArray();

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.2f * k; col.center = new Vector3(0, 0.15f * k, 0);
            CritterForge.Animal(root, 8f, 0.25f);
            Lod(root, 0.006f);
            CritterForge.Finish(root, name);
        }

        // ------------------------------------------------------------------ Fisch

        /// <summary>Schuppenring: Kegelstumpf mit ovalem Querschnitt zwischen z0 (hinten) und z1 (vorn), Radien relativ zu W/H.</summary>
        static void Band(MeshBuilder mb, float z0, float z1, float r0, float r1, float W, float H, int seg = 16)
        {
            mb.Push(); mb.Translate(0, 0, z0); mb.Rotate(90f, 0, 0); mb.Scale(new Vector3(W, 1f, H));
            mb.Cylinder(Vector3.zero, r0, r1, z1 - z0, seg, false, false);
            mb.Pop();
        }

        public static void BuildFish(string name, int seed, Paint paint, string glow, float k)
        {
            var rng = new Rng(seed);
            var root = new GameObject(name);
            var c = root.AddComponent<Critter>();
            c.kind = CritterKind.Fish; c.speed = 1.6f; c.fleeSpeed = 7f; c.roam = 12f;
            var body = Forge.Child(root.transform, "Leib", new Vector3(0, 0, 0.02f * k));
            c.body = body.transform;
            float W = 0.05f * k, H = 0.092f * k;

            // Kopf und Vorderleib: Stirnschild, Unterkiefer, Kiemenspalten, zwei Schuppenringe
            var bm = New(rng.Value);
            bm.Wear(0.07f);
            bm.Sub(Main);
            bm.Sphere(new Vector3(0, 0, 0.1f * k), new Vector3(W * 0.95f, H * 0.9f, 0.108f * k), 16, 10);
            Band(bm, 0.046f * k, 0.108f * k, 1.0f, 0.9f, W, H);
            bm.Sub(Rubber);
            Band(bm, -0.004f * k, 0.06f * k, 0.94f, 0.94f, W, H);
            bm.Sphere(new Vector3(0, 0, 0.0f), new Vector3(W * 0.93f, H * 0.93f, 0.02f * k), 12, 6);
            bm.Sub(Main);
            Band(bm, -0.004f * k, 0.056f * k, 1.03f, 0.95f, W, H);
            bm.Sub(Second);
            Band(bm, 0.049f * k, 0.057f * k, 1.035f, 1.02f, W, H);
            Band(bm, -0.005f * k, 0.003f * k, 1.06f, 1.045f, W, H);
            bm.Push(); bm.Translate(0, H * 0.3f, 0.118f * k); bm.Rotate(-16f, 0, 0);
            bm.Sphere(Vector3.zero, new Vector3(W * 0.8f, H * 0.56f, 0.075f * k), 12, 7);                               // Stirnschild
            bm.Pop();
            bm.Push(); bm.Translate(0, -H * 0.42f, 0.13f * k); bm.Rotate(10f, 0, 0);
            bm.Sphere(Vector3.zero, new Vector3(W * 0.72f, H * 0.3f, 0.07f * k), 12, 6);                                // Unterkiefer
            bm.Pop();
            bm.Sub(Rubber);
            bm.Box(new Vector3(0, -H * 0.2f, 0.196f * k), new Vector3(W * 1.0f, 0.005f * k, 0.03f * k), 0.002f * k);    // Maulspalt
            for (int s = -1; s <= 1; s += 2)
            {
                for (int q = 0; q < 3; q++)
                {
                    // Kiemenspalten: Bögen, die dem ovalen Querschnitt folgen
                    float z = (0.092f - q * 0.014f) * k;
                    float rr = Mathf.Lerp(1.0f, 0.9f, (z - 0.05f * k) / (0.058f * k)) + 0.012f;
                    var arc = new List<Vector3>();
                    for (int a = 0; a <= 8; a++)
                    {
                        float ang = Mathf.Lerp(-62f + q * 6f, 40f - q * 8f, a / 8f) * Mathf.Deg2Rad;
                        arc.Add(new Vector3(s * Mathf.Cos(ang) * W * rr, Mathf.Sin(ang) * H * rr, z));
                    }
                    bm.Tube(arc, 0.0026f * k, 4, t => 0.5f + Mathf.Sin(t * Mathf.PI) * 0.7f, false);
                }
                // Barteln
                bm.Tube(new List<Vector3> { new Vector3(s * W * 0.45f, -H * 0.36f, 0.19f * k), new Vector3(s * W * 0.9f, -H * 0.62f, 0.2f * k), new Vector3(s * W * 1.3f, -H * 0.95f, 0.17f * k) }, 0.0028f * k, 4, t => 1f - t * 0.6f, false);
            }
            bm.Sub(Frame);
            for (int s = -1; s <= 1; s += 2)
            {
                bm.Push(); bm.Translate(s * W * 0.71f, H * 0.2f, 0.146f * k); bm.Rotate(0, s * 68f, 0); bm.Rotate(90f, 0, 0);
                bm.Cylinder(Vector3.zero, 0.0185f * k, 0.0125f * k, 0.009f * k, 14);
                bm.Pop();
                Bolt(bm, new Vector3(s * W * 0.93f, H * 0.42f, 0.07f * k), Vector3.right * s, 0.004f * k);
                Bolt(bm, new Vector3(s * W * 0.93f, -H * 0.5f, 0.03f * k), Vector3.right * s, 0.004f * k);
            }
            // Rückenkamm vorn
            bm.Sub(Accent);
            for (int q = 0; q < 3; q++)
            {
                float z = (0.075f - q * 0.032f) * k;
                Feather(bm, new Vector3(0, H * 0.92f, z), new Vector3(0, H * (1.55f + q * 0.22f), z - (0.05f + q * 0.012f) * k), 0.05f * k, Vector3.right, 0.06f, 0.35f, 3, Metal);
            }
            CritterForge.Part(body.transform, name, "Kopf", bm, paint);
            var em = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
            {
                em.Push(); em.Translate(s * W * 0.79f, H * 0.2f, 0.149f * k); em.Rotate(0, s * 68f, 0);
                em.Sphere(Vector3.zero, new Vector3(0.0078f, 0.0078f, 0.005f) * k, 8, 6);
                em.Pop();
                em.Box(new Vector3(s * (W * 1.0f + 0.0012f * k), -H * 0.02f, 0.026f * k), new Vector3(0.003f, 0.0045f, 0.036f) * k);
            }
            CritterForge.Glow(body.transform, name, "Leuchten", em, glow);

            // Brustflossen
            var fins = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
            {
                var fin = Forge.Child(body.transform, s < 0 ? "Flosse links" : "Flosse rechts", new Vector3(s * W * 0.93f, -H * 0.42f, 0.055f * k), Quaternion.Euler(0, s * 30f, s * -22f));
                var fm = New(rng.Value);
                fm.Sub(Frame);
                fm.Sphere(Vector3.zero, Vector3.one * 0.009f * k, 6, 5);
                fm.Sub(Accent);
                for (int q = 0; q < 5; q++)
                {
                    float a = (-28f + q * 17f) * Mathf.Deg2Rad;
                    Vector3 d = new Vector3(s * Mathf.Cos(a), -Mathf.Sin(a) * 0.5f, -Mathf.Sin(a) - 0.25f).normalized;
                    Feather(fm, d * 0.004f * k, d * (0.075f + Mathf.Sin(q / 4f * Mathf.PI) * 0.03f) * k, 0.03f * k, Vector3.up, 0.08f, 0.35f, 2, q % 2 == 0 ? Metal : -1);
                }
                CritterForge.Part(fin.transform, name, s < 0 ? "Brustflosse L" : "Brustflosse R", fm, paint);
                fins.Add(fin.transform);
            }
            c.fins = fins.ToArray();

            // Gliederkette: jedes Glied dreht um seine Vorderkante; dazwischen dunkle Faltenbälge
            var chain = new List<Transform>();
            float[] lens = { 0.1f, 0.09f, 0.055f };
            float[] rFront = { 0.98f, 0.8f, 0.54f };
            float[] rBack = { 0.82f, 0.56f, 0.3f };
            Transform parent = body.transform;
            float zPivot = 0f;
            for (int g = 0; g < 3; g++)
            {
                var seg = Forge.Child(parent, g == 2 ? "Schwanz" : "Glied " + (g + 1), new Vector3(0, 0, zPivot));
                float L = lens[g] * k;
                var sm = New(rng.Value);
                sm.Wear(0.07f);
                sm.Sub(Rubber);
                sm.Sphere(Vector3.zero, new Vector3(W * rFront[g] * 0.9f, H * rFront[g] * 0.92f, 0.026f * k), 12, 7);
                Band(sm, -L, 0f, rBack[g] * 0.93f, rFront[g] * 0.93f, W, H);                                            // Kern: in den Fugen bleibt es dunkel
                sm.Sub(g == 1 ? Second : Main);
                int bands = g == 2 ? 1 : 2;
                for (int q = 0; q < bands; q++)
                {
                    float t0 = (float)q / bands, t1 = (q + 1f) / bands;
                    float ra = Mathf.Lerp(rFront[g], rBack[g], t0), rb = Mathf.Lerp(rFront[g], rBack[g], t1);
                    sm.Sub(g == 1 ? Second : Main);
                    Band(sm, -L * t1, -L * t0 - (q == 0 ? 0.006f : -0.004f) * k, rb * 1.03f, ra * (q == 0 ? 0.97f : 0.99f), W, H);
                    sm.Sub(g == 1 ? Main : Second);
                    Band(sm, -L * t1 - 0.001f * k, -L * t1 + 0.007f * k, rb * 1.065f, rb * 1.05f, W, H);
                }
                // Abschluss hinten
                sm.Sub(Frame);
                sm.Sphere(new Vector3(0, 0, -L), new Vector3(W * rBack[g] * 0.96f, H * rBack[g] * 0.97f, 0.018f * k), 12, 6);
                for (int s = -1; s <= 1; s += 2) Bolt(sm, new Vector3(s * W * (rFront[g] + rBack[g]) * 0.5f, H * 0.3f * rBack[g], -L * 0.5f), Vector3.right * s, 0.0038f * k);
                if (g < 2)
                {
                    // Rückenflosse und Afterflosse: Strahlen mit Blechhaut
                    sm.Sub(Accent);
                    for (int q = 0; q < 3; q++)
                    {
                        float t = (q + 0.3f) / 3f;
                        float r = Mathf.Lerp(rFront[g], rBack[g], t);
                        float hgt = g == 0 ? 0.105f - q * 0.016f : 0.06f - q * 0.014f;
                        Feather(sm, new Vector3(0, H * r * 0.95f, -L * t), new Vector3(0, H * r + hgt * k, -L * t - (0.06f - g * 0.012f) * k), 0.05f * k, Vector3.right, 0.06f, 0.35f, 3, Metal);
                    }
                    if (g == 1)
                        for (int q = 0; q < 2; q++)
                        {
                            float t = (q + 0.3f) / 2f;
                            float r = Mathf.Lerp(rFront[g], rBack[g], t);
                            Feather(sm, new Vector3(0, -H * r * 0.95f, -L * t), new Vector3(0, -H * r - (0.05f - q * 0.014f) * k, -L * t - 0.05f * k), 0.045f * k, Vector3.right, 0.06f, 0.35f, 3, Metal);
                        }
                }
                else
                {
                    // Schwanzflosse: zwei gefächerte Lappen
                    sm.Sub(Accent);
                    for (int lobe = -1; lobe <= 1; lobe += 2)
                        for (int q = 0; q < 5; q++)
                        {
                            float a = (10f + q * 12.5f) * Mathf.Deg2Rad;
                            float len = (0.085f + q * 0.016f) * k;
                            Vector3 r0 = new Vector3(0, lobe * H * rBack[g] * 0.4f, -L + 0.004f * k);
                            Feather(sm, r0, r0 + new Vector3(0, lobe * Mathf.Sin(a), -Mathf.Cos(a)) * len, 0.034f * k, Vector3.right, 0.05f, 0.3f, 3, q % 2 == 1 ? Metal : -1);
                        }
                    sm.Sub(Metal);
                    sm.Sphere(new Vector3(0, 0, -L + 0.002f * k), new Vector3(W * 0.36f, H * 0.42f, 0.014f * k), 8, 6);
                }
                CritterForge.Part(seg.transform, name, g == 2 ? "Schwanzglied" : "Glied " + (g + 1), sm, paint);
                var lm = new MeshBuilder();
                float rm = (rFront[g] + rBack[g]) * 0.5f;
                for (int s = -1; s <= 1; s += 2)
                    lm.Box(new Vector3(s * (W * rm * 1.04f + 0.001f * k), -H * 0.02f, -L * 0.5f), new Vector3(0.003f * k, 0.0045f * k, L * 0.42f));
                CritterForge.Glow(seg.transform, name, "Seitenlinie " + (g + 1), lm, glow);
                chain.Add(seg.transform);
                parent = seg.transform;
                zPivot = -L;
            }
            c.spine = chain.ToArray();

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.16f * k;
            CritterForge.Animal(root, 5f, 0.05f);
            Lod(root, 0.006f);
            CritterForge.Finish(root, name);
        }
    }
}
