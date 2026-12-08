using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Y2555.Core;
using Y2555.Robots;
using Y2555.Vehicles;
using Y2555.Weapons;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Die Drohne des Spielers „Sperber“: Rumpf mit Glaskanzel, Stummelflügel mit Waffengondeln, vier schwenkbare Hubringe,
    /// Doppelleitwerk, Klappkufen – und eine vollständig eingerichtete Kanzel: Schalensitz, Instrumentenbrett mit Anzeigen,
    /// Waffenpult, Radio, Steuerknüppel, Schubhebel, Reflexvisier, Talisman am Kanzelbogen.
    /// Koordinaten: +z Nase, y = 0 Rumpfmitte, die Kufen stehen bei y = -0.86.
    /// </summary>
    public static partial class LandmarkForge
    {
        const string DronePrefabs = "Assets/Game/Prefabs/Fahrzeuge";

        /// <summary>Hubring mit Läufer: Mantel, Leuchtring, Streben, Nabe; der Läufer dreht als eigenes Objekt.</summary>
        static Transform LiftRing(Transform parent, string name, Vector3 pos, float r, List<Renderer> rings, List<Transform> rotors)
        {
            var nac = Forge.Child(parent, name, pos).transform;
            var hp = new HomeParts();
            // Mantel als Drehkörper mit Tragflächenprofil, außen ein Kupferband
            hp["DrohneLack"].Lathe(new List<Vector2> { new Vector2(r * 0.9f, -0.16f), new Vector2(r * 1.02f, -0.13f), new Vector2(r * 1.08f, 0f), new Vector2(r * 1.03f, 0.13f), new Vector2(r * 0.94f, 0.17f), new Vector2(r * 0.88f, 0.12f), new Vector2(r * 0.86f, -0.1f), new Vector2(r * 0.9f, -0.16f) }, 36, true);
            hp["RoboKupferBlank"].Lathe(new List<Vector2> { new Vector2(r * 1.07f, -0.035f), new Vector2(r * 1.1f, 0f), new Vector2(r * 1.07f, 0.035f) }, 36, true);
            for (int q = 0; q < 12; q++) { float a = q * Mathf.PI / 6f; RobotKit.Bolt(hp["RoboStahl"], new Vector3(Mathf.Cos(a) * r * 1.02f, 0.135f, Mathf.Sin(a) * r * 1.02f), Vector3.up, 0.012f); }
            // Streben und Nabe
            for (int q = 0; q < 3; q++)
            {
                float a = q * 2.094f + 0.5f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                hp["DrohneDunkel"].Push(); hp["DrohneDunkel"].Translate(d * r * 0.5f + Vector3.down * 0.08f); hp["DrohneDunkel"].Rotate(0, -a * Mathf.Rad2Deg, 0); hp["DrohneDunkel"].Box(Vector3.zero, new Vector3(r * 0.82f, 0.035f, 0.07f), 0.01f); hp["DrohneDunkel"].Pop();
            }
            hp["DrohneDunkel"].Lathe(new List<Vector2> { new Vector2(0.02f, -0.24f), new Vector2(0.13f, -0.16f), new Vector2(0.16f, -0.02f), new Vector2(0.12f, 0.08f), new Vector2(0.02f, 0.12f) }, 14, true);
            hp.Emit(nac, "Drohne " + name, false);
            var glow = new MeshBuilder();
            glow.Lathe(new List<Vector2> { new Vector2(r * 0.875f, -0.085f), new Vector2(r * 0.855f, -0.06f), new Vector2(r * 0.855f, 0.06f), new Vector2(r * 0.875f, 0.085f) }, 36, true);
            glow.Lathe(new List<Vector2> { new Vector2(r * 0.9f, -0.17f), new Vector2(r * 0.98f, -0.165f), new Vector2(r * 1.0f, -0.14f) }, 36, true);
            var gr = EmitGlow(nac, "Drohne " + name + " Glut", glow, Forge.LoadMat("DrohneRing"));
            rings.Add(gr.GetComponent<Renderer>());
            // Läufer: fünf gepfeilte Blätter
            var rot = Forge.Child(nac, "Laeufer").transform;
            var rm = new MeshBuilder(); rm.color = new Color(0.1f, 1f, 0.3f, 0f);
            for (int b = 0; b < 5; b++)
            {
                rm.Push(); rm.Rotate(0, b * 72f, 0); rm.Translate(0, -0.02f, 0);
                rm.Rotate(0, 0, 0);
                rm.Push(); rm.Translate(r * 0.46f, 0, 0); rm.Rotate(16f, -12f, 0); rm.Box(Vector3.zero, new Vector3(r * 0.74f, 0.012f, 0.16f), 0.004f); rm.Pop();
                rm.Pop();
            }
            rm.Cylinder(new Vector3(0, -0.06f, 0), 0.1f, 0.08f, 0.1f, 12);
            var rgo = Emit(rot, "Drohne " + name + " Laeufer", rm, Forge.LoadMat("RoboStahl"), false);
            rgo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            rotors.Add(rot);
            return nac;
        }

        [MenuItem("Y2555/Drohne bauen")]
        public static void BuildDrone()
        {
            Forge.EnsureFolder(DronePrefabs);
            var root = new GameObject("Drohne");
            var drone = root.AddComponent<Drone>();
            var hull = Forge.Child(root.transform, "Rumpf").transform;
            var hp = new HomeParts();
            var rng = hp.rng;
            string M = "DrohneLack", D = "DrohneDunkel", S = "RoboStahl", K = "RoboKupferBlank";

            // ---------------------------------------------------------------- Rumpf
            System.Func<float, float> prof = t => 0.18f + 0.82f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t * 0.94f + 0.03f) * Mathf.PI), 0.62f) * Mathf.Lerp(0.78f, 1f, Mathf.SmoothStep(0f, 1f, t * 2.2f));
            {
                var spine = new List<Vector3>();
                for (int i = 0; i <= 26; i++) { float t = i / 26f; spine.Add(new Vector3(0, (Mathf.Sin(t * Mathf.PI) * 0.1f - 0.12f + t * 0.1f) / 0.74f, Mathf.Lerp(-3.05f, 3.0f, t))); }
                var mb = hp[M];
                mb.Push(); mb.Scale(new Vector3(1f, 0.74f, 1f));
                mb.Tube(spine, 0.86f, 28, prof, true);
                mb.Pop();
                // Bauchwanne dunkel, Rückenfinne, Kupferstreifen an den Flanken
                var belly = new List<Vector3>();
                for (int i = 0; i <= 18; i++) { float t = Mathf.Lerp(0.08f, 0.92f, i / 18f); belly.Add(new Vector3(0, (Mathf.Sin(t * Mathf.PI) * 0.1f - 0.34f + t * 0.1f) / 0.5f, Mathf.Lerp(-3.05f, 3.0f, t))); }
                hp[D].Push(); hp[D].Scale(new Vector3(0.9f, 0.5f, 1f)); hp[D].Tube(belly, 0.86f, 20, prof, true); hp[D].Pop();
                for (int s = -1; s <= 1; s += 2)
                {
                    var stripe = new List<Vector3>();
                    for (int i = 0; i <= 14; i++) { float t = Mathf.Lerp(0.2f, 0.86f, i / 14f); stripe.Add(new Vector3(s * (0.86f * prof(t) + 0.012f), -0.02f + t * 0.06f, Mathf.Lerp(-3.05f, 3.0f, t))); }
                    hp[K].Tube(stripe, 0.022f, 5, null, true);
                }
                // Rückenwulst hinter der Kanzel, Lufteinläufe, Triebwerksbeulen, feine Spantfugen
                hp[D].Push(); hp[D].Scale(new Vector3(1f, 0.7f, 1f));
                hp[D].Tube(new List<Vector3> { new Vector3(0, 0.62f, -0.5f), new Vector3(0, 0.66f, -1.4f), new Vector3(0, 0.5f, -2.6f) }, 0.34f, 14, t => 1f - t * 0.55f, true);
                hp[D].Pop();
                for (int s = -1; s <= 1; s += 2)
                {
                    hp[M].Box(new Vector3(s * 0.5f, 0.36f, -0.85f), new Vector3(0.36f, 0.28f, 0.9f), 0.1f);
                    hp["RoboGummi"].Box(new Vector3(s * 0.5f, 0.36f, -0.41f), new Vector3(0.26f, 0.18f, 0.04f), 0.02f);
                    for (int q = 0; q < 3; q++) hp[S].Box(new Vector3(s * 0.5f, 0.3f + q * 0.06f, -0.4f), new Vector3(0.25f, 0.012f, 0.03f));
                    hp[M].Sphere(new Vector3(s * 0.58f, -0.02f, -1.95f), new Vector3(0.3f, 0.3f, 0.95f), 14, 10);
                    for (int q = 0; q < 4; q++) hp[D].Box(new Vector3(s * 0.82f, 0.02f, -1.6f - q * 0.14f), new Vector3(0.1f, 0.2f, 0.03f), 0.01f);
                    hp[K].Tube(new List<Vector3> { new Vector3(s * 0.2f, -0.16f, 2.85f), new Vector3(s * 0.46f, -0.2f, 2.1f), new Vector3(s * 0.64f, -0.22f, 1.3f) }, 0.016f, 5, null, true);
                }
                foreach (float tz in new[] { 0.14f, 0.27f, 0.4f, 0.88f })
                {
                    float rx = 0.86f * prof(tz) + 0.006f, cy = Mathf.Sin(tz * Mathf.PI) * 0.1f - 0.12f + tz * 0.1f, zz = Mathf.Lerp(-3.05f, 3.0f, tz);
                    var loop = new List<Vector3>();
                    for (int q = 0; q <= 32; q++) { float an = q / 32f * Mathf.PI * 2f; loop.Add(new Vector3(Mathf.Cos(an) * rx, cy + Mathf.Sin(an) * rx * 0.74f, zz)); }
                    hp[D].Tube(loop, 0.007f, 4, null, false);
                }
                // Nasenkappe mit Fühlerkranz
                hp[D].Sphere(new Vector3(0, -0.02f, 2.96f), new Vector3(0.2f, 0.17f, 0.24f), 14, 10);
                hp["RoboGlas"].Sphere(new Vector3(0, -0.02f, 3.12f), new Vector3(0.11f, 0.1f, 0.1f), 12, 8);
                for (int q = 0; q < 3; q++) hp[S].Tube(new List<Vector3> { new Vector3(Mathf.Cos(q * 2.09f + 1.57f) * 0.15f, Mathf.Sin(q * 2.09f + 1.57f) * 0.13f, 3.0f), new Vector3(Mathf.Cos(q * 2.09f + 1.57f) * 0.2f, Mathf.Sin(q * 2.09f + 1.57f) * 0.17f, 3.5f) }, 0.008f, 4, null, true);
                // Wartungsklappen, Lüftungskiemen, Schriftzug
                for (int s = -1; s <= 1; s += 2)
                {
                    RobotParts.Face(hp[D], new Vector3(s * 0.8f, -0.12f, -1.2f), new Vector3(s, -0.2f, 0).normalized, Vector3.up); RobotParts.Vent(hp[D], 0.6f, 0.24f, 5, 2.2f); hp[D].Pop();
                    RobotParts.Face(hp[M], new Vector3(s * 0.83f, -0.02f, -0.3f), new Vector3(s, 0, 0), Vector3.up); RobotParts.Hatch(hp[M], 0.5f, 0.34f, RobotKit.Main, 1.6f); hp[M].Pop();
                    RobotParts.Decal(hp["RoboSchrift"], new Vector3(s * 0.845f, 0.1f, -1.9f), new Vector3(s, 0.25f, 0).normalized, Vector3.up, 0.2f, "SN 4471-B", new Color(0.85f, 0.8f, 0.7f));
                    RobotParts.Decal(hp["RoboSchrift"], new Vector3(s * 0.7f, -0.3f, 1.6f), new Vector3(s, -0.5f, 0).normalized, Vector3.up, 0.12f, "ACHTUNG", new Color(0.9f, 0.7f, 0.1f));
                }
            }

            // ---------------------------------------------------------------- Stummelflügel, Gondeln, Leitwerk
            for (int s = -1; s <= 1; s += 2)
            {
                // Flügel: gepfeilt, mit Hängung; an der Spitze die Waffengondel, außen das Positionslicht
                var wing = hp[M];
                Vector3 r0 = new Vector3(s * 0.74f, -0.08f, 0.5f), r1 = new Vector3(s * 2.25f, -0.24f, 0.15f);
                for (int k = 0; k < 6; k++)
                {
                    float t0 = k / 6f, t1 = (k + 1) / 6f;
                    Vector3 a = Vector3.Lerp(r0, r1, t0), b = Vector3.Lerp(r0, r1, t1);
                    float c0 = Mathf.Lerp(1.9f, 1.0f, t0), c1 = Mathf.Lerp(1.9f, 1.0f, t1), h0 = Mathf.Lerp(0.17f, 0.08f, t0), h1 = Mathf.Lerp(0.17f, 0.08f, t1);
                    Vector3 fa = a + Vector3.forward * c0 * 0.45f, ra = a - Vector3.forward * c0 * 0.55f, fb = b + Vector3.forward * c1 * 0.45f, rb = b - Vector3.forward * c1 * 0.55f;
                    Vector3 ua = a + Vector3.up * h0, ub = b + Vector3.up * h1, da = a - Vector3.up * h0 * 0.6f, db = b - Vector3.up * h1 * 0.6f;
                    if (s < 0) { wing.Quad(fa, ua, ub, fb); wing.Quad(ua, ra, rb, ub); wing.Quad(ra, da, db, rb); wing.Quad(da, fa, fb, db); }
                    else { wing.Quad(fb, ub, ua, fa); wing.Quad(ub, rb, ra, ua); wing.Quad(rb, db, da, ra); wing.Quad(db, fb, fa, da); }
                }
                hp[K].Tube(new List<Vector3> { r0 + Vector3.forward * 0.69f, r1 + Vector3.forward * 0.39f }, 0.02f, 5, null, true);
                // Gondel
                Vector3 pod = new Vector3(s * 2.32f, -0.26f, 0.2f);
                var pm = hp[D];
                pm.Push(); pm.Translate(pod); pm.Rotate(90f, 0, 0);
                pm.Lathe(new List<Vector2> { new Vector2(0.02f, -1.0f), new Vector2(0.16f, -0.86f), new Vector2(0.22f, -0.3f), new Vector2(0.22f, 0.5f), new Vector2(0.16f, 0.9f), new Vector2(0.1f, 1.0f) }, 16, true);
                pm.Pop();
                RobotParts.Torus(hp[K], pod + Vector3.forward * 0.5f, Vector3.forward, 0.225f, 0.014f, 16, 0);
                hp[s > 0 ? "AugeGruen" : "LichtWarnRot"].Sphere(new Vector3(s * 2.56f, -0.24f, 0.1f), new Vector3(0.03f, 0.04f, 0.07f), 8, 6);
                // Raketenzellen auf der Flügelwurzel: drei Rohre, leicht nach oben gerichtet
                hp.Push(new Vector3(s * 1.05f, 0.16f, 0.25f), 0f, -7f);
                hp[D].Box(new Vector3(0, 0, 0), new Vector3(0.5f, 0.2f, 0.9f), 0.05f);
                for (int q = -1; q <= 1; q++)
                {
                    hp[S].Push(); hp[S].Translate(q * 0.15f, 0.01f, 0.46f); hp[S].Rotate(90f, 0, 0); hp[S].Cylinder(Vector3.zero, 0.058f, 0.058f, 0.03f, 10, false, true); hp[S].Pop();
                    hp["RoboGlas"].Push(); hp["RoboGlas"].Translate(q * 0.15f, 0.01f, 0.455f); hp["RoboGlas"].Rotate(90f, 0, 0); hp["RoboGlas"].Cylinder(Vector3.zero, 0.046f, 0.046f, 0.02f, 10); hp["RoboGlas"].Pop();
                }
                hp["RoboWarn"].Box(new Vector3(0, 0.105f, -0.2f), new Vector3(0.5f, 0.01f, 0.12f));
                hp.Pop();
                // Leitwerk: zwei nach außen gestellte Flossen
                var fin = hp[M];
                fin.Push(); fin.Translate(s * 0.34f, 0.18f, -2.35f); fin.Rotate(0, 0, s * -26f); fin.Rotate(-26f, 0, 0);
                fin.Box(new Vector3(0, 0.5f, 0), new Vector3(0.05f, 1.05f, 0.82f), 0.02f);
                fin.Box(new Vector3(0, 1.0f, -0.12f), new Vector3(0.04f, 0.3f, 0.5f), 0.015f);
                fin.Pop();
                hp[K].Push(); hp[K].Translate(s * 0.34f, 0.18f, -2.35f); hp[K].Rotate(0, 0, s * -26f); hp[K].Rotate(-26f, 0, 0); hp[K].Box(new Vector3(0, 1.16f, -0.12f), new Vector3(0.055f, 0.03f, 0.5f), 0.008f); hp[K].Box(new Vector3(0, 0.5f, 0.415f), new Vector3(0.056f, 1.0f, 0.02f), 0.006f); hp[K].Pop();
            }
            // Heckdüse mit Glutring
            hp[D].Push(); hp[D].Translate(0, -0.02f, -2.9f); hp[D].Rotate(-90f, 0, 0);
            hp[D].Lathe(new List<Vector2> { new Vector2(0.3f, 0f), new Vector2(0.34f, 0.2f), new Vector2(0.26f, 0.42f), new Vector2(0.2f, 0.4f), new Vector2(0.25f, 0.18f), new Vector2(0.1f, 0.02f) }, 18, true);
            hp[D].Pop();

            // ---------------------------------------------------------------- Waffen am Rumpf
            var twin = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
            {
                // Zwillings-MG unter dem Kinn
                Vector3 b = new Vector3(s * 0.2f, -0.4f, 2.0f);
                hp[D].Box(b + new Vector3(0, 0.04f, -0.1f), new Vector3(0.16f, 0.16f, 0.7f), 0.04f);
                hp[S].Push(); hp[S].Translate(b); hp[S].Rotate(90f, 0, 0); hp[S].Cylinder(new Vector3(0, 0.2f, 0), 0.03f, 0.026f, 0.75f, 10); hp[S].Cylinder(new Vector3(0, 0.86f, 0), 0.042f, 0.042f, 0.1f, 10); hp[S].Pop();
                twin.Add(Forge.Child(root.transform, s < 0 ? "Muendung MG links" : "Muendung MG rechts", b + Vector3.forward * 0.98f).transform);
            }
            // schwere Kanone in der linken Gondel
            {
                Vector3 b = new Vector3(-2.32f, -0.26f, 1.1f);
                hp[S].Push(); hp[S].Translate(b); hp[S].Rotate(90f, 0, 0);
                hp[S].Cylinder(Vector3.zero, 0.07f, 0.055f, 1.25f, 12);
                hp[S].Cylinder(new Vector3(0, 1.2f, 0), 0.085f, 0.085f, 0.2f, 12);
                hp[S].Pop();
                for (int q = 0; q < 3; q++) hp[D].Box(b + new Vector3(0, 0, 1.24f + q * 0.055f), new Vector3(0.2f, 0.035f, 0.025f));
                drone.heavyMuzzle = Forge.Child(root.transform, "Muendung Kanone", b + Vector3.forward * 1.45f).transform;
            }
            // Rotorkanone in der rechten Gondel: sechs Läufe, die sich drehen
            {
                Vector3 b = new Vector3(2.32f, -0.26f, 1.1f);
                var barrels = Forge.Child(root.transform, "Rotorkanone", b).transform;
                var bm = new MeshBuilder(); bm.color = new Color(0.12f, 1f, 0.3f, 0f);
                for (int q = 0; q < 6; q++)
                {
                    float a = q * Mathf.PI / 3f;
                    bm.Push(); bm.Translate(Mathf.Cos(a) * 0.06f, Mathf.Sin(a) * 0.06f, 0); bm.Rotate(90f, 0, 0); bm.Cylinder(Vector3.zero, 0.02f, 0.018f, 0.95f, 8); bm.Pop();
                }
                foreach (float z in new[] { 0.1f, 0.5f, 0.9f }) { bm.Push(); bm.Translate(0, 0, z); bm.Rotate(90f, 0, 0); bm.Cylinder(Vector3.zero, 0.095f, 0.095f, 0.035f, 14); bm.Pop(); }
                Emit(barrels, "Drohne Rotorlaeufe", bm, Forge.LoadMat(S), false);
                drone.rotaryBarrels = barrels;
                drone.rotaryMuzzle = Forge.Child(root.transform, "Muendung Rotor", b + Vector3.forward * 1.0f).transform;
            }
            // Impulslaser: Linsenrohr über der Nase
            {
                Vector3 b = new Vector3(0, 0.36f, 2.1f);
                hp[D].Box(b + new Vector3(0, -0.06f, -0.2f), new Vector3(0.2f, 0.14f, 0.7f), 0.04f);
                hp[K].Push(); hp[K].Translate(b); hp[K].Rotate(90f, 0, 0); hp[K].Cylinder(Vector3.zero, 0.055f, 0.05f, 0.55f, 12); hp[K].Pop();
                for (int q = 0; q < 4; q++) RobotParts.Torus(hp[S], b + Vector3.forward * (0.1f + q * 0.12f), Vector3.forward, 0.065f, 0.01f, 12, 0);
                hp["HeimHolo"].Sphere(b + Vector3.forward * 0.56f, new Vector3(0.04f, 0.04f, 0.02f), 10, 6);
                drone.laserMuzzle = Forge.Child(root.transform, "Muendung Laser", b + Vector3.forward * 0.62f).transform;
            }
            var cells = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
                for (int q = -1; q <= 1; q++)
                    cells.Add(Forge.Child(root.transform, "Raketenzelle " + cells.Count, new Vector3(s * 1.05f + q * 0.15f, 0.24f, 0.75f), Quaternion.Euler(-7f, 0, 0)).transform);
            drone.twinMuzzles = twin.ToArray();
            drone.missileCells = cells.ToArray();

            // ---------------------------------------------------------------- Kanzel innen: Wanne, Sitz, Instrumentenbrett, Pulte
            var lamps = new List<Renderer>();
            Vector3 radioPanel;
            {
                // Wanne: Boden, Seitenwände, Rückwand – alles gepolstert oder dunkel verkleidet
                hp["DrohneBoden"].Box(new Vector3(0, -0.5f, 0.75f), new Vector3(1.1f, 0.04f, 2.3f));
                for (int q = 0; q < 12; q++) hp["RoboGummi"].Box(new Vector3(0, -0.475f, 0.72f + q * 0.09f), new Vector3(0.62f, 0.012f, 0.03f));
                for (int s = -1; s <= 1; s += 2)
                {
                    hp["KapselInnen"].Push(); hp["KapselInnen"].Translate(s * 0.62f, -0.16f, 0.75f); hp["KapselInnen"].Rotate(0, 0, s * -14f); hp["KapselInnen"].Box(Vector3.zero, new Vector3(0.06f, 0.7f, 2.3f), 0.02f); hp["KapselInnen"].Pop();
                    hp[D].Box(new Vector3(s * 0.47f, -0.15f, 0.7f), new Vector3(0.24f, 0.36f, 1.5f), 0.03f);                                        // Seitenpult
                    hp["HeimHolo"].Box(new Vector3(s * 0.36f, -0.47f, 0.9f), new Vector3(0.012f, 0.012f, 1.6f));                                   // Fußraumlicht
                    hp[K].Tube(new List<Vector3> { new Vector3(s * 0.69f, 0.2f, -0.3f), new Vector3(s * 0.7f, 0.22f, 0.9f), new Vector3(s * 0.6f, 0.2f, 1.85f) }, 0.022f, 6, null, true);   // Kanzelrand
                    // Lautsprecher des Radios in der Seitenwand
                    hp[S].Push(); hp[S].Translate(s * 0.585f, -0.02f, 1.25f); hp[S].Rotate(0, s * -90f, 0); hp[S].Rotate(90f, 0, 0); hp[S].Cylinder(Vector3.zero, 0.075f, 0.075f, 0.012f, 16); hp[S].Pop();
                    for (int q = 0; q < 3; q++) RobotParts.Torus(hp[D], new Vector3(s * 0.572f, -0.02f, 1.25f), Vector3.right, 0.02f + q * 0.02f, 0.004f, 14, 0);
                }
                hp["KapselInnen"].Box(new Vector3(0, 0.1f, -0.42f), new Vector3(1.2f, 1.2f, 0.08f), 0.03f);                                        // Rückwand
                for (int q = 0; q < 3; q++) hp[D].Box(new Vector3(0, -0.2f + q * 0.3f, -0.375f), new Vector3(1.1f, 0.015f, 0.02f));
                // Schalensitz: Wanne, Lehne mit Wangen, Kopfstütze, Gurte
                hp[D].Box(new Vector3(0, -0.4f, 0.5f), new Vector3(0.5f, 0.16f, 0.6f), 0.04f);
                Cushion(hp["HeimLeder"], new Vector3(0, -0.28f, 0.56f), new Vector3(0.5f, 0.12f, 0.52f));
                Cushion(hp["HeimLeder"], new Vector3(0, 0.1f, 0.24f), new Vector3(0.48f, 0.72f, 0.13f), 0f, -12f);
                for (int s = -1; s <= 1; s += 2) Cushion(hp["HeimLeder"], new Vector3(s * 0.25f, 0.02f, 0.32f), new Vector3(0.09f, 0.5f, 0.24f), 0f, -12f);
                Cushion(hp["HeimLeder"], new Vector3(0, 0.56f, 0.16f), new Vector3(0.3f, 0.2f, 0.1f), 0f, -6f);
                hp[D].Box(new Vector3(0, 0.12f, 0.14f), new Vector3(0.54f, 0.9f, 0.05f), 0.03f);
                for (int s = -1; s <= 1; s += 2) hp["RoboGummi"].Box(new Vector3(s * 0.13f, 0.14f, 0.325f), new Vector3(0.05f, 0.6f, 0.012f));
                hp[S].Box(new Vector3(0, -0.12f, 0.34f), new Vector3(0.09f, 0.07f, 0.03f), 0.01f);
                drone.seat = Forge.Child(root.transform, "Sitz", new Vector3(0, -0.24f, 0.52f)).transform;

                // Instrumentenbrett: gewölbt, mit Blendschutz aus Leder; drei Anzeigen, Schalterreihen, Waffenlampen, Radio
                hp[D].Push(); hp[D].Translate(0, 0.1f, 1.3f); hp[D].Rotate(22f, 0, 0);
                hp[D].Box(Vector3.zero, new Vector3(1.16f, 0.52f, 0.1f), 0.03f);
                hp[D].Pop();
                Cushion(hp["HeimLeder"], new Vector3(0, 0.37f, 1.5f), new Vector3(1.24f, 0.07f, 0.44f));
                // Mittelkonsole zwischen den Knien: Schalterbank und kleine Anzeige
                hp[D].Box(new Vector3(0, -0.3f, 1.3f), new Vector3(0.2f, 0.4f, 0.3f), 0.03f);
                hp["DrohneAnzeige"].Box(new Vector3(0, -0.14f, 1.14f), new Vector3(0.14f, 0.004f, 0.1f));
                for (int q = 0; q < 4; q++) hp[q == 1 ? "RoboWarn" : S].Box(new Vector3(-0.06f + q * 0.04f, -0.09f, 1.22f), new Vector3(0.016f, 0.03f, 0.016f), 0.004f);
                hp.Push(new Vector3(0, 0.1f, 1.3f), 0f, 22f);
                hp["RoboGlas"].Box(new Vector3(0, 0.03f, -0.055f), new Vector3(0.4f, 0.28f, 0.01f));
                hp["DrohneAnzeige"].Box(new Vector3(0, 0.03f, -0.062f), new Vector3(0.36f, 0.24f, 0.003f));
                // künstlicher Horizont und Skalen auf der Mittelanzeige
                hp["HeimHolo"].Box(new Vector3(0, 0.03f, -0.066f), new Vector3(0.3f, 0.004f, 0.002f));
                for (int q = -3; q <= 3; q++) hp["HeimHolo"].Box(new Vector3(q * 0.04f, 0.03f + (q % 2 == 0 ? 0.012f : 0.007f), -0.066f), new Vector3(0.003f, q % 2 == 0 ? 0.024f : 0.014f, 0.002f));
                RobotParts.Torus(hp["HeimHolo"], new Vector3(0, 0.03f, -0.066f), Vector3.forward, 0.07f, 0.0025f, 24, 0);
                for (int s = -1; s <= 1; s += 2)
                {
                    hp["RoboGlas"].Box(new Vector3(s * 0.38f, 0.05f, -0.055f), new Vector3(0.28f, 0.22f, 0.01f));
                    hp[K].Box(new Vector3(s * 0.38f, 0.05f, -0.052f), new Vector3(0.3f, 0.24f, 0.006f), 0.004f);
                    // Schalterreihe und Drehknöpfe unter den Anzeigen
                    for (int q = 0; q < 5; q++)
                    {
                        hp[S].Box(new Vector3(s * 0.38f - 0.1f + q * 0.05f, -0.12f, -0.06f), new Vector3(0.012f, 0.03f, 0.03f), 0.003f);
                        hp[q == 2 ? "LichtWarnGelb" : "AugeGruen"].Box(new Vector3(s * 0.38f - 0.1f + q * 0.05f, -0.085f, -0.056f), new Vector3(0.008f, 0.008f, 0.004f));
                    }
                    hp[S].Push(); hp[S].Translate(s * 0.2f, -0.14f, -0.055f); hp[S].Rotate(-90f, 0, 0); hp[S].Cylinder(Vector3.zero, 0.022f, 0.018f, 0.03f, 12); hp[S].Pop();
                }
                hp[K].Box(new Vector3(0, 0.03f, -0.052f), new Vector3(0.42f, 0.3f, 0.006f), 0.004f);
                // linke Anzeige: Waffenpult mit fünf Lampen
                hp["DrohneAnzeige"].Box(new Vector3(-0.38f, 0.115f, -0.062f), new Vector3(0.24f, 0.05f, 0.003f));
                // Lüftungsdüsen außen
                for (int s = -1; s <= 1; s += 2) { hp[S].Push(); hp[S].Translate(s * 0.535f, 0.12f, -0.055f); hp[S].Rotate(-90f, 0, 0); hp[S].Cylinder(Vector3.zero, 0.03f, 0.03f, 0.015f, 12); hp[S].Pop(); }
                Vector3 lampBase = hp.World(new Vector3(-0.38f, 0.0f, -0.064f));
                Quaternion lampRot = Quaternion.Euler(22f, 0, 0);
                radioPanel = hp.World(new Vector3(0.38f, 0.05f, -0.07f));
                hp.Pop();
                // die Waffenlampen als eigene Objekte (ihre Helligkeit setzt das Spiel)
                for (int q = 0; q < 5; q++)
                {
                    var lm = new MeshBuilder();
                    // jedes Zeichen eine eigene Form: zwei Striche, Stern, Balken, Raute, Dreieck
                    if (q == 0) { lm.Box(new Vector3(-0.008f, 0, 0), new Vector3(0.006f, 0.03f, 0.002f)); lm.Box(new Vector3(0.008f, 0, 0), new Vector3(0.006f, 0.03f, 0.002f)); }
                    else if (q == 1) { for (int r = 0; r < 3; r++) { lm.Push(); lm.Rotate(0, 0, r * 60f); lm.Box(Vector3.zero, new Vector3(0.005f, 0.032f, 0.002f)); lm.Pop(); } }
                    else if (q == 2) lm.Box(Vector3.zero, new Vector3(0.016f, 0.03f, 0.002f));
                    else if (q == 3) { lm.Push(); lm.Rotate(0, 0, 45f); lm.Box(Vector3.zero, new Vector3(0.02f, 0.02f, 0.002f)); lm.Pop(); }
                    else { lm.Triangle(new Vector3(-0.014f, -0.014f, 0), new Vector3(0, 0.018f, 0), new Vector3(0.014f, -0.014f, 0)); lm.Triangle(new Vector3(0.014f, -0.014f, 0), new Vector3(0, 0.018f, 0), new Vector3(-0.014f, -0.014f, 0)); }
                    var lgo = Forge.Child(root.transform, "Waffenlampe " + q, lampBase + lampRot * new Vector3(-0.1f + q * 0.05f, 0, 0), lampRot);
                    var lr = EmitGlow(lgo.transform, "Drohne Waffenlampe " + q, lm, Forge.LoadMat("DrohneLampe")).GetComponent<Renderer>();
                    lamps.Add(lr);
                }

                // Reflexvisier über dem Brett: schräge Glasscheibe mit Leuchtkreis
                hp[D].Box(new Vector3(0, 0.43f, 1.42f), new Vector3(0.14f, 0.05f, 0.12f), 0.015f);
                for (int sd = -1; sd <= 1; sd += 2) hp[S].Tube(new List<Vector3> { new Vector3(sd * 0.05f, 0.45f, 1.42f), new Vector3(sd * 0.06f, 0.6f, 1.47f) }, 0.004f, 4, null, false);
                hp["DrohneVisier"].Push(); hp["DrohneVisier"].Translate(0, 0.56f, 1.434f); hp["DrohneVisier"].Rotate(28f, 0, 0);
                RobotParts.Torus(hp["DrohneVisier"], Vector3.zero, Vector3.forward, 0.028f, 0.0014f, 24, 0);
                hp["DrohneVisier"].Box(Vector3.zero, new Vector3(0.004f, 0.004f, 0.001f));
                hp["DrohneVisier"].Pop();

                // Seitenpulte: links Schubhebel in der Kulisse, rechts Radio und Schalterfeld; Pedale; Thermoskanne
                hp[S].Box(new Vector3(-0.47f, 0.035f, 0.95f), new Vector3(0.1f, 0.012f, 0.34f), 0.004f);
                hp["RoboGummi"].Box(new Vector3(-0.47f, 0.04f, 0.95f), new Vector3(0.02f, 0.014f, 0.3f));
                for (int q = 0; q < 6; q++) hp[q < 4 ? S : "RoboWarn"].Box(new Vector3(0.44f + (q % 2) * 0.06f, 0.045f, 0.5f + (q / 2) * 0.07f), new Vector3(0.03f, 0.02f, 0.03f), 0.006f);
                // Radio im rechten Pult: Gehäuse, Anzeige, zwei Knöpfe, Skalenlicht
                hp[K].Box(new Vector3(0.47f, 0.05f, 1.0f), new Vector3(0.2f, 0.035f, 0.3f), 0.01f);
                hp["RoboGlas"].Box(new Vector3(0.47f, 0.07f, 1.05f), new Vector3(0.16f, 0.006f, 0.12f));
                for (int q = 0; q < 9; q++) hp["DrohneLampe"].Box(new Vector3(0.405f + q * 0.016f, 0.074f, 1.05f + (q % 3 == 0 ? 0.012f : 0f)), new Vector3(0.003f, 0.002f, q % 3 == 0 ? 0.05f : 0.026f));
                for (int q = 0; q < 2; q++) { hp[S].Cylinder(new Vector3(0.41f + q * 0.12f, 0.068f, 0.91f), 0.024f, 0.02f, 0.03f, 14); hp[D].Box(new Vector3(0.41f + q * 0.12f, 0.1f, 0.92f), new Vector3(0.004f, 0.004f, 0.02f)); }
                for (int s = -1; s <= 1; s += 2)
                {
                    hp[S].Push(); hp[S].Translate(s * 0.16f, -0.34f, 1.25f); hp[S].Rotate(-34f, 0, 0); hp[S].Box(Vector3.zero, new Vector3(0.12f, 0.18f, 0.02f), 0.008f);
                    for (int q = 0; q < 4; q++) hp[S].Box(new Vector3(0, -0.06f + q * 0.04f, -0.014f), new Vector3(0.1f, 0.008f, 0.008f));
                    hp[S].Pop();
                }
                hp[S].Cylinder(new Vector3(-0.47f, 0.03f, 0.42f), 0.045f, 0.045f, 0.2f, 14);
                hp[K].Cylinder(new Vector3(-0.47f, 0.23f, 0.42f), 0.04f, 0.03f, 0.05f, 14);
                // Feuerlöscher und Netz mit Decke an der Rückwand
                hp["RoboRot"].Cylinder(new Vector3(-0.44f, -0.42f, -0.3f), 0.07f, 0.07f, 0.36f, 12);
                hp[S].Cylinder(new Vector3(-0.44f, -0.06f, -0.3f), 0.03f, 0.02f, 0.06f, 10);
                Cushion(hp["HeimWolleSenf"], new Vector3(0.3f, -0.3f, -0.3f), new Vector3(0.36f, 0.26f, 0.14f));
                for (int q = 0; q < 5; q++) hp["RoboGummi"].Tube(new List<Vector3> { new Vector3(0.1f + q * 0.1f, -0.46f, -0.22f), new Vector3(0.1f + q * 0.1f, -0.12f, -0.24f) }, 0.004f, 4, null, false);
                hp["RoboGummi"].Tube(new List<Vector3> { new Vector3(0.08f, -0.14f, -0.24f), new Vector3(0.52f, -0.14f, -0.24f) }, 0.005f, 4, null, false);
            }
            hp.Emit(hull, "Drohne", false);
            foreach (var mr in hull.GetComponentsInChildren<MeshRenderer>()) if (mr.sharedMaterial != null && mr.sharedMaterial.shader.name == "Y2555/Glass") mr.shadowCastingMode = ShadowCastingMode.Off;

            // Steuerknüppel und Schubhebel als bewegliche Teile, mit Griffpunkten für die Hände
            {
                var stick = Forge.Child(root.transform, "Knueppel", new Vector3(0.0f, -0.46f, 0.98f)).transform;
                var sm = new HomeParts();
                sm["RoboGummi"].Lathe(new List<Vector2> { new Vector2(0.07f, 0f), new Vector2(0.05f, 0.05f), new Vector2(0.03f, 0.09f) }, 12, true);
                sm["RoboStahl"].Cylinder(new Vector3(0, 0.08f, 0), 0.014f, 0.012f, 0.26f, 8);
                sm["DrohneDunkel"].Push(); sm["DrohneDunkel"].Translate(0, 0.4f, -0.01f); sm["DrohneDunkel"].Rotate(-12f, 0, 0); sm["DrohneDunkel"].Box(Vector3.zero, new Vector3(0.045f, 0.15f, 0.055f), 0.018f); sm["DrohneDunkel"].Pop();
                sm["RoboRot"].Box(new Vector3(0, 0.475f, 0.01f), new Vector3(0.02f, 0.012f, 0.02f), 0.004f);
                sm["RoboStahl"].Box(new Vector3(0, 0.4f, 0.03f), new Vector3(0.012f, 0.05f, 0.012f), 0.003f);
                sm.Emit(stick, "Drohne Knueppel", false);
                drone.stick = stick;
                drone.gripRight = Forge.Child(stick, "Griff rechts", new Vector3(0.0f, 0.4f, -0.01f), Quaternion.Euler(-12f, 0, 0)).transform;
                var thr = Forge.Child(root.transform, "Schubhebel", new Vector3(-0.47f, 0.03f, 0.95f)).transform;
                var tm = new HomeParts();
                tm["RoboStahl"].Box(new Vector3(0, 0.07f, 0), new Vector3(0.014f, 0.14f, 0.02f), 0.003f);
                tm["DrohneDunkel"].Push(); tm["DrohneDunkel"].Translate(0.02f, 0.15f, 0); tm["DrohneDunkel"].Rotate(0, 0, 90f); tm["DrohneDunkel"].Cylinder(new Vector3(0, -0.05f, 0), 0.024f, 0.024f, 0.1f, 12); tm["DrohneDunkel"].Pop();
                tm["RoboKupferBlank"].Box(new Vector3(0.02f, 0.15f, 0.026f), new Vector3(0.03f, 0.012f, 0.006f));
                tm.Emit(thr, "Drohne Schubhebel", false);
                drone.throttle = thr;
                drone.gripLeft = Forge.Child(thr, "Griff links", new Vector3(0.02f, 0.15f, 0)).transform;
            }
            // Talisman: kleiner Blechvogel an einer Schnur am Kanzelbogen, schwingt mit der Maschine
            {
                var charm = Forge.Child(root.transform, "Talisman", new Vector3(0.24f, 0.72f, 1.05f)).transform;
                var cm = new HomeParts();
                cm["RoboGummi"].Tube(new List<Vector3> { Vector3.zero, new Vector3(0, -0.16f, 0) }, 0.0016f, 4, null, false);
                cm["RoboKupferBlank"].Sphere(new Vector3(0, -0.19f, 0), new Vector3(0.016f, 0.014f, 0.03f), 10, 6);
                cm["RoboKupferBlank"].Sphere(new Vector3(0, -0.18f, 0.03f), Vector3.one * 0.011f, 8, 6);
                for (int s = -1; s <= 1; s += 2) CritterSmall.Feather(cm["RoboKupferBlank"], new Vector3(0, -0.185f, 0), new Vector3(s * 0.05f, -0.175f, -0.012f), 0.022f, Vector3.up, 0.1f, 0.3f, 2);
                cm.Emit(charm, "Drohne Talisman", false);
                var whip = charm.gameObject.AddComponent<RobotWhip>();
                whip.gain = 3.4f; whip.stiffness = 26f; whip.damping = 1.8f; whip.limit = 46f;
            }

            // ---------------------------------------------------------------- Kanzelhaube: Glas mit Spanten, fährt nach hinten oben auf
            {
                var canopy = Forge.Child(root.transform, "Haube", Vector3.zero).transform;
                var cp = new HomeParts();
                var glass = cp["DrohneKanzel"];
                const int NI = 18, NJ = 10;
                Vector3 c0 = new Vector3(0, 0.2f, 0.75f);
                System.Func<float, float, Vector3> dome = (u, v) =>
                {
                    // u: -1 hinten .. +1 vorn, v: 0 linker Rand .. 1 rechter Rand über den Scheitel
                    float half = 1.32f, w = 0.7f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u * 0.72f)), h = 0.72f * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.55f);
                    float a = v * Mathf.PI;
                    return c0 + new Vector3(-Mathf.Cos(a) * w, Mathf.Sin(a) * h, u * half);
                };
                for (int i = 0; i < NI; i++)
                    for (int j = 0; j < NJ; j++)
                    {
                        float u0 = Mathf.Lerp(-1f, 1f, i / (float)NI), u1 = Mathf.Lerp(-1f, 1f, (i + 1) / (float)NI), v0 = j / (float)NJ, v1 = (j + 1) / (float)NJ;
                        Vector3 a = dome(u0, v0), b = dome(u0, v1), c = dome(u1, v1), d = dome(u1, v0);
                        glass.Quad(a, b, c, d);
                        glass.Quad(d, c, b, a);
                    }
                // Spanten: zwei Bögen und der Scheitelholm, unten der Rahmen
                foreach (float u in new[] { -0.35f, 0.42f })
                {
                    var arch = new List<Vector3>();
                    for (int j = 0; j <= 14; j++) arch.Add(dome(u, j / 14f) * 1.0f + Vector3.up * 0.004f);
                    cp["RoboKupferBlank"].Tube(arch, 0.018f, 6, null, true);
                }
                var top = new List<Vector3>();
                for (int i = 0; i <= 14; i++) top.Add(dome(Mathf.Lerp(-0.98f, 0.98f, i / 14f), 0.5f) + Vector3.up * 0.004f);
                cp["RoboKupferBlank"].Tube(top, 0.014f, 6, null, true);
                foreach (float v in new[] { 0f, 1f })
                {
                    var rail = new List<Vector3>();
                    for (int i = 0; i <= 14; i++) rail.Add(dome(Mathf.Lerp(-0.99f, 0.99f, i / 14f), v));
                    cp["DrohneDunkel"].Tube(rail, 0.024f, 6, null, true);
                }
                // Deckenpult am Scheitelholm: Schalter, Leselicht
                cp["DrohneDunkel"].Box(c0 + new Vector3(0, 0.7f, -0.1f), new Vector3(0.2f, 0.03f, 0.3f), 0.01f);
                for (int q = 0; q < 4; q++) cp["RoboStahl"].Box(c0 + new Vector3(-0.06f + q * 0.04f, 0.68f, -0.14f), new Vector3(0.01f, 0.02f, 0.02f), 0.003f);
                cp["HeimLichtSanft"].Box(c0 + new Vector3(0, 0.682f, 0f), new Vector3(0.08f, 0.004f, 0.03f));
                cp.Emit(canopy, "Drohne Haube", false);
                foreach (var mr in canopy.GetComponentsInChildren<MeshRenderer>()) mr.shadowCastingMode = ShadowCastingMode.Off;
                drone.canopy = canopy;
            }

            // ---------------------------------------------------------------- Hubringe an Auslegern, Kufen
            var rings = new List<Renderer>(); var rotors = new List<Transform>(); var nacs = new List<Transform>();
            {
                var arms = new HomeParts();
                Vector3[] at = { new Vector3(-2.15f, 0.28f, 2.0f), new Vector3(2.15f, 0.28f, 2.0f), new Vector3(-2.3f, 0.5f, -1.9f), new Vector3(2.3f, 0.5f, -1.9f) };
                float[] rr = { 0.82f, 0.82f, 0.98f, 0.98f };
                for (int i = 0; i < 4; i++)
                {
                    Vector3 rootP = new Vector3(Mathf.Sign(at[i].x) * 0.62f, at[i].y > 0.4f ? 0.2f : 0.02f, at[i].z * 0.72f);
                    Vector3 tip = at[i] - new Vector3(Mathf.Sign(at[i].x) * rr[i] * 1.02f, 0, 0);
                    arms[M].Tube(new List<Vector3> { rootP, Vector3.Lerp(rootP, tip, 0.5f) + Vector3.up * 0.08f, tip }, 0.085f, 8, t => 1f - t * 0.25f, true);
                    arms[K].Sphere(tip, Vector3.one * 0.1f, 10, 8);
                    RobotParts.Piston(arms[S], rootP + new Vector3(0, -0.12f, 0.1f), Vector3.Lerp(rootP, tip, 0.7f) + new Vector3(0, -0.06f, 0), 0.02f, 0.45f);
                    nacs.Add(LiftRing(root.transform, "Hubring " + i, at[i], rr[i], rings, rotors));
                }
                arms.Emit(hull, "Drohne Ausleger", false);
            }
            var gear = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1f : 1f, sz = i < 2 ? 1f : -1f;
                var leg = Forge.Child(root.transform, "Kufe " + i, new Vector3(sx * 0.62f, -0.36f, sz * 1.25f)).transform;
                var lp = new HomeParts();
                Vector3 foot = new Vector3(sx * 0.32f, -0.47f, sz * 0.12f);
                lp["RoboStahl"].Tube(new List<Vector3> { Vector3.zero, foot * 0.55f + new Vector3(sx * 0.05f, 0, 0), foot }, 0.035f, 7, t => 1f - t * 0.3f, true);
                RobotParts.Piston(lp["RoboChrom"], new Vector3(0, -0.02f, -sz * 0.12f), foot * 0.75f, 0.014f, 0.45f);
                lp["RoboGummi"].Box(foot + Vector3.down * 0.015f, new Vector3(0.16f, 0.04f, 0.42f), 0.015f);
                lp["DrohneDunkel"].Sphere(Vector3.zero, Vector3.one * 0.055f, 8, 6);
                lp.Emit(leg, "Drohne Kufe " + i, false);
                gear.Add(leg);
            }
            drone.nacelles = nacs.ToArray(); drone.rotors = rotors.ToArray(); drone.rings = rings.ToArray(); drone.gear = gear.ToArray();
            drone.weaponLamps = lamps.ToArray();

            // ---------------------------------------------------------------- Radio mit Anzeige, Lichter, Kollision
            {
                var radio = root.AddComponent<DroneRadio>();
                var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Game/Art/Fonts/Rajdhani-Bold.ttf");
                System.Func<string, Vector3, float, Color, TextMesh> text = (n, p, size, col) =>
                {
                    var go = Forge.Child(root.transform, n, p, Quaternion.Euler(22f, 0, 0));
                    var tm = go.AddComponent<TextMesh>();
                    tm.font = font; tm.fontSize = 48; tm.characterSize = size; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = col; tm.lineSpacing = 0.8f;
                    if (font != null) go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                    go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    return tm;
                };
                radio.stationText = text("Radio Sender", radioPanel + Quaternion.Euler(22f, 0, 0) * new Vector3(0, 0.06f, 0), 0.0036f, new Color(1f, 0.7f, 0.3f));
                radio.titleText = text("Radio Titel", radioPanel + Quaternion.Euler(22f, 0, 0) * new Vector3(0, -0.03f, 0), 0.0026f, new Color(0.6f, 0.95f, 1f));
                var dm = new MeshBuilder();
                dm.Push(); dm.Translate(radioPanel); dm.Rotate(22f, 0, 0); dm.Box(new Vector3(0, 0.025f, 0.004f), new Vector3(0.22f, 0.003f, 0.002f)); dm.Pop();
                radio.dial = EmitGlow(root.transform, "Drohne Radioskala", dm, Forge.LoadMat("DrohneLampe")).GetComponent<Renderer>();
                drone.radio = radio;
                RadioForge.Assign(radio);

                var cabin = Forge.Child(root.transform, "Kanzellicht", new Vector3(0, 0.45f, 0.9f)).AddComponent<Light>();
                cabin.type = LightType.Point; cabin.color = new Color(0.6f, 0.85f, 1f); cabin.intensity = 0.5f; cabin.range = 2.2f; cabin.shadows = LightShadows.None;
                var ml = Forge.Child(root.transform, "Muendungslicht", new Vector3(0, 0, 3f)).AddComponent<Light>();
                ml.type = LightType.Point; ml.color = new Color(1f, 0.75f, 0.4f); ml.range = 14f; ml.intensity = 0f; ml.enabled = false; ml.shadows = LightShadows.None;
                drone.muzzleLight = ml;
                // Kollision: Rumpf, Flügel, Heck als einfache Körper
                int layer = LayerMask.NameToLayer("Interaktion");
                var body = Forge.Child(root.transform, "Kollision");
                var c1 = body.AddComponent<CapsuleCollider>(); c1.direction = 2; c1.radius = 0.72f; c1.height = 5.9f; c1.center = new Vector3(0, -0.02f, 0);
                var c2 = body.AddComponent<BoxCollider>(); c2.center = new Vector3(0, -0.15f, 0.25f); c2.size = new Vector3(5.2f, 0.4f, 1.5f);
                var c3 = body.AddComponent<BoxCollider>(); c3.center = new Vector3(0, -0.6f, 0f); c3.size = new Vector3(2.0f, 0.5f, 3.0f);
                body.layer = layer >= 0 ? layer : 0;
            }
            int world = LayerMask.NameToLayer("Welt");
            foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.gameObject.name != "Kollision") t.gameObject.layer = world;

            var prefab = Forge.SavePrefab(root, DronePrefabs, "Drohne");
            LibraryForge.Prefab("Drohne", prefab);
            Object.DestroyImmediate(root);

            // ---------------------------------------------------------------- Geschosse: Wespe und Laserbolzen
            {
                var go = new GameObject("Wespe");
                var body = Forge.Child(go.transform, "Koerper");
                var mp = new HomeParts();
                mp["DrohneDunkel"].Push(); mp["DrohneDunkel"].Rotate(90f, 0, 0);
                mp["DrohneDunkel"].Lathe(new List<Vector2> { new Vector2(0.012f, -0.11f), new Vector2(0.02f, -0.1f), new Vector2(0.022f, 0.04f), new Vector2(0.012f, 0.1f), new Vector2(0.002f, 0.125f) }, 10, true);
                mp["DrohneDunkel"].Pop();
                mp["RoboKupferBlank"].Push(); mp["RoboKupferBlank"].Rotate(90f, 0, 0); mp["RoboKupferBlank"].Cylinder(new Vector3(0, 0.02f, 0), 0.0235f, 0.0235f, 0.012f, 10); mp["RoboKupferBlank"].Pop();
                for (int q = 0; q < 4; q++) { mp["RoboStahl"].Push(); mp["RoboStahl"].Rotate(0, 0, q * 90f + 45f); mp["RoboStahl"].Box(new Vector3(0.03f, 0, -0.085f), new Vector3(0.03f, 0.003f, 0.035f)); mp["RoboStahl"].Pop(); }
                mp["HeimFeuer"].Sphere(new Vector3(0, 0, -0.12f), new Vector3(0.016f, 0.016f, 0.03f), 8, 6);
                mp.Emit(body.transform, "Wespe", false);
                foreach (var mr in body.GetComponentsInChildren<MeshRenderer>()) mr.shadowCastingMode = ShadowCastingMode.Off;
                var trail = go.AddComponent<TrailRenderer>();
                trail.sharedMaterial = Forge.LoadMat("FxSpur");
                trail.time = 0.55f; trail.startWidth = 0.09f; trail.endWidth = 0f; trail.minVertexDistance = 0.12f;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                var gl = Forge.Child(go.transform, "Schein", new Vector3(0, 0, -0.15f)).AddComponent<Light>();
                gl.type = LightType.Point; gl.color = new Color(1f, 0.6f, 0.25f); gl.intensity = 6f; gl.range = 7f; gl.shadows = LightShadows.None;
                var m = go.AddComponent<DroneMissile>();
                m.trail = trail; m.body = body; m.glow = gl;
                Forge.SetLayerRecursive(go, LayerMask.NameToLayer("Geschoss"));
                LibraryForge.Prefab("Wespe", Forge.SavePrefab(go, DronePrefabs, "Wespe"));
                Object.DestroyImmediate(go);

                var bolt = new GameObject("Laserbolzen");
                var lr = bolt.AddComponent<LineRenderer>();
                lr.sharedMaterial = Forge.LoadMat("FxSpurCyan");
                lr.textureMode = LineTextureMode.Stretch; lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false; lr.numCapVertices = 3;
                lr.alignment = LineAlignment.View; lr.positionCount = 2;
                var tr = bolt.AddComponent<Tracer>();
                tr.speed = 320f; tr.length = 15f; tr.width = 0.2f;
                LibraryForge.Prefab("Laserbolzen", Forge.SavePrefab(bolt, DronePrefabs, "Laserbolzen"));
                Object.DestroyImmediate(bolt);
            }
            AssetDatabase.SaveAssets();
            Forge.Log("Drohne gebaut");
            _ = rng;
        }
    }
}
