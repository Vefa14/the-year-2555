using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Was auf den Straßen der Megastadt liegen geblieben ist: Schweber und Lufttaxi-Wracks, Laternen, Kabelbrücken
    /// zwischen den Türmen, geflutete U-Bahn-Eingänge. Im Neon District dazu Leuchtschilder, Laternenketten,
    /// Pfützen und dampfende Schächte.
    /// </summary>
    public static class StreetForge
    {
        class Bag
        {
            public readonly MeshBuilder steel = new MeshBuilder(), rust = new MeshBuilder(), concrete = new MeshBuilder(), glass = new MeshBuilder(), cable = new MeshBuilder(), vine = new MeshBuilder();
            public readonly MeshBuilder warm = new MeshBuilder(), magenta = new MeshBuilder(), cyan = new MeshBuilder(), yellow = new MeshBuilder(), holoA = new MeshBuilder(), holoB = new MeshBuilder(), puddle = new MeshBuilder(), wood = new MeshBuilder();
            public readonly MeshBuilder sign = new MeshBuilder(), ticker = new MeshBuilder();
            public readonly MeshBuilder[] paint = { new MeshBuilder(), new MeshBuilder(), new MeshBuilder(), new MeshBuilder(), new MeshBuilder() };
            public static readonly string[] PaintMats = { "LackWeiss", "LackOrange", "LackTeal", "LackGelb", "LackRot" };
            public readonly List<(Vector3 pos, Color color, float intensity, float range)> lights = new List<(Vector3, Color, float, float)>();
            public readonly List<Vector3> vents = new List<Vector3>();
            public Bag()
            {
                steel.color = new Color(0.14f, 1f, 0.6f, 0.15f); rust.color = new Color(0.2f, 1f, 0.8f, 0.3f); concrete.color = new Color(0.12f, 1f, 0.6f, 0.5f);
                cable.color = new Color(0.1f, 1f, 0.5f, 0.2f); wood.color = new Color(0.15f, 1f, 0.5f, 0.3f);
                foreach (var p in paint) p.color = new Color(0.3f, 1f, 0.7f, 0.5f);
            }
        }

        static MeshBuilder Neon(Bag b, int i) => i % 3 == 0 ? b.magenta : (i % 3 == 1 ? b.cyan : b.yellow);
        static Color NeonColor(int i) => i % 3 == 0 ? new Color(1f, 0.15f, 0.7f) : (i % 3 == 1 ? new Color(0.1f, 0.9f, 1f) : new Color(1f, 0.8f, 0.15f));

        // ------------------------------------------------------------------ Bausteine

        static void Lamp(Bag b, Vector3 foot, Vector3 toRoad, ref Rng rng, bool lit, bool fallen, bool neon)
        {
            Quaternion q = Quaternion.LookRotation(toRoad, Vector3.up) * Quaternion.Euler(fallen ? rng.Range(72f, 88f) : rng.Range(-5f, 5f), 0, fallen ? rng.Range(-30f, 30f) : rng.Range(-4f, 4f));
            var mb = b.steel;
            mb.Push(); mb.Translate(foot); mb.Rotate(q);
            mb.Cylinder(Vector3.zero, 0.16f, 0.12f, 0.5f, 8);
            mb.Cylinder(new Vector3(0, 0.5f, 0), 0.09f, 0.06f, 6.6f, 8);
            mb.Tube(new List<Vector3> { new Vector3(0, 7.1f, 0), new Vector3(0, 7.6f, 0.4f), new Vector3(0, 7.7f, 1.5f) }, 0.05f, 6, null, false);
            mb.Box(new Vector3(0, 7.66f, 1.8f), new Vector3(0.34f, 0.14f, 0.8f), 0.04f);
            mb.Pop();
            if (lit && !fallen)
            {
                b.warm.Push(); b.warm.Translate(foot); b.warm.Rotate(q);
                b.warm.Box(new Vector3(0, 7.58f, 1.8f), new Vector3(0.26f, 0.03f, 0.66f));
                b.warm.Pop();
                if (rng.Chance(neon ? 0.75f : 0.22f)) b.lights.Add((foot + q * new Vector3(0, 6.6f, 1.8f), new Color(1f, 0.78f, 0.5f), neon ? 150f : 40f, neon ? 24f : 15f));
            }
        }

        /// <summary>Schweber: das Alltagsfahrzeug von einst, seit Jahrhunderten abgestellt.</summary>
        static void Hover(Bag b, Vector3 pos, float yaw, ref Rng rng)
        {
            bool flipped = rng.Chance(0.1f);
            Quaternion q = Quaternion.Euler(flipped ? rng.Range(150f, 200f) : rng.Range(-5f, 5f), yaw, flipped ? rng.Range(-20f, 20f) : rng.Range(-7f, 7f));
            Vector3 p = pos + Vector3.up * (flipped ? 1.1f : 0.42f);
            var body = b.paint[rng.Range(0, b.paint.Length)];
            body.Seed(rng.Value);
            body.Push(); body.Translate(p); body.Rotate(q);
            body.Sphere(new Vector3(0, 0.25f, 0), new Vector3(0.98f, 0.5f, 2.2f), 14, 8);
            body.Box(new Vector3(0, 0.1f, 0), new Vector3(1.9f, 0.3f, 3.6f), 0.14f);
            body.Pop();
            b.glass.Push(); b.glass.Translate(p); b.glass.Rotate(q);
            b.glass.Sphere(new Vector3(0, 0.62f, -0.2f), new Vector3(0.8f, 0.5f, 1.25f), 12, 7);
            b.glass.Pop();
            b.steel.Push(); b.steel.Translate(p); b.steel.Rotate(q);
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1f : 1f, sz = i < 2 ? 1f : -1f;
                b.steel.Cylinder(new Vector3(sx * 0.82f, -0.3f, sz * 1.35f), 0.36f, 0.42f, 0.24f, 10);
            }
            b.steel.Box(new Vector3(0, 0.05f, 2.16f), new Vector3(1.6f, 0.16f, 0.14f), 0.04f);
            b.steel.Box(new Vector3(0, 0.05f, -2.16f), new Vector3(1.6f, 0.16f, 0.14f), 0.04f);
            b.steel.Pop();
        }

        /// <summary>Lufttaxi: zwei Mantelrotoren an kurzen Flügeln, abgestürzt.</summary>
        static void AirTaxi(Bag b, Vector3 pos, float yaw, ref Rng rng)
        {
            Quaternion q = Quaternion.Euler(rng.Range(8f, 26f), yaw, rng.Range(-34f, 34f));
            Vector3 p = pos + Vector3.up * 1.3f;
            var body = b.paint[rng.Range(0, 2)];
            body.Seed(rng.Value);
            body.Push(); body.Translate(p); body.Rotate(q);
            body.Sphere(Vector3.zero, new Vector3(1.4f, 1.15f, 3.3f), 16, 9);
            body.Push(); body.Translate(0, 0.3f, -4.6f); body.Rotate(-8f, 0, 0); body.Box(Vector3.zero, new Vector3(0.5f, 0.5f, 3.4f), 0.14f); body.Pop();
            body.Push(); body.Translate(0, 1.2f, -6f); body.Rotate(-24f, 0, 0); body.Box(Vector3.zero, new Vector3(0.14f, 1.9f, 1.2f), 0.04f); body.Pop();
            body.Box(new Vector3(0, 0.5f, -0.4f), new Vector3(7.2f, 0.22f, 1.3f), 0.08f);
            body.Pop();
            b.glass.Push(); b.glass.Translate(p); b.glass.Rotate(q);
            b.glass.Sphere(new Vector3(0, 0.25f, 1.5f), new Vector3(1.22f, 0.98f, 1.9f), 12, 8);
            b.glass.Pop();
            b.steel.Push(); b.steel.Translate(p); b.steel.Rotate(q);
            for (int s = -1; s <= 1; s += 2)
            {
                bool torn = rng.Chance(0.4f);
                Vector3 c = torn ? new Vector3(s * rng.Range(5f, 9f), -1f, rng.Range(-3f, 4f)) : new Vector3(s * 3.9f, 0.6f, -0.4f);
                b.steel.Push(); b.steel.Translate(c); b.steel.Rotate(torn ? rng.Range(-70f, 70f) : 0f, 0, torn ? rng.Range(-60f, 60f) : 0f);
                b.steel.Cylinder(new Vector3(0, -0.3f, 0), 1.5f, 1.5f, 0.6f, 16, false, false);
                b.steel.Cylinder(new Vector3(0, -0.3f, 0), 1.36f, 1.36f, 0.6f, 16, false, false);
                b.steel.Cylinder(new Vector3(0, -0.2f, 0), 0.22f, 0.22f, 0.4f, 8);
                for (int k = 0; k < 4; k++) { b.steel.Push(); b.steel.Rotate(0, k * 90f + 20f, 0); b.steel.Box(new Vector3(0.75f, 0, 0), new Vector3(1.3f, 0.04f, 0.2f)); b.steel.Pop(); }
                b.steel.Pop();
                b.steel.Tube(new List<Vector3> { new Vector3(s * 0.7f, -1.0f, 1.6f), new Vector3(s * 0.9f, -1.5f, 0f), new Vector3(s * 0.7f, -1.0f, -1.6f) }, 0.06f, 5, null, false);
            }
            b.steel.Pop();
            // Schleifspur: aufgeworfene Platten
            for (int i = 0; i < 6; i++)
            {
                b.concrete.Push(); b.concrete.Translate(pos + Quaternion.Euler(0, yaw, 0) * new Vector3(rng.Range(-2f, 2f), 0.1f, -4f - i * 2.4f)); b.concrete.Rotate(rng.Range(-24f, 24f), rng.Range(0f, 360f), rng.Range(-24f, 24f));
                b.concrete.Box(Vector3.zero, new Vector3(rng.Range(0.8f, 1.8f), 0.18f, rng.Range(0.8f, 1.6f)), 0.03f);
                b.concrete.Pop();
            }
        }

        /// <summary>U-Bahn-Eingang: Die Treppe führt ins Wasser, das Schild darüber leuchtet noch.</summary>
        static void Subway(Bag b, Vector3 pos, float yaw, ref Rng rng, int index)
        {
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            b.concrete.Push(); b.concrete.Translate(pos); b.concrete.Rotate(q);
            b.concrete.Box(new Vector3(-1.9f, 0.5f, 0), new Vector3(0.3f, 1f, 7f), 0.04f);
            b.concrete.Box(new Vector3(1.9f, 0.5f, 0), new Vector3(0.3f, 1f, 7f), 0.04f);
            b.concrete.Box(new Vector3(0, 0.5f, -3.5f), new Vector3(4.1f, 1f, 0.3f), 0.04f);
            // sichtbare Stufen am offenen Ende, die im Wasser verschwinden
            for (int i = 0; i < 4; i++) b.concrete.Box(new Vector3(0, 0.06f - i * 0.17f, 3.2f - i * 0.42f), new Vector3(3.5f, 0.17f, 0.42f));
            b.concrete.Pop();
            b.puddle.Push(); b.puddle.Translate(pos); b.puddle.Rotate(q);
            b.puddle.Quad(new Vector3(-1.75f, -0.32f, -3.35f), new Vector3(-1.75f, -0.32f, 2.4f), new Vector3(1.75f, -0.32f, 2.4f), new Vector3(1.75f, -0.32f, -3.35f));
            b.puddle.Pop();
            b.steel.Push(); b.steel.Translate(pos); b.steel.Rotate(q);
            for (int s = -1; s <= 1; s += 2)
            {
                b.steel.Tube(new List<Vector3> { new Vector3(s * 1.55f, 1.0f, -3.2f), new Vector3(s * 1.55f, 1.0f, 2.6f), new Vector3(s * 1.55f, 0.2f, 3.6f) }, 0.04f, 6, null, false);
                b.steel.Cylinder(new Vector3(s * 2.1f, 0, 3.4f), 0.07f, 0.06f, 3.4f, 6);
            }
            b.steel.Box(new Vector3(0, 3.3f, 3.4f), new Vector3(4.5f, 0.5f, 0.16f), 0.04f);
            b.steel.Pop();
            var neon = Neon(b, index);
            neon.Seed(rng.Value);
            neon.Push(); neon.Translate(pos); neon.Rotate(q);
            neon.Cylinder(new Vector3(0, 3.02f, 3.5f), 0.34f, 0.34f, 0.56f, 12);
            neon.Box(new Vector3(0, 3.3f, 3.5f), new Vector3(3.6f, 0.08f, 0.02f));
            neon.Pop();
            b.lights.Add((pos + q * new Vector3(0, 2.6f, 3.9f), NeonColor(index), 50f, 13f));
        }

        /// <summary>Kabelbrücke zwischen zwei Türmen: durchhängendes Seilpaar mit Laufrost und Ranken.</summary>
        static void CableBridge(Bag b, Vector3 a, Vector3 c, ref Rng rng)
        {
            Vector3 dir = (c - a); float len = dir.magnitude; dir /= len;
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            float sag = len * rng.Range(0.05f, 0.09f);
            int n = Mathf.Max(8, Mathf.RoundToInt(len / 2.2f));
            var left = new List<Vector3>(); var right = new List<Vector3>(); var railL = new List<Vector3>(); var railR = new List<Vector3>();
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                Vector3 p = Vector3.Lerp(a, c, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * sag;
                left.Add(p - side * 0.9f); right.Add(p + side * 0.9f);
                railL.Add(p - side * 1.0f + Vector3.up * 1.15f); railR.Add(p + side * 1.0f + Vector3.up * 1.15f);
                if (i < n && !rng.Chance(0.08f))
                {
                    // Laufrost; einzelne Felder fehlen
                    Vector3 p2 = Vector3.Lerp(a, c, (i + 1f) / n) + Vector3.down * Mathf.Sin((i + 1f) / n * Mathf.PI) * sag;
                    b.steel.Quad(p - side * 0.85f, p2 - side * 0.85f, p2 + side * 0.85f, p + side * 0.85f);
                    b.steel.Quad(p + side * 0.85f + Vector3.down * 0.06f, p2 + side * 0.85f + Vector3.down * 0.06f, p2 - side * 0.85f + Vector3.down * 0.06f, p - side * 0.85f + Vector3.down * 0.06f);
                }
                if (i % 2 == 0)
                {
                    b.cable.Tube(new List<Vector3> { p - side * 0.9f, p - side * 1.0f + Vector3.up * 1.15f }, 0.02f, 4, null, false);
                    b.cable.Tube(new List<Vector3> { p + side * 0.9f, p + side * 1.0f + Vector3.up * 1.15f }, 0.02f, 4, null, false);
                }
                if (i % 3 == 1 && rng.Chance(0.7f))
                    BuildingForge.VineStrip(b.vine, p - side * (rng.Chance(0.5f) ? 0.9f : -0.9f), dir, side, rng.Range(1.2f, 2.4f), rng.Range(4f, 13f), ref rng, 0);
            }
            b.cable.Tube(left, 0.07f, 6, null, false); b.cable.Tube(right, 0.07f, 6, null, false);
            b.cable.Tube(railL, 0.04f, 5, null, false); b.cable.Tube(railR, 0.04f, 5, null, false);
            // loses Kabelbündel daneben
            var loose = new List<Vector3>();
            for (int i = 0; i <= 10; i++) { float t = i / 10f; loose.Add(Vector3.Lerp(a, c, t) + side * 1.6f + Vector3.down * (Mathf.Sin(t * Mathf.PI) * sag * 1.7f + 0.5f)); }
            b.cable.Tube(loose, 0.11f, 6, null, false);
        }

        /// <summary>Leuchtschild quer zur Fassade: Rahmen, Holo-Fläche auf beiden Seiten, Neonrand.</summary>
        static Color signColor;

        static void BladeSign(Bag b, Vector3 wall, Vector3 normal, float height, float y, ref Rng rng, int index)
        {
            signColor = NeonColor(index);
            Vector3 along = Vector3.Cross(Vector3.up, normal);
            float depth = rng.Range(1.3f, 2.2f);
            Vector3 c = wall + normal * (depth * 0.5f + 0.3f) + Vector3.up * (y + height * 0.5f);
            Quaternion q = Quaternion.LookRotation(along, Vector3.up);
            b.steel.Push(); b.steel.Translate(c); b.steel.Rotate(q);
            b.steel.Box(Vector3.zero, new Vector3(0.22f, height, depth), 0.03f);
            b.steel.Box(new Vector3(0, height * 0.32f, -depth * 0.5f - 0.15f), new Vector3(0.08f, 0.08f, 0.34f));
            b.steel.Box(new Vector3(0, -height * 0.32f, -depth * 0.5f - 0.15f), new Vector3(0.08f, 0.08f, 0.34f));
            b.steel.Pop();
            float hw = depth * 0.5f - 0.08f, hh = height * 0.5f - 0.08f;
            if (index % 4 == 3)
            {
                var holo = index % 8 == 3 ? b.holoA : b.holoB;
                holo.Seed(rng.Value);
                holo.Push(); holo.Translate(c); holo.Rotate(q);
                holo.Quad(new Vector3(0.125f, -hh, -hw), new Vector3(0.125f, hh, -hw), new Vector3(0.125f, hh, hw), new Vector3(0.125f, -hh, hw));
                holo.Quad(new Vector3(-0.125f, -hh, hw), new Vector3(-0.125f, hh, hw), new Vector3(-0.125f, hh, -hw), new Vector3(-0.125f, -hh, -hw));
                holo.Pop();
            }
            else
            {
                // Schriftzug aus dem Schilder-Atlas, hochkant gestellt (von unten nach oben zu lesen)
                int tile = rng.Range(0, SignForge.Count);
                Vector4 uv = SignForge.TileUV(tile);
                var saved = b.sign.extra;
                b.sign.extra = new Vector2(rng.Chance(0.9f) ? 1f : 0f, rng.Value);
                b.sign.Push(); b.sign.Translate(c); b.sign.Rotate(q);
                Vector2 t00 = new Vector2(uv.x, uv.y + uv.w), t10 = new Vector2(uv.x + uv.z, uv.y + uv.w), t11 = new Vector2(uv.x + uv.z, uv.y), t01 = new Vector2(uv.x, uv.y);
                b.sign.Quad(new Vector3(0.125f, -hh, -hw), new Vector3(0.125f, hh, -hw), new Vector3(0.125f, hh, hw), new Vector3(0.125f, -hh, hw), Vector3.right, t00, t10, t11, t01);
                b.sign.Quad(new Vector3(-0.125f, -hh, hw), new Vector3(-0.125f, hh, hw), new Vector3(-0.125f, hh, -hw), new Vector3(-0.125f, -hh, -hw), Vector3.left, t00, t10, t11, t01);
                b.sign.Pop();
                b.sign.extra = saved;
                signColor = SignForge.TileColor(tile);
            }
            var neon = Neon(b, index);
            neon.Seed(rng.Value);
            neon.Push(); neon.Translate(c); neon.Rotate(q);
            neon.Box(new Vector3(0, 0, depth * 0.5f + 0.02f), new Vector3(0.06f, height, 0.05f));
            neon.Box(new Vector3(0, height * 0.5f + 0.02f, 0), new Vector3(0.06f, 0.05f, depth));
            neon.Pop();
        }

        static void Puddle(Bag b, Vector3 pos, float radius, ref Rng rng)
        {
            int n = 10;
            var ring = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, r = radius * rng.Range(0.55f, 1.1f);
                Vector3 p = pos + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r * 0.75f);
                p.y = Mathf.Max(WorldMap.Height(p.x, p.z), pos.y - 0.05f) + 0.035f;
                ring[i] = p;
            }
            Vector3 c = pos + Vector3.up * 0.035f;
            for (int i = 0; i < n; i++) b.puddle.Triangle(c, ring[(i + 1) % n], ring[i]);
        }

        static void Crates(Bag b, Vector3 pos, ref Rng rng)
        {
            int n = rng.Range(2, 6);
            for (int i = 0; i < n; i++)
            {
                float s = rng.Range(0.6f, 1.3f);
                var mb = rng.Chance(0.5f) ? b.wood : b.rust;
                mb.Push(); mb.Translate(pos + new Vector3(rng.Range(-1.6f, 1.6f), s * 0.5f + (i > 2 ? 1.1f : 0f), rng.Range(-1.2f, 1.2f))); mb.Rotate(0, rng.Range(0f, 90f), 0);
                mb.Box(Vector3.zero, new Vector3(s, s, s * rng.Range(0.9f, 1.6f)), 0.04f);
                mb.Pop();
            }
        }

        /// <summary>Garküche am Straßenrand: Karren mit Plane, Tresen mit Töpfen und Flaschen, Hocker, Laternen, Leuchtband.</summary>
        static void Stall(Bag b, Vector3 pos, float yaw, ref Rng rng, int index)
        {
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            var body = b.paint[rng.Range(0, b.paint.Length)];
            var roof = b.paint[rng.Range(0, b.paint.Length)];
            foreach (var mb in new[] { body, roof, b.steel, b.rust, b.warm, b.glass, b.wood }) { mb.Push(); mb.Translate(pos); mb.Rotate(q); }
            body.Box(new Vector3(0, 0.72f, 0), new Vector3(2.4f, 0.86f, 1.1f), 0.04f);
            for (int k = 0; k < 3; k++) body.Box(new Vector3(-0.8f + k * 0.8f, 0.72f, 0.56f), new Vector3(0.7f, 0.7f, 0.02f), 0.01f);
            b.wood.Box(new Vector3(0, 1.19f, 0.08f), new Vector3(2.7f, 0.06f, 1.4f), 0.015f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.steel.Push(); b.steel.Translate(s * 0.9f, 0.3f, -0.62f); b.steel.Rotate(90f, 0, 0); b.steel.Cylinder(new Vector3(0, -0.05f, 0), 0.3f, 0.3f, 0.1f, 14); b.steel.Pop();
                for (int z = -1; z <= 1; z += 2) b.steel.Cylinder(new Vector3(s * 1.22f, 1.2f, z * 0.52f), 0.025f, 0.025f, 1.35f + (z < 0 ? 0.3f : 0f), 6);
            }
            b.steel.Tube(new List<Vector3> { new Vector3(-1.2f, 0.9f, -0.56f), new Vector3(-1.75f, 1.0f, -0.56f), new Vector3(-1.9f, 0.95f, -0.56f) }, 0.022f, 5, null, false);
            // Plane: nach vorn abfallend, mit Blende und Leuchtband
            roof.Push(); roof.Translate(0, 2.7f, 0.05f); roof.Rotate(12f, 0, 0);
            roof.Box(Vector3.zero, new Vector3(3.0f, 0.05f, 2.0f), 0.015f);
            roof.Box(new Vector3(0, -0.14f, 0.98f), new Vector3(3.0f, 0.28f, 0.03f));
            roof.Pop();
            var neon = Neon(b, index);
            neon.Seed(rng.Value);
            neon.Push(); neon.Translate(pos); neon.Rotate(q);
            neon.Box(new Vector3(0, 2.36f, 1.03f), new Vector3(2.2f, 0.12f, 0.03f));
            neon.Box(new Vector3(0, 0.3f, 0.57f), new Vector3(2.3f, 0.03f, 0.02f));
            neon.Pop();
            // Töpfe über der Glut, Schalen, Flaschen, Gewürzkiste
            for (int k = 0; k < 2; k++)
            {
                b.steel.Cylinder(new Vector3(-0.75f + k * 0.62f, 1.22f, -0.1f), 0.22f, 0.25f, 0.26f, 12);
                b.warm.Cylinder(new Vector3(-0.75f + k * 0.62f, 1.225f, -0.1f), 0.27f, 0.27f, 0.012f, 12);
            }
            for (int k = 0; k < 6; k++) b.glass.Cylinder(new Vector3(0.25f + k * 0.14f, 1.22f, -0.32f + (k % 2) * 0.1f), 0.04f, 0.03f, 0.2f + (k % 3) * 0.05f, 8);
            for (int k = 0; k < 4; k++) body.Cylinder(new Vector3(0.3f + k * 0.26f, 1.22f, 0.36f), 0.09f, 0.11f, 0.05f, 10);
            b.wood.Box(new Vector3(1.0f, 1.32f, -0.3f), new Vector3(0.4f, 0.2f, 0.3f), 0.01f);
            // Hocker vor dem Tresen
            for (int k = 0; k < 3; k++)
            {
                Vector3 sp = new Vector3(-0.9f + k * 0.9f + rng.Range(-0.1f, 0.1f), 0, 1.25f + rng.Range(-0.1f, 0.15f));
                b.steel.Cylinder(sp, 0.03f, 0.03f, 0.55f, 6);
                b.steel.Cylinder(sp, 0.17f, 0.15f, 0.03f, 10);
                roof.Cylinder(sp + Vector3.up * 0.55f, 0.18f, 0.18f, 0.06f, 12);
            }
            // zwei Laternen unter der Plane
            for (int s = -1; s <= 1; s += 2)
            {
                b.steel.Cylinder(new Vector3(s * 0.9f, 2.2f, 0.75f), 0.006f, 0.006f, 0.28f, 4);
                b.warm.Seed(rng.Value);
                b.warm.Sphere(new Vector3(s * 0.9f, 2.08f, 0.75f), new Vector3(0.13f, 0.17f, 0.13f), 8, 6);
            }
            foreach (var mb in new[] { body, roof, b.steel, b.rust, b.warm, b.glass, b.wood }) mb.Pop();
            b.lights.Add((pos + q * new Vector3(0, 2.0f, 0.7f), new Color(1f, 0.72f, 0.42f), 70f, 11f));
        }

        // ------------------------------------------------------------------ Abschnitt

        static bool City(Vector2 p, out RegionSample reg)
        {
            reg = WorldMap.Regions(p.x, p.y);
            return reg.overgrowth + reg.neon > 0.6f;
        }

        public static void BuildTile(SectionContext ctx)
        {
            var plan = CityPlan.Get();
            var bag = new Bag();
            int counter = 0, props = 0;

            // --- entlang der Straßen
            foreach (var st in plan.streets)
            {
                Vector2 d = (st.b - st.a); float len = d.magnitude; d /= len;
                Vector2 side = new Vector2(-d.y, d.x);
                var rng = new Rng(Mathf.RoundToInt(st.a.x * 3f + st.a.y * 7f + st.b.x * 11f) + 901);
                for (float t = 6f; t < len; t += 9f)
                {
                    Vector2 mid = st.a + d * t;
                    float r1 = rng.Value, r2 = rng.Value, r3 = rng.Value, r4 = rng.Value;
                    if (!ctx.Contains(mid) || !City(mid, out var reg)) continue;
                    if (WorldMap.RiverDistance(mid.x, mid.y, out _) < 30f) continue;
                    if (WorldMap.Normal(mid.x, mid.y).y < 0.97f) continue;
                    bool neon = reg.neon > 0.45f;
                    float half = st.width * 0.5f;
                    float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                    int slot = Mathf.RoundToInt(t / 9f);

                    // Laternen am Fahrbahnrand, abwechselnd links und rechts
                    int every = neon ? 2 : 4;
                    if (slot % every == 0)
                    {
                        float s = (slot / every) % 2 == 0 ? 1f : -1f;
                        Vector2 lp = mid + side * s * (half - 1.2f);
                        if (plan.LotAt(lp.x, lp.y, 0.5f) == null)
                        {
                            Lamp(bag, WorldMap.OnGround(lp), new Vector3(-side.x * s, 0, -side.y * s), ref rng, r1 < (neon ? 0.85f : 0.3f), r2 < (neon ? 0.05f : 0.12f), neon);
                            props++;
                        }
                    }
                    // liegengebliebene Schweber
                    if (r3 < (neon ? 0.1f : 0.13f))
                    {
                        Vector2 vp = mid + side * rng.Range(-half + 2.5f, half - 2.5f);
                        Hover(bag, WorldMap.OnGround(vp), yaw + (rng.Chance(0.7f) ? rng.Range(-14f, 14f) : rng.Range(0f, 360f)), ref rng);
                        props++;
                    }
                    // Lufttaxi-Wracks: selten, auf breiten Straßen
                    if (st.avenue && !neon && r4 < 0.022f)
                    {
                        AirTaxi(bag, WorldMap.OnGround(mid + side * rng.Range(-4f, 4f)), rng.Range(0f, 360f), ref rng);
                        props++;
                    }
                    // Pfützen: im Neon District überall, sonst in Senken
                    if (r1 > (neon ? 0.35f : 0.9f))
                    {
                        Vector2 pp = mid + side * rng.Range(-half + 2f, half - 2f);
                        Puddle(bag, WorldMap.OnGround(pp), rng.Range(1.4f, neon ? 4.6f : 3f), ref rng);
                    }
                    if (neon)
                    {
                        // Laternenketten quer über die Gasse
                        if (slot % 3 == 1 && !st.avenue)
                        {
                            float y = rng.Range(5.5f, 8.5f);
                            Vector3 a = WorldMap.OnGround(mid - side * (half + 0.4f), y), c = WorldMap.OnGround(mid + side * (half + 0.4f), y + rng.Range(-1f, 1f));
                            var pts = new List<Vector3>();
                            int n = 8;
                            for (int i = 0; i <= n; i++) { float u = (float)i / n; pts.Add(Vector3.Lerp(a, c, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * 1.3f); }
                            bag.cable.Tube(pts, 0.025f, 4, null, false);
                            var glow = rng.Chance(0.5f) ? bag.warm : Neon(bag, counter);
                            for (int i = 1; i < n; i++) { glow.Seed(rng.Value); glow.Sphere(pts[i] + Vector3.down * 0.22f, new Vector3(0.15f, 0.2f, 0.15f), 7, 5); }
                            if (rng.Chance(0.85f)) bag.lights.Add((pts[n / 2] + Vector3.down * 0.6f, rng.Chance(0.5f) ? new Color(1f, 0.75f, 0.45f) : NeonColor(counter), 90f, 19f));
                            counter++;
                        }
                        // dampfende Schächte
                        if (r2 > 0.9f)
                        {
                            Vector3 vp = WorldMap.OnGround(mid + side * rng.Range(-half + 2f, half - 2f), 0.03f);
                            bag.steel.Cylinder(vp + Vector3.down * 0.02f, 0.5f, 0.5f, 0.05f, 12);
                            bag.vents.Add(vp);
                        }
                        // Kistenstapel an der Hauswand
                        if (r4 > 0.86f) Crates(bag, WorldMap.OnGround(mid + side * (rng.Chance(0.5f) ? 1f : -1f) * (half - 1.4f)), ref rng);
                        // Garküchen am Straßenrand: hier spielt sich das Leben ab
                        if (slot % 4 == 2 && r3 > 0.4f)
                        {
                            float sgn = rng.Chance(0.5f) ? 1f : -1f;
                            Vector2 sp = mid + side * sgn * (half - 1.3f);
                            Stall(bag, WorldMap.OnGround(sp), Mathf.Atan2(-side.x * sgn, -side.y * sgn) * Mathf.Rad2Deg, ref rng, counter++);
                        }
                    }
                    else if (r2 > 0.955f) Crates(bag, WorldMap.OnGround(mid + side * (rng.Chance(0.5f) ? 1f : -1f) * (half - 1.6f)), ref rng);
                }
            }

            // --- an den Grundstücken: Leuchtschilder, Neonbänder, U-Bahn-Eingänge, Kabelbrücken
            for (int li = 0; li < plan.lots.Count; li++)
            {
                var lot = plan.lots[li];
                if (!ctx.Contains(lot.Center)) continue;
                var rng = new Rng(lot.seed * 31 + 5);
                if (!City(lot.Center, out var reg)) continue;
                bool neon = reg.neon > 0.45f || lot.neon;
                bool built = lot.kind != LotKind.Park && lot.kind != LotKind.Plaza && lot.kind != LotKind.Rubble && lot.kind != LotKind.Ruin;
                Vector2[] corners = { new Vector2(lot.rect.xMin, lot.rect.yMin), new Vector2(lot.rect.xMax, lot.rect.yMin), new Vector2(lot.rect.xMax, lot.rect.yMax), new Vector2(lot.rect.xMin, lot.rect.yMax) };
                Vector2[] normals = { Vector2.down, Vector2.right, Vector2.up, Vector2.left };
                if (neon && built && lot.kind != LotKind.Round)
                {
                    for (int e = 0; e < 4; e++)
                    {
                        Vector2 a = corners[e], c = corners[(e + 1) % 4], nrm = normals[e];
                        float elen = Vector2.Distance(a, c);
                        Vector2 probe = (a + c) * 0.5f + nrm * 4f;
                        if (plan.StreetDistance(probe.x, probe.y) > 0f) continue;      // nur Straßenseiten
                        Vector3 n3 = new Vector3(nrm.x, 0, nrm.y);
                        // Neonband über dem Erdgeschoss
                        if (rng.Chance(0.7f))
                        {
                            var nb = Neon(bag, counter++);
                            nb.Seed(rng.Value);
                            Vector2 m = (a + c) * 0.5f + nrm * 0.12f;
                            nb.Push(); nb.Translate(new Vector3(m.x, lot.ground + rng.Range(3.6f, 4.6f), m.y)); nb.Rotate(0, Mathf.Atan2(c.x - a.x, c.y - a.y) * Mathf.Rad2Deg, 0);
                            nb.Box(Vector3.zero, new Vector3(0.07f, 0.09f, elen * rng.Range(0.5f, 0.92f)));
                            nb.Pop();
                        }
                        // Leuchtschilder in mehreren Höhen
                        int signs = Mathf.Clamp(Mathf.RoundToInt(elen / 11f), 1, 5);
                        for (int s = 0; s < signs; s++)
                        {
                            if (!rng.Chance(0.75f)) continue;
                            Vector2 w = Vector2.Lerp(a, c, (s + rng.Range(0.25f, 0.75f)) / signs);
                            float h = rng.Range(2.6f, 8f);
                            float y = rng.Chance(0.55f) ? rng.Range(4.5f, 11f) : rng.Range(11f, Mathf.Min(34f, lot.height * 0.5f));
                            BladeSign(bag, new Vector3(w.x, lot.ground, w.y), n3, h, y, ref rng, counter++);
                            if (y < 18f && rng.Chance(0.7f)) bag.lights.Add((new Vector3(w.x, lot.ground + Mathf.Min(y + h * 0.3f, 8f), w.y) + n3 * 3f, signColor, 210f, 24f));
                        }
                        // große Werbetafel flach vor der Fassade, auf einem Stahlgerüst
                        if (elen > 18f && rng.Chance(0.45f))
                        {
                            float bw = Mathf.Min(elen * 0.6f, rng.Range(9f, 16f)), bh = bw / (SignForge.TileAspect);
                            int rows = rng.Chance(0.4f) ? 2 : 1;
                            float by = lot.ground + rng.Range(9f, Mathf.Clamp(lot.height * 0.3f, 12f, 30f));
                            Vector2 bm = Vector2.Lerp(a, c, rng.Range(0.35f, 0.65f));
                            Vector3 bc = new Vector3(bm.x, by, bm.y) + n3 * 0.9f;
                            Vector3 al = new Vector3(c.x - a.x, 0, c.y - a.y).normalized;
                            Quaternion bq = Quaternion.LookRotation(n3, Vector3.up);
                            bag.steel.Push(); bag.steel.Translate(bc); bag.steel.Rotate(bq);
                            bag.steel.Box(new Vector3(0, bh * rows * 0.5f, -0.12f), new Vector3(bw + 0.5f, bh * rows + 0.5f, 0.2f), 0.04f);
                            for (int k = -1; k <= 1; k += 2)
                            {
                                bag.steel.Box(new Vector3(k * bw * 0.4f, bh * rows * 0.5f, -0.55f), new Vector3(0.16f, bh * rows + 1.6f, 0.16f));
                                bag.steel.Box(new Vector3(k * bw * 0.4f, bh * rows * 0.2f, -0.6f), new Vector3(0.12f, 0.12f, 0.9f));
                                bag.steel.Box(new Vector3(k * bw * 0.4f, bh * rows * 0.85f, -0.6f), new Vector3(0.12f, 0.12f, 0.9f));
                            }
                            // Laufsteg mit Strahlern unter der Tafel
                            bag.steel.Box(new Vector3(0, -0.5f, 0.5f), new Vector3(bw + 0.4f, 0.08f, 1.0f));
                            for (int k = 0; k < 4; k++) bag.steel.Box(new Vector3(-bw * 0.42f + k * bw * 0.28f, -0.3f, 0.95f), new Vector3(0.3f, 0.2f, 0.2f), 0.03f);
                            bag.steel.Pop();
                            for (int r = 0; r < rows; r++)
                            {
                                int tile = rng.Range(0, SignForge.Count);
                                Vector4 uv = SignForge.TileUV(tile);
                                var saved = bag.sign.extra;
                                bag.sign.extra = new Vector2(rng.Chance(0.92f) ? 1f : 0f, rng.Value);
                                float y0 = r * bh + 0.06f, y1 = (r + 1) * bh - 0.06f;
                                if (r == 1 || (rows == 1 && rng.Chance(0.3f)))
                                {
                                    // Laufschrift aus Leuchtpunkten: die Eckenfarbe trägt das Kachelrechteck
                                    var savedT = bag.ticker.extra; var savedC = bag.ticker.color;
                                    bag.ticker.extra = new Vector2(rng.Chance(0.94f) ? 1f : 0f, rng.Value);
                                    bag.ticker.color = new Color(uv.x, uv.y, uv.z, uv.w);
                                    bag.ticker.Push(); bag.ticker.Translate(bc); bag.ticker.Rotate(bq);
                                    bag.ticker.Quad(new Vector3(bw * 0.5f, y0, 0), new Vector3(bw * 0.5f, y1, 0), new Vector3(-bw * 0.5f, y1, 0), new Vector3(-bw * 0.5f, y0, 0), Vector3.forward,
                                        new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                                    bag.ticker.Pop();
                                    bag.ticker.extra = savedT; bag.ticker.color = savedC;
                                    bag.lights.Add((bc + n3 * 5f + Vector3.up * (y0 + bh * 0.5f), SignForge.TileColor(tile), 320f, 34f));
                                    continue;
                                }
                                bag.sign.Push(); bag.sign.Translate(bc); bag.sign.Rotate(bq);
                                bag.sign.Quad(new Vector3(bw * 0.5f, y0, 0), new Vector3(bw * 0.5f, y1, 0), new Vector3(-bw * 0.5f, y1, 0), new Vector3(-bw * 0.5f, y0, 0), Vector3.forward,
                                    new Vector2(uv.x, uv.y), new Vector2(uv.x, uv.y + uv.w), new Vector2(uv.x + uv.z, uv.y + uv.w), new Vector2(uv.x + uv.z, uv.y));
                                bag.sign.Pop();
                                bag.sign.extra = saved;
                                bag.lights.Add((bc + n3 * 5f + Vector3.up * (y0 + bh * 0.5f) + al * rng.Range(-2f, 2f), SignForge.TileColor(tile), 320f, 34f));
                            }
                        }
                    }
                }
                // U-Bahn-Eingänge auf Plätzen und an Parks
                if ((lot.kind == LotKind.Plaza || lot.kind == LotKind.Park) && rng.Chance(0.55f))
                {
                    Vector2 sp = lot.Center + new Vector2(rng.Range(-0.25f, 0.25f) * lot.rect.width, rng.Range(-0.25f, 0.25f) * lot.rect.height);
                    if (WorldMap.Normal(sp.x, sp.y).y > 0.985f) { Subway(bag, WorldMap.OnGround(sp), rng.Range(0, 4) * 90f, ref rng, counter++); props++; }
                }
                // Kabelbrücke zum nächsten hohen Nachbarn über die Straße
                if (built && lot.height > 70f && rng.Chance(0.4f))
                {
                    Lot best = null; float bd = 90f;
                    for (int k = li + 1; k < plan.lots.Count; k++)
                    {
                        var o = plan.lots[k];
                        if (o.height < 70f || o.kind == LotKind.Park || o.kind == LotKind.Plaza || o.kind == LotKind.Rubble || o.kind == LotKind.Ruin) continue;
                        float dx = Mathf.Max(0f, Mathf.Max(o.rect.xMin - lot.rect.xMax, lot.rect.xMin - o.rect.xMax));
                        float dz = Mathf.Max(0f, Mathf.Max(o.rect.yMin - lot.rect.yMax, lot.rect.yMin - o.rect.yMax));
                        // genau gegenüber: in einer Achse überlappend, in der anderen durch eine Straße getrennt
                        if ((dx > 12f && dz < 0.01f || dz > 12f && dx < 0.01f) && dx + dz < bd) { bd = dx + dz; best = o; }
                    }
                    if (best != null)
                    {
                        float y = Mathf.Min(lot.height, best.height) * rng.Range(0.3f, 0.6f);
                        Vector3 a, c;
                        if (best.rect.xMin > lot.rect.xMax || best.rect.xMax < lot.rect.xMin)
                        {
                            float z = (Mathf.Max(lot.rect.yMin, best.rect.yMin) + Mathf.Min(lot.rect.yMax, best.rect.yMax)) * 0.5f;
                            bool east = best.rect.xMin > lot.rect.xMax;
                            a = new Vector3(east ? lot.rect.xMax : lot.rect.xMin, lot.ground + y, z);
                            c = new Vector3(east ? best.rect.xMin : best.rect.xMax, best.ground + y, z);
                        }
                        else
                        {
                            float x = (Mathf.Max(lot.rect.xMin, best.rect.xMin) + Mathf.Min(lot.rect.xMax, best.rect.xMax)) * 0.5f;
                            bool north = best.rect.yMin > lot.rect.yMax;
                            a = new Vector3(x, lot.ground + y, north ? lot.rect.yMax : lot.rect.yMin);
                            c = new Vector3(x, best.ground + y, north ? best.rect.yMin : best.rect.yMax);
                        }
                        // die Fassade kann zurückspringen: ein Stück in den Turm hinein verankern
                        Vector3 dir = (c - a).normalized;
                        CableBridge(bag, a - dir * 5f, c + dir * 5f, ref rng);
                        props++;
                    }
                }
            }

            // --- ausgeben
            Transform group = null;
            void Emit(string name, MeshBuilder mb, string mat, bool collider, bool shadows = true)
            {
                if (mb.VertexCount == 0) return;
                if (group == null) group = ctx.Group("Strassen");
                var go = Forge.Child(group, name);
                var mesh = ctx.Keep(mb.ToMesh($"Strasse {name} {ctx.tx} {ctx.tz}"));
                var mr = Forge.Render(go, mesh, Forge.LoadMat(mat));
                if (!shadows) mr.shadowCastingMode = ShadowCastingMode.Off;
                if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                go.layer = ctx.worldLayer;
            }
            Emit("Stahl", bag.steel, "StahlDunkel", true);
            Emit("Rost", bag.rust, "Rost", true);
            Emit("Beton", bag.concrete, "Beton", true);
            Emit("Glas", bag.glass, "Spiegelglas", false);
            Emit("Kabel", bag.cable, "Kabel", false);
            Emit("Ranken", bag.vine, "Ranke", false, false);
            Emit("Holz", bag.wood, "Holz", true);
            for (int i = 0; i < bag.paint.Length; i++) Emit("Lack " + i, bag.paint[i], Bag.PaintMats[i], true);
            Emit("Licht warm", bag.warm, "LichtWarm", false, false);
            Emit("Neon Magenta", bag.magenta, "NeonMagenta", false, false);
            Emit("Neon Cyan", bag.cyan, "NeonCyan", false, false);
            Emit("Neon Gelb", bag.yellow, "NeonGelb", false, false);
            Emit("Leuchtschilder", bag.sign, "Leuchtschild", false, false);
            Emit("Laufschrift", bag.ticker, "Laufschrift", false, false);
            Emit("Schilder A", bag.holoA, "HoloReklame", false, false);
            Emit("Schilder B", bag.holoB, "HoloReklameWarm", false, false);
            Emit("Pfuetzen", bag.puddle, "Pfuetze", false, false);
            if (bag.lights.Count > 0 || bag.vents.Count > 0)
            {
                if (group == null) group = ctx.Group("Strassen");
                var lg = Forge.Child(group, "Lichter");
                for (int i = 0; i < bag.lights.Count; i++)
                {
                    var l = Forge.Child(lg.transform, "Licht " + i, bag.lights[i].pos).AddComponent<Light>();
                    l.type = LightType.Point; l.color = bag.lights[i].color; l.intensity = bag.lights[i].intensity; l.range = bag.lights[i].range; l.shadows = LightShadows.None;
                }
                var steam = GameLibrary.Prefab("Schachtdampf");
                if (steam != null)
                    foreach (var v in bag.vents)
                    {
                        var s = (GameObject)PrefabUtility.InstantiatePrefab(steam, lg.transform);
                        s.transform.position = v;
                    }
            }
            if (props > 0) Forge.Log($"Abschnitt {ctx.tx},{ctx.tz}: {props} Straßenobjekte, {bag.lights.Count} Lichter, {bag.vents.Count} Schächte");
        }
    }
}
