using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using Y2555.Minimap;
using Y2555.Robots;
using static Y2555.EditorTools.RobotKit;
using static Y2555.EditorTools.RobotParts;

namespace Y2555.EditorTools
{
    public enum TorsoKind { Box, Barrel, Wedge, Pod, Slab, Disc }
    public enum HeadKind { Camera, Visor, Dome, Cluster, None }
    public enum LegKind { Wheels, Biped, BipedReverse, Quad, Hexa, Hover, Tracks, None }
    public enum ToolKind { None, Shears, Welder, Gripper, Basket, Crate, Gun, TwinGun, Cannon, Lamp }

    /// <summary>
    /// Setzt Roboter aus dem Baukasten zusammen: Rumpf, Kopf, Beine, Werkzeug oder Waffe, Lackierung.
    /// Aus wenigen Bausteinen entstehen so Dutzende Modelle.
    /// </summary>
    public class RobotSpec
    {
        public string name;
        public string designation;
        public RobotClass cls = RobotClass.Collector;
        public float scale = 1f;
        public TorsoKind torso = TorsoKind.Box;
        public HeadKind head = HeadKind.Camera;
        public LegKind legs = LegKind.Wheels;
        public ToolKind tool = ToolKind.None;
        public string main = "RoboWeiss", second = "RoboOrange", accent = "RoboTeal", frame = "RoboDunkel";
        public float health = 60f;
        public float speed = 3f;
        public Temper temper = Temper.Peaceful;
        public CombatStyle style = CombatStyle.Flee;
        public Routine routine = Routine.Wander;
        public bool armor;                 // angeschweißte Panzerplatten (Gegner)
        public bool feral;                 // Glitch-Material, aggressive Silhouette
        public float damage = 6f, weaponRange = 80f, spread = 2.4f, burstPause = 1.6f;
        public int burst = 3;
        public bool grenades;
        public float viewRange = 46f;
        public float preferredRange = 22f;
        public int seed = 1;
        public bool weakPoints;
        public float eyeDamage;            // flackerndes Auge
        public float homeRadius = 14f;
    }

    public static class RobotAssembler
    {
        public class Built
        {
            public GameObject root;
            public Transform body, head, toolPivot;
            public Robot robot;
            public RobotMotor motor;
            public RobotBrain brain;
            public RobotDamage damage;
            public float rideHeight, torsoHeight, torsoWidth, torsoLength;
        }

        public static Built Assemble(RobotSpec s)
        {
            var b = new Built();
            string R = s.name.Replace(' ', '_');
            var paint = new Paint(s.feral ? "RoboFeind" : s.main, s.second, s.accent, s.frame);
            var rng = new Rng(s.seed * 7919 + s.name.GetHashCode());
            float k = s.scale;

            // ---------------- Maße
            float tw, th, tl;
            switch (s.torso)
            {
                case TorsoKind.Barrel: tw = 0.42f; th = 0.6f; tl = 0.42f; break;
                case TorsoKind.Wedge: tw = 0.5f; th = 0.42f; tl = 0.62f; break;
                case TorsoKind.Pod: tw = 0.46f; th = 0.46f; tl = 0.56f; break;
                case TorsoKind.Slab: tw = 0.7f; th = 0.24f; tl = 1.0f; break;
                case TorsoKind.Disc: tw = 0.62f; th = 0.18f; tl = 0.62f; break;
                default: tw = 0.46f; th = 0.44f; tl = 0.54f; break;
            }
            tw *= k; th *= k; tl *= k;
            float upper = 0f, lower = 0f, ride;
            switch (s.legs)
            {
                case LegKind.Biped: case LegKind.BipedReverse: upper = 0.46f * k; lower = 0.48f * k; ride = (upper + lower) * 0.9f + th * 0.5f; break;
                case LegKind.Quad: upper = 0.42f * k; lower = 0.5f * k; ride = lower * 0.92f + th * 0.5f; break;
                case LegKind.Hexa: upper = 0.26f * k; lower = 0.3f * k; ride = lower * 0.8f + th * 0.5f; break;
                case LegKind.Tracks: ride = 0.2f * k + th * 0.5f; break;
                case LegKind.Hover: ride = 0f; break;
                case LegKind.None: ride = th * 0.5f; break;
                default: ride = 0.2f * k + th * 0.5f; break;
            }
            b.rideHeight = ride; b.torsoHeight = th; b.torsoWidth = tw; b.torsoLength = tl;

            var root = new GameObject(s.name);
            b.root = root;
            float eyeH = ride + th * 0.5f + 0.2f * k;
            var robot = RobotKit.Core(root, s.designation ?? s.name.ToUpperInvariant(), s.cls, s.health, eyeH);
            b.robot = robot;
            var body = Forge.Child(root.transform, "Koerper", new Vector3(0, ride, 0));
            b.body = body.transform;

            // ---------------- Rumpf
            var mb = New(rng.Value);
            mb.Wear(s.feral ? 0.3f : 0.2f);
            var decals = new MeshBuilder();
            RobotBodies.Torso(mb, decals, s, tw, th, tl, k, ref rng);
            bool cargo = s.tool == ToolKind.Crate || s.tool == ToolKind.Basket;
            float cargoLen = s.tool == ToolKind.Crate ? tl * 0.6f : tw * 0.76f;
            Vector3 mount = cargo
                ? new Vector3(0, th * 0.5f + 0.02f * k, s.head != HeadKind.None ? Mathf.Min(-tl * 0.1f, tl * 0.22f - 0.13f * k - cargoLen * 0.5f) : -tl * 0.1f)
                : new Vector3(tw * 0.5f + 0.03f * k, th * 0.2f, tl * 0.1f);
            if (s.tool != ToolKind.None)
            {
                if (cargo)
                {
                    // Tragrahmen unter der Fracht
                    mb.Sub(Frame);
                    mb.Box(new Vector3(0, mount.y - 0.012f * k, mount.z), new Vector3(tw * 0.7f, 0.024f * k, cargoLen * 0.9f), 0.006f * k);
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                            mb.Tube(new List<Vector3> { new Vector3(sx * tw * 0.3f, mount.y - 0.02f * k, mount.z + sz * cargoLen * 0.4f), new Vector3(sx * tw * 0.26f, th * 0.3f, Mathf.Clamp(mount.z + sz * cargoLen * 0.4f, -tl * 0.42f, tl * 0.42f) * 0.8f) }, 0.012f * k, 6, null, false);
                }
                else
                {
                    // Schulterkonsole für den Werkzeugarm
                    mb.Sub(Frame);
                    mb.Box(new Vector3(mount.x * 0.84f, mount.y, mount.z), new Vector3(mount.x * 0.36f, 0.09f * k, 0.11f * k), 0.014f * k);
                    for (int i = -1; i <= 1; i += 2) Bolt(mb, new Vector3(mount.x * 0.84f, mount.y + 0.046f * k, mount.z + i * 0.03f * k), Vector3.up, 0.006f * k);
                }
            }
            Attach(body.transform, "Rumpf", mb, paint, R);
            if (decals.VertexCount > 0) AttachSimple(body.transform, "Schrift", decals, Forge.LoadMat("RoboSchrift"), R);

            // ---------------- Panzerplatten (Gegner): angeschweißter Schrott, schießbar
            if (s.armor)
            {
                b.damage = root.AddComponent<RobotDamage>();
                var platePaint = new Paint("RoboRost", "RoboDunkel", "RoboFeind");
                // Schulterschilde stehen oben nach außen, das Bugblech liegt schräg vor der Brust, das Dachblech über dem Heck
                Vector3[] pos = { new Vector3(-tw * 0.62f, th * 0.2f, -tl * 0.04f), new Vector3(tw * 0.62f, th * 0.16f, -tl * 0.08f), new Vector3(0, -th * 0.06f, tl * 0.6f), new Vector3(0, th * 0.62f, -tl * 0.2f) };
                Vector3[] size = { new Vector3(0.05f * k, th * 0.64f, tl * 0.68f), new Vector3(0.05f * k, th * 0.56f, tl * 0.6f), new Vector3(tw * 0.62f, th * 0.44f, 0.05f * k), new Vector3(tw * 0.7f, 0.05f * k, tl * 0.5f) };
                Vector3[] tilt = { new Vector3(0, 0, 11f), new Vector3(0, 0, -9f), new Vector3(-13f, 0, 0), new Vector3(-7f, 0, 0) };
                for (int i = 0; i < pos.Length; i++)
                {
                    var pm = New(rng.Value);
                    pm.Wear(0.3f);
                    pm.Grime(0.7f);
                    RobotTools.ScrapPlate(pm, size[i], pos[i], k, ref rng);
                    var rot = Quaternion.Euler(tilt[i] + new Vector3(rng.Range(-4f, 4f), rng.Range(-4f, 4f), rng.Range(-4f, 4f)));
                    var plate = Attach(body.transform, "Platte " + i, pm, platePaint, R, pos[i], rot);
                    var col = plate.AddComponent<BoxCollider>();
                    col.size = size[i] + Vector3.one * 0.03f;
                    b.damage.plates.Add(new RobotDamage.Plate { transform = plate.transform, collider = col, health = s.health * 0.32f });
                }
            }

            // ---------------- Kopf und Auge
            Transform headT = body.transform;
            var eyeRenderers = new List<Renderer>();
            Transform eyePoint = null, irisT = null;
            Vector3 headPos = new Vector3(0, th * 0.5f + 0.1f * k, tl * 0.22f);
            if (s.head != HeadKind.None)
            {
                var headGo = Forge.Child(body.transform, "Kopf", headPos);
                headT = headGo.transform;
                var hm = New(rng.Value);
                hm.Wear(0.2f);
                float hs = 0.2f * k;
                var headDecals = new MeshBuilder();
                RobotBodies.Head(hm, headDecals, s, hs, k, ref rng);
                Attach(headT, "Schale", hm, paint, R);
                if (headDecals.VertexCount > 0) AttachSimple(headT, "Schrift", headDecals, Forge.LoadMat("RoboSchrift"), R);
                // Auge
                var em = new MeshBuilder();
                GameObject eyeGo;
                if (s.head == HeadKind.Visor)
                {
                    em.Box(Vector3.zero, new Vector3(hs * 0.82f, hs * 0.11f, 0.008f * k));
                    eyeGo = AttachSimple(headT, "Auge", em, Forge.LoadMat("AugeGruen"), R, new Vector3(0, hs * 0.28f, hs * 0.545f));
                }
                else if (s.head == HeadKind.Dome)
                {
                    // Leuchtring am Fuß der Glaskuppel
                    em.Cylinder(new Vector3(0, -hs * 0.03f, 0), hs * 0.6f, hs * 0.585f, hs * 0.06f, 18, false, false);
                    eyeGo = AttachSimple(headT, "Auge", em, Forge.LoadMat("AugeGruen"), R, new Vector3(0, hs * 0.25f, 0));
                    var dm = new MeshBuilder();
                    dm.Sphere(new Vector3(0, hs * 0.24f, 0), new Vector3(hs * 0.56f, hs * 0.5f, hs * 0.56f), 20, 12);
                    AttachSimple(headT, "Kuppel", dm, Forge.LoadMat("RoboKuppel"), R);
                }
                else if (s.head == HeadKind.Cluster)
                {
                    for (int i = -1; i <= 1; i++) { em.Push(); em.Translate(i * hs * 0.28f, (i == 0 ? hs * 0.1f : 0f), 0); Disc(em, hs * 0.085f, 12); em.Pop(); }
                    eyeGo = AttachSimple(headT, "Auge", em, Forge.LoadMat("AugeGruen"), R, new Vector3(0, hs * 0.2f, hs * 0.585f));
                }
                else
                {
                    Disc(em, hs * 0.25f, 16);
                    eyeGo = AttachSimple(headT, "Auge", em, Forge.LoadMat("AugeGruen"), R, new Vector3(0, hs * 0.2f, hs * 0.83f));
                    var im = new MeshBuilder();
                    im.color = new Color(0.2f, 0.6f, 0.4f, 0f);
                    Ring(im, hs * 0.12f, hs * 0.28f, 14);
                    for (int i = 0; i < 6; i++)
                    {
                        im.Push(); im.Rotate(0, 0, i * 60f);
                        im.Box(new Vector3(hs * 0.19f, 0, 0.001f), new Vector3(hs * 0.14f, hs * 0.012f, 0.002f));
                        im.Pop();
                    }
                    var iris = AttachSimple(headT, "Iris", im, Forge.LoadMat("RoboDunkel"), R, new Vector3(0, hs * 0.2f, hs * 0.845f));
                    irisT = iris.transform;
                }
                eyeRenderers.Add(eyeGo.GetComponent<Renderer>());
                eyePoint = eyeGo.transform;
                var am = New(rng.Value);
                Antenna(am, Vector3.zero, 0.22f * k, rng.Range(-0.04f, 0.04f) * k);
                var ant = Attach(headT, "Antenne", am, paint, R, new Vector3(-hs * 0.3f, hs * 0.55f, -hs * 0.2f));
                ant.AddComponent<RobotWhip>();
                robot.antenna = Forge.Child(ant.transform, "Spitze", new Vector3(0, 0.22f * k, 0)).transform;
                var hc = headGo.AddComponent<SphereCollider>();
                hc.radius = hs * 0.6f; hc.center = new Vector3(0, hs * 0.25f, 0);
            }
            else
            {
                // Auge sitzt im Rumpf, in einer Objektivfassung
                var fm = New(rng.Value);
                LensBarrel(fm, new Vector3(0, th * 0.12f, tl * 0.5f - 0.05f * k), 0.082f * k, 0.085f * k);
                Attach(body.transform, "Augenfassung", fm, paint, R);
                var em = new MeshBuilder();
                Disc(em, 0.07f * k, 14);
                var eyeGo = AttachSimple(body.transform, "Auge", em, Forge.LoadMat("AugeGruen"), R, new Vector3(0, th * 0.12f, tl * 0.5f + 0.02f * k));
                eyeRenderers.Add(eyeGo.GetComponent<Renderer>());
                eyePoint = eyeGo.transform;
                var am = New(rng.Value);
                Antenna(am, Vector3.zero, 0.26f * k, 0.03f * k);
                var ant = Attach(body.transform, "Antenne", am, paint, R, new Vector3(tw * 0.25f, th * 0.5f, -tl * 0.3f));
                ant.AddComponent<RobotWhip>();
                robot.antenna = Forge.Child(ant.transform, "Spitze", new Vector3(0, 0.26f * k, 0)).transform;
            }
            b.head = headT;
            robot.head = s.head != HeadKind.None ? headT : null;
            robot.eyePoint = eyePoint;
            robot.eyeRenderers = eyeRenderers.ToArray();
            robot.eyeLight = EyeLight(eyePoint, new Vector3(0, 0, 0.1f * k), 1.8f * Mathf.Max(1f, k), 0.2f);

            // ---------------- Fortbewegung
            var motor = root.AddComponent<RobotMotor>();
            b.motor = motor;
            motor.body = body.transform;
            motor.rideHeight = ride;
            motor.maxSpeed = s.speed;
            motor.acceleration = s.speed * 1.6f;
            motor.bodyRadius = Mathf.Max(tw, tl) * 0.6f;
            motor.avoidDistance = 2f + k;
            var legList = new List<RobotMotor.Leg>();
            var wheelList = new List<Transform>();
            var pistons = new List<RobotPistons.Link>();
            switch (s.legs)
            {
                case LegKind.Wheels:
                {
                    motor.mode = Locomotion.Wheels; motor.turnSpeed = 150f; motor.lean = 0.5f; motor.bobAmplitude = 0.008f * k;
                    float wr = 0.13f * k;
                    motor.wheelRadius = wr;
                    float axY = -(ride - wr), wx = tw * 0.5f + 0.06f * k;
                    GameObject first = null;
                    for (int i = 0; i < 4; i++)
                    {
                        float sx = i % 2 == 0 ? -1f : 1f, sz = i < 2 ? 1f : -1f;
                        Vector3 wp = new Vector3(sx * wx, axY, sz * tl * 0.34f);
                        GameObject w;
                        if (first == null)
                        {
                            var wm = New(rng.Value);
                            Wheel(wm, wr, 0.09f * k);
                            w = first = Attach(body.transform, "Rad " + i, wm, paint, R, wp);
                        }
                        else w = AttachCopy(body.transform, "Rad " + i, first, wp);
                        wheelList.Add(w.transform);
                    }
                    // Fahrwerk: Achsen, Längslenker, Federbeine, Kotflügel
                    var ax = New(rng.Value);
                    ax.Sub(Frame);
                    ax.Box(new Vector3(0, axY * 0.5f - th * 0.12f, 0), new Vector3(tw * 0.5f, Mathf.Abs(axY) - th * 0.3f + 0.04f * k, tl * 0.62f), 0.02f * k);
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        ax.Sub(Metal);
                        ax.Push(); ax.Translate(0, axY, sz * tl * 0.34f); ax.Rotate(0, 0, 90f); ax.Cylinder(new Vector3(0, -wx, 0), 0.022f * k, 0.022f * k, wx * 2f, 8); ax.Pop();
                        for (int sx = -1; sx <= 1; sx += 2)
                        {
                            Vector3 hub = new Vector3(sx * (wx - 0.07f * k), axY, sz * tl * 0.34f);
                            Vector3 top = new Vector3(sx * tw * 0.4f, -th * 0.34f, sz * tl * 0.3f);
                            ax.Sub(Frame);
                            ax.Tube(new List<Vector3> { hub, new Vector3(sx * tw * 0.36f, axY + 0.02f * k, sz * tl * 0.12f) }, 0.016f * k, 6, null, true);
                            Piston(ax, top, hub + Vector3.up * 0.01f * k, 0.014f * k, 0.4f);
                            ax.Sub(Chrome);
                            Spring(ax, Vector3.Lerp(top, hub, 0.1f), Vector3.Lerp(top, hub, 0.62f), 0.024f * k, 0.004f * k, 5);
                            // Kotflügel
                            ax.Sub(Main);
                            var arc = new List<Vector3>();
                            for (int a = 0; a <= 6; a++)
                            {
                                float ang = Mathf.Lerp(20f, 160f, a / 6f) * Mathf.Deg2Rad;
                                arc.Add(new Vector3(sx * wx, axY + Mathf.Sin(ang) * (wr + 0.022f * k), sz * tl * 0.34f + Mathf.Cos(ang) * (wr + 0.022f * k)));
                            }
                            for (int a = 0; a < 6; a++)
                            {
                                Vector3 m = (arc[a] + arc[a + 1]) * 0.5f, d = arc[a + 1] - arc[a];
                                ax.Push(); ax.Translate(m); ax.Rotate(Quaternion.LookRotation(d.normalized, Vector3.right));
                                ax.Box(Vector3.zero, new Vector3(0.006f * k, 0.1f * k, d.magnitude * 1.04f), 0.002f * k);
                                ax.Pop();
                            }
                            ax.Sub(Frame);
                            ax.Box(new Vector3(sx * (wx - 0.055f * k), axY + wr + 0.016f * k, sz * tl * 0.34f), new Vector3(0.03f * k, 0.014f * k, 0.03f * k));
                        }
                    }
                    Attach(body.transform, "Fahrwerk", ax, paint, R);
                    motor.loopSound = "Unit7 Rollen";
                    break;
                }
                case LegKind.Tracks:
                {
                    motor.mode = Locomotion.Wheels; motor.turnSpeed = 90f; motor.lean = 0.2f; motor.bobAmplitude = 0.01f * k;
                    float trH = 0.28f * k, trL = tl * 1.18f, trW = 0.13f * k, trX = tw * 0.5f + 0.07f * k, trY = -(ride - trH * 0.5f);
                    float rr = trH * 0.5f - 0.02f * k;
                    motor.wheelRadius = rr;
                    var tm = New(rng.Value);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        tm.Push(); tm.Translate(i * trX, trY, 0);
                        Track(tm, trL, trH, trW, k);
                        tm.Pop();
                        // Seitenschild mit Schrauben, Schmutzfänger
                        tm.Sub(Main);
                        tm.Box(new Vector3(i * (trX + trW * 0.5f + 0.006f * k), trY + trH * 0.2f, 0), new Vector3(0.012f * k, trH * 0.44f, trL * 0.56f), 0.004f * k);
                        tm.Box(new Vector3(i * trX, trY + trH * 0.5f + 0.02f * k, 0), new Vector3(trW * 1.16f, 0.012f * k, trL * 0.74f), 0.004f * k);
                        for (int bq = -2; bq <= 2; bq++) Bolt(tm, new Vector3(i * (trX + trW * 0.5f + 0.012f * k), trY + trH * 0.34f, bq * trL * 0.12f), Vector3.right * i, 0.006f * k);
                        tm.Sub(Rubber);
                        tm.Box(new Vector3(i * trX, trY + trH * 0.32f, -trL * 0.4f), new Vector3(trW * 1.1f, trH * 0.4f, 0.006f * k));
                    }
                    // Wanne zwischen den Ketten
                    tm.Sub(Frame);
                    tm.Box(new Vector3(0, trY + trH * 0.3f, 0), new Vector3(tw * 0.8f, Mathf.Max(ride - th * 0.5f - trH * 0.2f, 0.06f * k), tl * 0.78f), 0.03f * k);
                    for (int i = -1; i <= 1; i += 2)
                        for (int a = -1; a <= 1; a++)
                            tm.Box(new Vector3(i * tw * 0.42f, trY, a * (trL - trH) * 0.5f), new Vector3(0.1f * k, 0.03f * k, 0.03f * k));
                    Attach(body.transform, "Ketten", tm, paint, R);
                    // Laufrollen drehen mit
                    GameObject sprocket = null, roller = null;
                    for (int i = -1; i <= 1; i += 2)
                        for (int a = -1; a <= 1; a++)
                        {
                            Vector3 wp = new Vector3(i * trX, trY, a * (trL - trH) * 0.5f);
                            GameObject w;
                            if (a != 0)
                            {
                                if (sprocket == null) { var wm = New(rng.Value); RoadWheel(wm, rr, trW * 0.7f, true); w = sprocket = Attach(body.transform, "Triebrad", wm, paint, R, wp); }
                                else w = AttachCopy(body.transform, "Triebrad", sprocket, wp);
                            }
                            else
                            {
                                if (roller == null) { var wm = New(rng.Value); RoadWheel(wm, rr * 0.86f, trW * 0.7f, false); w = roller = Attach(body.transform, "Laufrolle", wm, paint, R, wp + Vector3.down * rr * 0.1f); }
                                else w = AttachCopy(body.transform, "Laufrolle", roller, wp + Vector3.down * rr * 0.1f);
                            }
                            wheelList.Add(w.transform);
                        }
                    motor.loopSound = "Unit7 Rollen";
                    break;
                }
                case LegKind.Hover:
                {
                    motor.mode = Locomotion.Hover; motor.turnSpeed = 220f; motor.hoverHeight = 2.2f * Mathf.Max(1f, k * 0.8f); motor.bobAmplitude = 0.12f; motor.bobSpeed = 1.7f;
                    motor.alignToGround = false; motor.lean = 1f;
                    float dr = 0.105f * k, reach = Mathf.Max(tw, tl) * 0.5f + dr * 1.25f;
                    var tm = New(rng.Value);
                    var gm = new MeshBuilder();
                    GameObject rotor = null;
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (i + 0.5f) * Mathf.PI / 2f;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        Vector3 p = d * reach;
                        // Ausleger: zwei Rohre, Verstrebung, Kabel
                        tm.Sub(Frame);
                        tm.Tube(new List<Vector3> { d * tw * 0.28f + Vector3.up * 0.02f * k, p - d * dr * 1.1f + Vector3.up * 0.01f * k }, 0.018f * k, 6, null, true);
                        tm.Tube(new List<Vector3> { d * tw * 0.28f - Vector3.up * 0.05f * k, p - d * dr * 1.1f - Vector3.up * 0.02f * k }, 0.011f * k, 6, null, true);
                        Hose(tm, d * tw * 0.3f + Vector3.up * 0.045f * k, p - d * dr * 1.0f + Vector3.up * 0.03f * k, Vector3.up * 0.015f * k, 0.006f * k);
                        tm.Push(); tm.Translate(p);
                        Duct(tm, dr, dr * 0.9f, i % 2 == 0 ? Second : Main);
                        tm.Pop();
                        gm.Disc(p + Vector3.down * dr * 0.4f, dr * 0.86f, 12, false);
                        Vector3 rp = p + Vector3.up * dr * 0.05f;
                        GameObject rg;
                        if (rotor == null) { var rm = New(rng.Value); Rotor(rm, dr * 0.86f, 5); rg = rotor = Attach(body.transform, "Rotor " + i, rm, paint, R, rp); }
                        else rg = AttachCopy(body.transform, "Rotor " + i, rotor, rp);
                        var spin = rg.AddComponent<Y2555.World.Spinner>();
                        spin.degreesPerSecond = (i % 2 == 0 ? 1f : -1f) * 1500f;
                    }
                    Attach(body.transform, "Triebwerke", tm, paint, R);
                    AttachSimple(body.transform, "Glut", gm, Forge.LoadMat("Triebwerk"), R);
                    motor.loopSound = k > 1.3f ? "Schweben" : "Schweben hoch";
                    break;
                }
                case LegKind.None:
                    motor.mode = Locomotion.Static;
                    break;
                default:
                {
                    // Beine mit IK
                    bool biped = s.legs == LegKind.Biped || s.legs == LegKind.BipedReverse;
                    int count = biped ? 2 : (s.legs == LegKind.Hexa ? 6 : 4);
                    motor.mode = Locomotion.Legs; motor.turnSpeed = biped ? 170f : 120f; motor.lean = 0.3f;
                    motor.bobAmplitude = 0.035f * k; motor.bobSpeed = 2.2f;
                    motor.stepLength = (biped ? 0.55f : 0.5f) * k; motor.stepHeight = 0.2f * k; motor.stepTime = biped ? 0.26f : 0.22f;
                    motor.stepSound = k > 1.6f ? "Einrasten schwer" : (k > 1.0f ? "Schritt Metall" : null);
                    // Lastträger und Kampfmaschinen stehen auf kräftigeren Beinen
                    float bulk = s.cls == RobotClass.Crusher ? 1.7f : s.cls == RobotClass.Carrier ? 1.28f : (s.armor || s.cls == RobotClass.Guard ? 1.2f : 1f);
                    float lw = (biped ? 0.11f : 0.09f) * k * bulk;
                    // Hüftträger am Rumpf
                    var pm2 = New(rng.Value);
                    pm2.Sub(Frame);
                    if (biped)
                    {
                        pm2.Box(new Vector3(0, -th * 0.46f, 0), new Vector3(tw * 0.74f, th * 0.2f, tl * 0.36f), 0.02f * k);
                        pm2.Sub(Second);
                        pm2.Box(new Vector3(0, -th * 0.5f, tl * 0.16f), new Vector3(tw * 0.4f, th * 0.16f, 0.05f * k), 0.012f * k);
                    }
                    GameObject thighGo = null, shinGo = null, footGo = null, barrelGo = null, rodGo = null;
                    float ua = upper * 0.42f, la = lower * 0.24f, dMax = (upper - ua) + la, pr = lw * 0.13f;
                    for (int i = 0; i < count; i++)
                    {
                        float sx = i % 2 == 0 ? -1f : 1f;
                        float rowT = count <= 2 ? 0f : (count == 4 ? (i < 2 ? 1f : -1f) : 1f - (i / 2));
                        Vector3 hipPos = biped ? new Vector3(sx * tw * 0.36f, -th * 0.42f, 0) : new Vector3(sx * (tw * 0.5f + lw * 0.3f), -th * 0.1f, rowT * tl * 0.38f);
                        var hip = Forge.Child(body.transform, "Huefte " + i, hipPos);
                        if (!biped)
                        {
                            // Schulterbock je Bein
                            pm2.Sub(Frame);
                            pm2.Box(new Vector3(sx * tw * 0.46f, -th * 0.1f, rowT * tl * 0.38f), new Vector3(tw * 0.16f, lw * 1.5f, lw * 1.7f), 0.012f * k);
                            pm2.Sub(Second);
                            pm2.Box(new Vector3(sx * tw * 0.47f, -th * 0.1f + lw * 0.8f, rowT * tl * 0.38f), new Vector3(tw * 0.2f, lw * 0.3f, lw * 1.9f), 0.008f * k);
                        }
                        GameObject up, lo, foot;
                        if (thighGo == null)
                        {
                            var um = New(rng.Value);
                            Thigh(um, upper, lw, Main, Second);
                            up = thighGo = Attach(root.transform, "Oberschenkel " + i, um, paint, R);
                            var lm = New(rng.Value);
                            Shin(lm, lower, lw * 0.86f, Second, Main);
                            lo = shinGo = Attach(root.transform, "Unterschenkel " + i, lm, paint, R);
                            var fm = New(rng.Value);
                            if (biped) FootBiped(fm, lw, k, Main, Second);
                            else if (s.legs == LegKind.Hexa) FootSpike(fm, k);
                            else FootPad(fm, k, Main);
                            foot = footGo = Attach(root.transform, "Fuss " + i, fm, paint, R);
                            var bm = New(rng.Value);
                            PistonBarrel(bm, dMax * 0.575f, pr);
                            barrelGo = Attach(up.transform, "Zylinder", bm, paint, R, new Vector3(-lw * 0.62f, 0, ua));
                            var rm = New(rng.Value);
                            PistonRod(rm, dMax * 0.5f, pr);
                            rodGo = Attach(lo.transform, "Kolben", rm, paint, R, new Vector3(-lw * 0.5f, 0, la));
                            pistons.Add(new RobotPistons.Link { barrel = barrelGo.transform, rod = rodGo.transform });
                        }
                        else
                        {
                            up = AttachCopy(root.transform, "Oberschenkel " + i, thighGo);
                            lo = AttachCopy(root.transform, "Unterschenkel " + i, shinGo);
                            foot = AttachCopy(root.transform, "Fuss " + i, footGo);
                            var bg = AttachCopy(up.transform, "Zylinder", barrelGo, new Vector3(-lw * 0.62f, 0, ua));
                            var rg = AttachCopy(lo.transform, "Kolben", rodGo, new Vector3(-lw * 0.5f, 0, la));
                            pistons.Add(new RobotPistons.Link { barrel = bg.transform, rod = rg.transform });
                        }
                        Vector3 rest, pole;
                        if (biped)
                        {
                            rest = new Vector3(sx * tw * 0.4f, 0, 0.02f);
                            pole = s.legs == LegKind.BipedReverse ? new Vector3(0, 0.1f, -1f) : new Vector3(0, 0.1f, 1f);
                        }
                        else
                        {
                            float spread = (s.legs == LegKind.Hexa ? 0.42f : 0.36f) * k;
                            rest = new Vector3(sx * (tw * 0.5f + spread), 0, rowT * (tl * 0.38f + 0.12f * k));
                            pole = new Vector3(sx * 0.4f, 1f, rowT * 0.2f);
                        }
                        int gait = biped ? i : (count == 4 ? ((i == 0 || i == 3) ? 0 : 1) : ((i % 2 == 0) == ((i / 2) % 2 == 0) ? 0 : 1));
                        legList.Add(new RobotMotor.Leg { hip = hip.transform, upper = up.transform, lower = lo.transform, foot = foot.transform, upperLength = upper, lowerLength = lower, footHeight = 0.07f * k, restOffset = rest, pole = pole, gaitGroup = gait });
                    }
                    Attach(body.transform, "Hueften", pm2, paint, R);
                    break;
                }
            }
            motor.legs = legList.ToArray();
            motor.wheels = wheelList.ToArray();
            if (pistons.Count > 0) root.AddComponent<RobotPistons>().links = pistons.ToArray();

            // ---------------- Werkzeug / Waffe
            Transform toolT = null;
            RobotWeapon weapon = null;
            if (s.tool != ToolKind.None)
            {
                var pivot = Forge.Child(body.transform, "Werkzeug", mount);
                toolT = pivot.transform;
                var tm = New(rng.Value);
                tm.Wear(0.22f);
                var toolDecals = new MeshBuilder();
                RobotTools.Build(tm, toolDecals, s, tw, tl, k, ref rng);
                Attach(toolT, "Geraet", tm, paint, R);
                if (toolDecals.VertexCount > 0) AttachSimple(toolT, "Schrift", toolDecals, Forge.LoadMat("RoboSchrift"), R);
                if (s.tool == ToolKind.Gun || s.tool == ToolKind.TwinGun || s.tool == ToolKind.Cannon)
                {
                    weapon = pivot.AddComponent<RobotWeapon>();
                    float gl = RobotTools.GunLength(s) * k;
                    var muzzles = new List<Transform>();
                    int barrels = s.tool == ToolKind.TwinGun ? 2 : 1;
                    for (int i = 0; i < barrels; i++)
                    {
                        float ox = barrels == 2 ? (i == 0 ? -0.035f : 0.035f) * k : 0f;
                        muzzles.Add(Forge.Child(toolT, "Muendung " + i, new Vector3(ox, 0, gl * 1.02f)).transform);
                    }
                    weapon.muzzles = muzzles.ToArray();
                    weapon.aimPivot = toolT;
                    weapon.damage = s.damage; weapon.range = s.weaponRange; weapon.spread = s.spread; weapon.burst = s.burst; weapon.burstPause = s.burstPause;
                    weapon.explosive = s.tool == ToolKind.Cannon;
                    weapon.shotSound = s.tool == ToolKind.Cannon ? "Geschuetz Schuss" : "Feind Schuss";
                    if (s.tool == ToolKind.Cannon) { weapon.shotInterval = 0.5f; weapon.explosionRadius = 4.5f; }
                    // zweiter Waffenarm links bei schweren Einheiten: ein Schild
                    if (s.tool == ToolKind.TwinGun && k > 1.2f)
                    {
                        var left = Forge.Child(body.transform, "Werkzeug links", new Vector3(-mount.x, mount.y, mount.z));
                        var lm2 = New(rng.Value);
                        RobotTools.Shield(lm2, k);
                        Attach(left.transform, "Schild", lm2, paint, R);
                    }
                }
            }
            b.toolPivot = toolT;

            // ---------------- Schwachstellen (leuchtende Kühlkerne am Rücken)
            if (s.weakPoints)
            {
                if (b.damage == null) b.damage = root.AddComponent<RobotDamage>();
                var cols = new List<Collider>();
                var gm = new MeshBuilder();
                var cage = New(rng.Value);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 p = new Vector3(i * tw * 0.26f, th * 0.18f, -tl * 0.52f);
                    gm.Sphere(p, Vector3.one * 0.11f * k, 12, 8);
                    var c = Forge.Child(body.transform, "Kern " + i, p).AddComponent<SphereCollider>();
                    c.radius = 0.14f * k;
                    cols.Add(c);
                    // Fassung: Flansch, Schutzbügel, Kühlleitung
                    cage.Sub(Frame);
                    cage.Push(); cage.Translate(p + Vector3.forward * 0.06f * k); cage.Rotate(90f, 0, 0); cage.Cylinder(Vector3.zero, 0.13f * k, 0.12f * k, 0.05f * k, 14); cage.Pop();
                    Torus(cage, p, Vector3.up, 0.118f * k, 0.008f * k, 14);
                    Torus(cage, p, Vector3.right, 0.118f * k, 0.008f * k, 14);
                    Hose(cage, p + new Vector3(0, 0.1f * k, 0.05f * k), new Vector3(0, th * 0.46f, -tl * 0.3f), Vector3.up * 0.04f * k, 0.012f * k, Copper);
                }
                Attach(body.transform, "Kernfassung", cage, paint, R);
                var g = AttachSimple(body.transform, "Kerne", gm, Forge.LoadMat("Glut"), R);
                b.damage.weakPoints = cols.ToArray();
                b.damage.weakGlow = new[] { g.GetComponent<Renderer>() };
            }

            // ---------------- Hülle, Sinne, Gehirn
            var box = root.AddComponent<BoxCollider>();
            float bodyTop = ride + th * 0.5f;
            float bottom = s.legs == LegKind.Hover ? ride - th * 0.5f : Mathf.Min(ride - th * 0.5f, 0.15f);
            box.center = new Vector3(0, (bodyTop + bottom) * 0.5f, 0);
            box.size = new Vector3(tw * 1.05f, Mathf.Max(bodyTop - bottom, 0.2f), tl * 1.05f);

            var senses = root.AddComponent<RobotSenses>();
            senses.viewRange = s.viewRange;
            if (s.head != HeadKind.None)
            {
                var rh = root.AddComponent<RobotHead>();
                rh.head = headT; rh.iris = irisT; rh.eye = eyeRenderers[0];
                rh.damage = s.eyeDamage; rh.baseIntensity = s.feral ? 6f : 3.2f; rh.yawLimit = 100f; rh.pitchLimit = 45f;
            }
            var brain = root.AddComponent<RobotBrain>();
            b.brain = brain;
            brain.temper = s.temper; brain.style = s.style; brain.routine = s.routine;
            brain.tool = weapon == null && !cargo ? toolT : null;
            brain.useGrenades = s.grenades;
            brain.preferredRange = s.preferredRange;
            brain.homeRadius = s.homeRadius;
            if (b.damage == null && s.cls != RobotClass.Animal) { b.damage = root.AddComponent<RobotDamage>(); b.damage.explodeOnDeath = s.armor; }
            if (b.damage != null) b.damage.explosionScale = Mathf.Clamp(k, 0.6f, 2.2f);

            var marker = root.AddComponent<MapMarker>();
            marker.kind = MarkerKind.Enemy;
            marker.visible = false;
            root.AddComponent<RobotMapLink>();
            return b;
        }

        public static GameObject Save(Built b) => RobotKit.Finish(b.root, b.root.name);
    }
}
