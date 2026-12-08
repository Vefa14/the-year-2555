using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.Friends;
using Y2555.Robots;
using static Y2555.EditorTools.RobotKit;

namespace Y2555.EditorTools
{
    /// <summary>Baut die Roboter des Spiels aus dem Baukasten.</summary>
    public static class RobotForge
    {
        // ------------------------------------------------------------------ UNIT-7

        public static GameObject BuildUnit7()
        {
            const string R = "Unit7";
            var paint = new Paint("RoboOrange", "RoboWeiss", "RoboTeal");
            var rust = new Paint("RoboRost", "RoboWeiss", "RoboGelb");
            var root = new GameObject("UNIT-7");
            var robot = RobotKit.Core(root, "UNIT-7", RobotClass.Friend, 140f, 0.72f);
            robot.isFriend = true;
            robot.invulnerable = false;

            var body = Forge.Child(root.transform, "Koerper", new Vector3(0, 0.42f, 0));

            // Rumpf: aus mehreren Geräten zusammengeschraubt
            var mb = New(0.13f);
            mb.Push(); mb.Rotate(-5f, 0, 0);
            mb.Sub(Frame);
            mb.Box(new Vector3(0, 0, 0), new Vector3(0.26f, 0.19f, 0.52f), 0.03f);
            mb.Sub(Main);
            mb.Wear(0.3f);
            mb.Box(new Vector3(-0.145f, 0.01f, 0.03f), new Vector3(0.03f, 0.17f, 0.4f), 0.012f);          // linke Seitenplatte, orange
            mb.Box(new Vector3(0, 0.105f, 0.12f), new Vector3(0.22f, 0.03f, 0.24f), 0.012f);              // Deckel vorn
            mb.Sub(Second);
            mb.Box(new Vector3(0.145f, 0.03f, 0.1f), new Vector3(0.03f, 0.12f, 0.26f), 0.012f);           // rechte Platte, weiß, kürzer
            mb.Box(new Vector3(0.14f, -0.02f, -0.14f), new Vector3(0.03f, 0.1f, 0.14f), 0.012f);          // angeflickte Platte
            mb.Box(new Vector3(0, 0.105f, -0.14f), new Vector3(0.2f, 0.028f, 0.2f), 0.01f);               // Deckel hinten
            mb.Sub(Accent);
            mb.Box(new Vector3(0, 0.0f, 0.265f), new Vector3(0.2f, 0.12f, 0.02f), 0.01f);                 // Stirnblech
            mb.Box(new Vector3(-0.162f, 0.06f, 0.14f), new Vector3(0.004f, 0.03f, 0.12f));                // Zierstreifen
            // Tragegriff
            mb.Sub(Metal);
            mb.Tube(new List<Vector3> { new Vector3(-0.07f, 0.115f, -0.04f), new Vector3(-0.07f, 0.17f, -0.02f), new Vector3(0.07f, 0.17f, -0.02f), new Vector3(0.07f, 0.115f, -0.04f) }, 0.011f, 6, null, false);
            // Schrauben
            for (int i = 0; i < 4; i++)
            {
                Bolt(mb, new Vector3(-0.162f, 0.07f - (i / 2) * 0.12f, 0.19f - (i % 2) * 0.32f), Vector3.left);
                Bolt(mb, new Vector3(0.162f, 0.07f - (i / 2) * 0.07f, 0.2f - (i % 2) * 0.2f), Vector3.right);
            }
            // Kabelbündel an der offenen Flanke
            Cable(mb, new Vector3(0.14f, 0.03f, -0.04f), new Vector3(0.14f, 0.02f, -0.24f), 0.05f, 0.012f);
            Cable(mb, new Vector3(0.15f, 0.06f, -0.03f), new Vector3(0.13f, 0.08f, -0.25f), 0.03f, 0.008f, Accent);
            Cable(mb, new Vector3(-0.05f, 0.11f, 0.24f), new Vector3(0.0f, 0.2f, 0.27f), -0.03f, 0.009f);
            // Akkupack am Heck mit Warnstreifen
            mb.Pop();
            var battery = New(0.6f);
            battery.Sub(Main);
            battery.Box(new Vector3(0, 0.0f, -0.31f), new Vector3(0.2f, 0.14f, 0.1f), 0.015f);
            battery.Sub(Frame);
            for (int i = 0; i < 3; i++) battery.Box(new Vector3(-0.06f + i * 0.06f, 0f, -0.362f), new Vector3(0.022f, 0.145f, 0.006f));
            battery.Box(new Vector3(0, 0.08f, -0.31f), new Vector3(0.1f, 0.02f, 0.05f), 0.006f);
            Attach(body.transform, "Rumpf", mb, paint, R);
            Attach(body.transform, "Akku", battery, new Paint("RoboGelb", "RoboWeiss", "RoboTeal"), R);

            // Schweifantenne
            var tail = New(0.4f);
            Antenna(tail, Vector3.zero, 0.34f, -0.1f);
            var tailGo = Attach(body.transform, "Schweif", tail, paint, R, new Vector3(0.06f, 0.07f, -0.33f));
            var tailWhip = tailGo.AddComponent<RobotWhip>();
            tailWhip.gain = 3.4f; tailWhip.stiffness = 60f; tailWhip.damping = 5f;

            // Hals
            var neck = New(0.5f);
            neck.Sub(Frame);
            neck.Push(); neck.Translate(0, 0.1f, 0.2f);
            neck.Cylinder(Vector3.zero, 0.05f, 0.04f, 0.04f, 12);
            neck.Tube(new List<Vector3> { new Vector3(0, 0.03f, 0), new Vector3(0, 0.1f, 0.03f), new Vector3(0, 0.17f, 0.08f) }, 0.024f, 8, null, false);
            neck.Sub(Rubber);
            for (int i = 0; i < 4; i++) neck.Cylinder(new Vector3(0, 0.045f + i * 0.028f, i * 0.016f), 0.03f, 0.03f, 0.012f, 10);
            neck.Pop();
            Attach(body.transform, "Hals", neck, paint, R);

            // Kopf
            var head = Forge.Child(body.transform, "Kopf", new Vector3(0, 0.285f, 0.29f));
            var hm = New(0.77f);
            hm.Sub(Second);
            hm.Wear(0.25f);
            hm.Box(new Vector3(0, 0.02f, 0.03f), new Vector3(0.2f, 0.14f, 0.19f), 0.03f);
            hm.Sub(Main);
            hm.Box(new Vector3(0, 0.1f, 0.035f), new Vector3(0.17f, 0.022f, 0.2f), 0.008f);              // Schirmblech
            hm.Box(new Vector3(0, 0.094f, 0.15f), new Vector3(0.19f, 0.014f, 0.06f), 0.004f);
            hm.Sub(Frame);
            hm.Box(new Vector3(0, 0.0f, -0.07f), new Vector3(0.15f, 0.1f, 0.04f), 0.01f);
            hm.Box(new Vector3(0.075f, -0.02f, 0.115f), new Vector3(0.05f, 0.05f, 0.03f), 0.008f);        // toter Zweitsensor
            LensBarrel(hm, new Vector3(-0.025f, 0.02f, 0.11f), 0.058f, 0.085f);
            // geflickt: ein Blechstreifen quer über die Wange
            hm.Sub(Metal);
            hm.Push(); hm.Translate(0.101f, 0.03f, 0.02f); hm.Rotate(0, 0, 0);
            hm.Box(Vector3.zero, new Vector3(0.004f, 0.05f, 0.11f));
            hm.Pop();
            Bolt(hm, new Vector3(0.104f, 0.03f, 0.06f), Vector3.right, 0.006f);
            Bolt(hm, new Vector3(0.104f, 0.03f, -0.02f), Vector3.right, 0.006f);
            Attach(head.transform, "Schale", hm, paint, R);
            var ant = New(0.2f);
            Antenna(ant, Vector3.zero, 0.16f, 0.03f);
            var antGo = Attach(head.transform, "Antenne", ant, paint, R, new Vector3(0.06f, 0.09f, -0.05f));
            antGo.AddComponent<RobotWhip>();
            var antTip = Forge.Child(antGo.transform, "Spitze", new Vector3(0.03f, 0.16f, 0f));

            // Auge: leuchtende Scheibe, davor die Irisblende und der Sprung im Glas
            var eyeMb = new MeshBuilder();
            Disc(eyeMb, 0.05f);
            var eye = AttachSimple(head.transform, "Auge", eyeMb, Forge.LoadMat("AugeGruen"), R, new Vector3(-0.025f, 0.02f, 0.186f));
            var irisMb = new MeshBuilder();
            irisMb.color = new Color(0.2f, 0.6f, 0.4f, 0f);
            Ring(irisMb, 0.022f, 0.056f, 14);
            // Blendenlamellen
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                irisMb.Push(); irisMb.Rotate(0, 0, a * Mathf.Rad2Deg);
                irisMb.Box(new Vector3(0.036f, 0, 0.001f), new Vector3(0.03f, 0.004f, 0.002f));
                irisMb.Pop();
            }
            var iris = AttachSimple(head.transform, "Iris", irisMb, Forge.LoadMat("RoboDunkel"), R, new Vector3(-0.025f, 0.02f, 0.19f));
            var crack = new MeshBuilder();
            crack.color = new Color(0.4f, 0.5f, 0.6f, 0f);
            crack.Push(); crack.Rotate(0, 0, 38f);
            crack.Box(new Vector3(0.012f, 0.008f, 0), new Vector3(0.07f, 0.003f, 0.002f));
            crack.Pop();
            crack.Push(); crack.Rotate(0, 0, -64f);
            crack.Box(new Vector3(0.022f, 0.01f, 0), new Vector3(0.04f, 0.002f, 0.002f));
            crack.Pop();
            AttachSimple(head.transform, "Sprung", crack, Forge.LoadMat("RoboDunkel"), R, new Vector3(-0.02f, 0.025f, 0.193f));

            // Ohren
            var ears = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var earMb = New(0.3f + i * 0.4f);
                earMb.Sub(i == 0 ? Main : Accent);
                earMb.Box(new Vector3(0, 0.035f, 0), new Vector3(0.012f, 0.075f, 0.05f), 0.005f);
                earMb.Sub(Frame);
                earMb.Push(); earMb.Rotate(0, 0, 90f); earMb.Cylinder(new Vector3(0, -0.01f, 0), 0.012f, 0.012f, 0.02f, 8); earMb.Pop();
                var ear = Attach(head.transform, i == 0 ? "OhrLinks" : "OhrRechts", earMb, paint, R, new Vector3(s * 0.1f, 0.075f, -0.02f));
                ears[i] = ear.transform;
            }

            // Beine: vier Rollerblade-Läufe
            var legs = new List<RobotMotor.Leg>();
            var wheels = new List<Transform>();
            float upLen = 0.2f, lowLen = 0.22f, footH = 0.085f;
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float sx = i % 2 == 0 ? -1f : 1f;
                var hip = Forge.Child(body.transform, "Huefte " + i, new Vector3(sx * 0.17f, -0.03f, front ? 0.19f : -0.2f));
                var p = i == 3 ? rust : paint;           // ein Bein stammt sichtbar von einer anderen Maschine
                var um = New(0.2f + i * 0.17f);
                Limb(um, upLen, 0.05f, 0.06f, 0.036f, i == 1 ? Second : Main);
                var upper = Attach(root.transform, "Oberlauf " + i, um, p, R);
                var lm = New(0.3f + i * 0.11f);
                Limb(lm, lowLen, 0.04f, 0.05f, 0.03f, Second, i != 2);
                var lower = Attach(root.transform, "Unterlauf " + i, lm, p, R);
                // Rollenträger
                var fm = New(0.5f + i * 0.09f);
                fm.Sub(Frame);
                fm.Box(new Vector3(0, -0.02f, 0), new Vector3(0.03f, 0.03f, 0.21f), 0.008f);
                fm.Sub(Accent);
                fm.Box(new Vector3(0, 0.0f, 0.02f), new Vector3(0.044f, 0.022f, 0.09f), 0.008f);
                Joint(fm, Vector3.zero, 0.028f, 0.05f);
                var foot = Attach(root.transform, "Lauf " + i, fm, p, R);
                for (int w = 0; w < 3; w++)
                {
                    var wm = New(0.1f * w);
                    Wheel(wm, 0.04f, 0.026f);
                    var wheel = Attach(foot.transform, "Rolle " + w, wm, p, R, new Vector3(0, -0.045f, -0.075f + w * 0.075f));
                    wheels.Add(wheel.transform);
                }
                legs.Add(new RobotMotor.Leg
                {
                    hip = hip.transform, upper = upper.transform, lower = lower.transform, foot = foot.transform,
                    upperLength = upLen, lowerLength = lowLen, footHeight = footH,
                    restOffset = new Vector3(sx * 0.25f, 0f, front ? 0.27f : -0.26f),
                    pole = front ? new Vector3(sx * 0.35f, 0.2f, -1f) : new Vector3(sx * 0.35f, 0.2f, 1f),
                    gaitGroup = (i == 0 || i == 3) ? 0 : 1,
                });
            }

            var light = EyeLight(head.transform, new Vector3(-0.025f, 0.02f, 0.26f), 1.6f, 0.22f);
            robot.head = head.transform;
            robot.eyePoint = eye.transform;
            robot.antenna = antTip.transform;
            robot.eyeRenderers = new[] { eye.GetComponent<Renderer>() };
            robot.eyeLight = light;

            var motor = root.AddComponent<RobotMotor>();
            motor.mode = Locomotion.Wheels;
            motor.maxSpeed = 9.5f; motor.acceleration = 10f; motor.turnSpeed = 250f;
            motor.rideHeight = 0.42f; motor.bobAmplitude = 0.012f; motor.bobSpeed = 3f; motor.lean = 1.1f;
            motor.bodyRadius = 0.36f; motor.avoidDistance = 2.2f;
            motor.body = body.transform;
            motor.legs = legs.ToArray();
            motor.wheels = wheels.ToArray();
            motor.wheelRadius = 0.04f;
            motor.loopSound = "Unit7 Rollen";

            var rh = root.AddComponent<RobotHead>();
            rh.head = head.transform; rh.iris = iris.transform; rh.eye = eye.GetComponent<Renderer>();
            rh.damage = 0.75f; rh.baseIntensity = 2.4f; rh.yawLimit = 95f; rh.pitchLimit = 50f; rh.speed = 9f;

            var unit = root.AddComponent<Unit7>();
            unit.ears = ears;

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.45f, 0.02f);
            col.size = new Vector3(0.4f, 0.5f, 0.75f);
            var hc = head.AddComponent<SphereCollider>();
            hc.radius = 0.13f; hc.center = new Vector3(0, 0.02f, 0.04f);

            return Finish(root, "UNIT-7");
        }

        // ------------------------------------------------------------------ Modellliste

        static readonly string[][] WorkPaints =
        {
            new[] { "RoboWeiss", "RoboOrange", "RoboTeal" }, new[] { "RoboGelb", "RoboDunkel", "RoboWeiss" }, new[] { "RoboTeal", "RoboWeiss", "RoboOrange" },
            new[] { "RoboMoos", "RoboKupfer", "RoboGelb" }, new[] { "RoboOrange", "RoboRost", "RoboWeiss" }, new[] { "RoboStahl", "RoboGelb", "RoboOrange" },
        };

        static RobotSpec Worker(string name, string designation, RobotClass cls, TorsoKind torso, HeadKind head, LegKind legs, ToolKind tool, Routine routine, int paint, float scale, float speed, int seed)
        {
            var p = WorkPaints[paint % WorkPaints.Length];
            return new RobotSpec
            {
                name = name, designation = designation, cls = cls, torso = torso, head = head, legs = legs, tool = tool, routine = routine,
                main = p[0], second = p[1], accent = p[2], scale = scale, speed = speed * 1.3f, seed = seed, health = 45f * scale,
                temper = Temper.Peaceful, style = CombatStyle.Flee, eyeDamage = (seed % 3) * 0.2f, homeRadius = 16f,
            };
        }

        public static List<RobotSpec> Roster()
        {
            var list = new List<RobotSpec>
            {
                // Gärtner: schneiden seit Jahrhunderten Hecken
                Worker("Gaertner A", "HORTUS-3", RobotClass.Gardener, TorsoKind.Barrel, HeadKind.Dome, LegKind.Wheels, ToolKind.Shears, Routine.Gardener, 3, 1.9f, 2.2f, 1),
                Worker("Gaertner B", "HORTUS-9", RobotClass.Gardener, TorsoKind.Box, HeadKind.Camera, LegKind.Tracks, ToolKind.Shears, Routine.Gardener, 2, 2.1f, 1.9f, 2),
                Worker("Gaertner C", "FLORA", RobotClass.Gardener, TorsoKind.Pod, HeadKind.Cluster, LegKind.Quad, ToolKind.Shears, Routine.Gardener, 0, 1.6f, 2.4f, 3),
                // Reinigungsdrohnen
                Worker("Kehrer A", "PUTZ-11", RobotClass.Cleaner, TorsoKind.Disc, HeadKind.None, LegKind.Hover, ToolKind.Lamp, Routine.Cleaner, 0, 1.7f, 3.4f, 4),
                Worker("Kehrer B", "PUTZ-40", RobotClass.Cleaner, TorsoKind.Pod, HeadKind.None, LegKind.Hover, ToolKind.Lamp, Routine.Cleaner, 5, 1.6f, 4f, 5),
                Worker("Kehrer C", "BESEN", RobotClass.Cleaner, TorsoKind.Disc, HeadKind.Dome, LegKind.Wheels, ToolKind.None, Routine.Cleaner, 2, 2.4f, 2.6f, 6),
                // Transportläufer
                Worker("Traeger A", "LAST-2", RobotClass.Carrier, TorsoKind.Slab, HeadKind.Camera, LegKind.Quad, ToolKind.Crate, Routine.Carrier, 1, 2.4f, 2.8f, 7),
                Worker("Traeger B", "LAST-8", RobotClass.Carrier, TorsoKind.Slab, HeadKind.Visor, LegKind.Hexa, ToolKind.Crate, Routine.Carrier, 4, 2.8f, 2.4f, 8),
                Worker("Traeger C", "MULI", RobotClass.Carrier, TorsoKind.Box, HeadKind.Cluster, LegKind.Biped, ToolKind.Crate, Routine.Carrier, 5, 2.1f, 2.6f, 9),
                // Sammelroboter
                Worker("Sammler A", "FUND-5", RobotClass.Collector, TorsoKind.Box, HeadKind.Camera, LegKind.Wheels, ToolKind.Basket, Routine.Collector, 4, 2.0f, 2.6f, 10),
                Worker("Sammler B", "FUND-12", RobotClass.Collector, TorsoKind.Pod, HeadKind.Dome, LegKind.BipedReverse, ToolKind.Gripper, Routine.Collector, 0, 1.5f, 3f, 11),
                Worker("Sammler C", "ELSTER", RobotClass.Collector, TorsoKind.Barrel, HeadKind.Cluster, LegKind.Hexa, ToolKind.Basket, Routine.Collector, 3, 1.8f, 2.8f, 12),
                // Reparaturbots
                Worker("Flicker A", "MEND-1", RobotClass.Repair, TorsoKind.Box, HeadKind.Visor, LegKind.Tracks, ToolKind.Welder, Routine.Repair, 2, 2.1f, 2f, 13),
                Worker("Flicker B", "MEND-6", RobotClass.Repair, TorsoKind.Wedge, HeadKind.Camera, LegKind.Quad, ToolKind.Welder, Routine.Repair, 1, 1.8f, 2.4f, 14),
                Worker("Flicker C", "NAHT", RobotClass.Repair, TorsoKind.Pod, HeadKind.Dome, LegKind.Hover, ToolKind.Welder, Routine.Repair, 5, 1.7f, 3f, 15),
                // weitere Bauarten: dieselben Berufe, andere Werke und Jahrgänge
                Worker("Gaertner D", "ROSE", RobotClass.Gardener, TorsoKind.Wedge, HeadKind.Visor, LegKind.Hexa, ToolKind.Shears, Routine.Gardener, 4, 2.0f, 2.6f, 41),
                Worker("Kehrer D", "GLANZ", RobotClass.Cleaner, TorsoKind.Barrel, HeadKind.Camera, LegKind.Tracks, ToolKind.Lamp, Routine.Cleaner, 1, 1.8f, 2.2f, 42),
                Worker("Traeger D", "PACK-3", RobotClass.Carrier, TorsoKind.Wedge, HeadKind.Dome, LegKind.Tracks, ToolKind.Crate, Routine.Carrier, 3, 2.6f, 2.2f, 43),
                Worker("Sammler D", "KRAM", RobotClass.Collector, TorsoKind.Disc, HeadKind.Cluster, LegKind.Quad, ToolKind.Gripper, Routine.Collector, 2, 1.9f, 3.2f, 44),
                Worker("Flicker D", "LOT", RobotClass.Repair, TorsoKind.Barrel, HeadKind.Visor, LegKind.Biped, ToolKind.Welder, Routine.Repair, 0, 1.75f, 2.6f, 45),
                // Laternenträger: ziehen nachts mit ihrem Licht durch die Straßen
                Worker("Laterne A", "LICHT-7", RobotClass.Cleaner, TorsoKind.Barrel, HeadKind.Dome, LegKind.Biped, ToolKind.Lamp, Routine.Wander, 5, 1.85f, 1.8f, 46),
                Worker("Laterne B", "FUNKE", RobotClass.Cleaner, TorsoKind.Pod, HeadKind.None, LegKind.Hover, ToolKind.Lamp, Routine.Wander, 3, 1.5f, 2.4f, 47),
                // Bote: schnell, schmal, immer unterwegs
                Worker("Bote", "EIL-4", RobotClass.Carrier, TorsoKind.Pod, HeadKind.Camera, LegKind.BipedReverse, ToolKind.None, Routine.Wander, 1, 1.55f, 4.4f, 48),
            };

            // Wächter alter Zeit im Grenzgebiet: beobachten, greifen nur an, wenn der Mensch bedrohlich wirkt
            list.Add(new RobotSpec { name = "Posten A", designation = "WACHT-4", cls = RobotClass.Guard, torso = TorsoKind.Box, head = HeadKind.Visor, legs = LegKind.Biped, tool = ToolKind.Gun, routine = Routine.Patrol, main = "RoboStahl", second = "RoboGelb", accent = "RoboRost", scale = 1.65f, speed = 3.8f, health = 150f, temper = Temper.Watchful, style = CombatStyle.Shooter, seed = 20, damage = 6f });
            list.Add(new RobotSpec { name = "Posten B", designation = "WACHT-7", cls = RobotClass.Guard, torso = TorsoKind.Wedge, head = HeadKind.Cluster, legs = LegKind.Quad, tool = ToolKind.Gun, routine = Routine.Sentry, main = "RoboRost", second = "RoboStahl", accent = "RoboGelb", scale = 1.6f, speed = 3.4f, health = 160f, temper = Temper.Watchful, style = CombatStyle.Shooter, seed = 21, damage = 6f });

            // Außer Kontrolle: rote Optiken, Schrottpanzer, aggressive Umrisse
            list.Add(new RobotSpec { name = "Wasp A", designation = "WASP", cls = RobotClass.Wasp, torso = TorsoKind.Wedge, head = HeadKind.None, legs = LegKind.Hover, tool = ToolKind.TwinGun, scale = 1.3f, speed = 11f, health = 56f, temper = Temper.Feral, style = CombatStyle.Swarm, feral = true, seed = 30, damage = 4f, spread = 3.4f, burst = 4, burstPause = 0.5f, preferredRange = 22f, viewRange = 60f });
            list.Add(new RobotSpec { name = "Wasp B", designation = "WASP", cls = RobotClass.Wasp, torso = TorsoKind.Pod, head = HeadKind.None, legs = LegKind.Hover, tool = ToolKind.Gun, scale = 1.15f, speed = 12.5f, health = 46f, temper = Temper.Feral, style = CombatStyle.Swarm, feral = true, seed = 31, damage = 4f, spread = 3.6f, burst = 3, burstPause = 0.45f, preferredRange = 20f, viewRange = 60f });
            list.Add(new RobotSpec { name = "Sentinel A", designation = "SENTINEL", cls = RobotClass.Sentinel, torso = TorsoKind.Wedge, head = HeadKind.Visor, legs = LegKind.BipedReverse, tool = ToolKind.Gun, scale = 1.9f, speed = 5.6f, health = 170f, temper = Temper.Feral, style = CombatStyle.Shooter, feral = true, armor = true, grenades = true, seed = 32, damage = 7f, spread = 2.2f, burst = 4, burstPause = 1.3f, preferredRange = 24f, viewRange = 62f });
            list.Add(new RobotSpec { name = "Sentinel B", designation = "SENTINEL", cls = RobotClass.Sentinel, torso = TorsoKind.Box, head = HeadKind.Cluster, legs = LegKind.Biped, tool = ToolKind.TwinGun, scale = 1.85f, speed = 6.0f, health = 160f, temper = Temper.Feral, style = CombatStyle.Shooter, feral = true, armor = true, grenades = false, seed = 33, damage = 5.5f, spread = 2.6f, burst = 6, burstPause = 1.5f, preferredRange = 20f, viewRange = 62f });
            list.Add(new RobotSpec { name = "Crusher", designation = "CRUSHER", cls = RobotClass.Crusher, torso = TorsoKind.Wedge, head = HeadKind.Cluster, legs = LegKind.Quad, tool = ToolKind.Cannon, scale = 3.6f, speed = 3.4f, health = 760f, temper = Temper.Feral, style = CombatStyle.Heavy, feral = true, armor = true, weakPoints = true, seed = 34, damage = 26f, spread = 1.6f, burst = 1, burstPause = 2.6f, preferredRange = 38f, weaponRange = 140f, viewRange = 90f });
            list.Add(new RobotSpec { name = "Watchtower", designation = "WATCHTOWER", cls = RobotClass.Watchtower, torso = TorsoKind.Barrel, head = HeadKind.Visor, legs = LegKind.None, tool = ToolKind.TwinGun, scale = 3.0f, speed = 0f, health = 340f, temper = Temper.Feral, style = CombatStyle.Turret, feral = true, armor = true, seed = 35, damage = 6f, spread = 1.9f, burst = 8, burstPause = 1.8f, weaponRange = 110f, viewRange = 95f });
            list.Add(new RobotSpec { name = "Jaeger A", designation = "JÄGER", cls = RobotClass.Sentinel, torso = TorsoKind.Wedge, head = HeadKind.Cluster, legs = LegKind.Quad, tool = ToolKind.TwinGun, routine = Routine.Patrol, scale = 1.7f, speed = 7.6f, health = 120f, temper = Temper.Feral, style = CombatStyle.Shooter, feral = true, armor = true, seed = 37, damage = 5f, spread = 2.8f, burst = 5, burstPause = 1.1f, preferredRange = 15f, viewRange = 70f, homeRadius = 30f });
            list.Add(new RobotSpec { name = "Jaeger B", designation = "JÄGER", cls = RobotClass.Sentinel, torso = TorsoKind.Pod, head = HeadKind.Visor, legs = LegKind.Quad, tool = ToolKind.Gun, routine = Routine.Patrol, scale = 1.55f, speed = 8.2f, health = 105f, temper = Temper.Feral, style = CombatStyle.Shooter, feral = true, armor = true, grenades = true, seed = 38, damage = 6f, spread = 2.4f, burst = 4, burstPause = 1.2f, preferredRange = 17f, viewRange = 70f, homeRadius = 30f });
            list.Add(new RobotSpec { name = "Fabrikwaechter", designation = "FABRIKWÄCHTER", cls = RobotClass.Guard, torso = TorsoKind.Slab, head = HeadKind.Visor, legs = LegKind.Biped, tool = ToolKind.TwinGun, routine = Routine.Sentry, main = "RoboDunkel", second = "RoboGelb", accent = "RoboRost", scale = 2.5f, speed = 3.6f, health = 420f, temper = Temper.Guard, style = CombatStyle.Shooter, armor = true, seed = 36, damage = 9f, spread = 2f, burst = 5, burstPause = 1.2f, preferredRange = 22f, viewRange = 70f });
            return list;
        }

        public static void BuildRoster()
        {
            foreach (var spec in Roster())
            {
                var b = RobotAssembler.Assemble(spec);
                Customize(spec, b);
                RobotAssembler.Save(b);
            }
            BuildGrenade();
        }

        /// <summary>Feinschliff einzelner Modelle über den Baukasten hinaus.</summary>
        static void Customize(RobotSpec spec, RobotAssembler.Built b)
        {
            if (spec.tool == ToolKind.Lamp && b.toolPivot != null)
            {
                // Lampen leuchten wirklich; die Laternenträger werfen dazu Licht auf die Straße
                float k = spec.scale;
                var gm = new MeshBuilder();
                gm.Sphere(new Vector3(0, 0, 0.066f * k), Vector3.one * 0.024f * k, 10, 8);
                AttachSimple(b.toolPivot, "Lampenglas", gm, Forge.LoadMat("LichtWarm"), spec.name.Replace(' ', '_'));
                var glass = new MeshBuilder();
                glass.Push(); glass.Translate(0, 0, 0.139f * k); RobotKit.Disc(glass, 0.087f * k, 16); glass.Pop();
                AttachSimple(b.toolPivot, "Streuscheibe", glass, Forge.LoadMat("RoboKuppel"), spec.name.Replace(' ', '_'));
                if (spec.name.StartsWith("Laterne"))
                {
                    var l = Forge.Child(b.toolPivot, "Lampenlicht", new Vector3(0, 0, 0.3f * k)).AddComponent<Light>();
                    l.type = LightType.Point; l.color = new Color(1f, 0.74f, 0.42f); l.range = 11f; l.intensity = 18f; l.shadows = LightShadows.None;
                }
            }
            if (spec.cls == RobotClass.Watchtower)
            {
                // Gittermast: Dreibein mit Querriegeln und Diagonalen, Wartungsbühne mit Geländer, Leiter, Drehkranz
                var paint = new Paint("RoboRost", "Schrott", "RoboFeind");
                var mb = New(0.5f);
                mb.Wear(0.3f);
                const float deck = 2.3f, bodyY = 3.2f;
                var feet = new Vector3[3]; var heads = new Vector3[3];
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI * 2f / 3f + 0.5f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    feet[i] = d * 1.9f; heads[i] = d * 0.52f + Vector3.up * deck;
                    mb.Sub(Frame);
                    mb.Tube(new List<Vector3> { feet[i] + Vector3.up * 0.1f, heads[i] }, 0.085f, 8, null, true);
                    mb.Sub(Second);
                    mb.Box(feet[i] + Vector3.up * 0.06f, new Vector3(0.62f, 0.12f, 0.62f), 0.03f);
                    mb.Sub(Hazard);
                    mb.Box(feet[i] + Vector3.up * 0.125f, new Vector3(0.5f, 0.012f, 0.5f));
                    for (int q = 0; q < 4; q++) Bolt(mb, feet[i] + new Vector3((q % 2 == 0 ? -1 : 1) * 0.23f, 0.12f, (q / 2 == 0 ? -1 : 1) * 0.23f), Vector3.up, 0.03f);
                }
                mb.Sub(Frame);
                for (int i = 0; i < 3; i++)
                {
                    int j = (i + 1) % 3;
                    for (int h = 1; h <= 3; h++)
                    {
                        float t0 = h / 4f, t1 = (h - 1) / 4f;
                        Vector3 pi = Vector3.Lerp(feet[i], heads[i], t0), pj = Vector3.Lerp(feet[j], heads[j], t0);
                        mb.Tube(new List<Vector3> { pi, pj }, 0.032f, 6, null, false);
                        mb.Tube(new List<Vector3> { Vector3.Lerp(feet[i], heads[i], t1 + 0.02f), pj }, 0.022f, 5, null, false);
                    }
                }
                // Bühne
                mb.Sub(Metal);
                mb.Cylinder(new Vector3(0, deck - 0.04f, 0), 1.05f, 1.05f, 0.07f, 20);
                mb.Sub(Frame);
                mb.Cylinder(new Vector3(0, deck - 0.14f, 0), 0.6f, 0.9f, 0.1f, 16);
                RobotParts.Torus(mb, new Vector3(0, deck + 0.55f, 0), Vector3.up, 1.02f, 0.022f, 24);
                RobotParts.Torus(mb, new Vector3(0, deck + 0.28f, 0), Vector3.up, 1.02f, 0.014f, 24);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 0.25f;
                    mb.Sub(Metal);
                    mb.Cylinder(new Vector3(Mathf.Cos(a) * 1.02f, deck, Mathf.Sin(a) * 1.02f), 0.02f, 0.02f, 0.56f, 6);
                }
                // Drehkranz und Sockel unter dem Rumpf
                mb.Sub(Frame);
                mb.Cylinder(new Vector3(0, deck + 0.03f, 0), 0.5f, 0.44f, bodyY - b.torsoHeight * 0.5f - deck + 0.1f, 16);
                mb.Sub(Hazard);
                mb.Cylinder(new Vector3(0, deck + 0.05f, 0), 0.51f, 0.5f, 0.08f, 16, false, false);
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI * 0.2f;
                    Bolt(mb, new Vector3(Mathf.Cos(a) * 0.5f, deck + 0.2f, Mathf.Sin(a) * 0.5f), new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), 0.022f);
                }
                // Leiter an einem Bein
                {
                    Vector3 f = feet[0] + Vector3.up * 0.2f, h = heads[0] + Vector3.down * 0.05f;
                    Vector3 side = Vector3.Cross(Vector3.up, (h - f).normalized).normalized * 0.2f;
                    Vector3 off = Vector3.Cross((h - f).normalized, side.normalized) * 0.16f;
                    mb.Sub(Metal);
                    mb.Tube(new List<Vector3> { f + side + off, h + side + off }, 0.016f, 5, null, false);
                    mb.Tube(new List<Vector3> { f - side + off, h - side + off }, 0.016f, 5, null, false);
                    for (int r = 1; r < 10; r++)
                    {
                        Vector3 c = Vector3.Lerp(f, h, r / 10f) + off;
                        mb.Tube(new List<Vector3> { c + side, c - side }, 0.011f, 5, null, false);
                    }
                }
                // Kabel am Mast hinab, Warnleuchten an der Bühne
                RobotParts.Hose(mb, heads[1] + Vector3.down * 0.1f, feet[1] + Vector3.up * 0.2f + feet[1].normalized * -0.1f, feet[1].normalized * 0.12f, 0.03f);
                mb.Sub(Led);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI * 2f / 3f + 1.5f;
                    mb.Sphere(new Vector3(Mathf.Cos(a) * 1.02f, deck + 0.6f, Mathf.Sin(a) * 1.02f), Vector3.one * 0.035f, 8, 6);
                }
                Attach(b.root.transform, "Sockel", mb, new Paint("RoboRost", "Schrott", "RoboFeind", "RoboDunkel", "RoboGummi", "RoboStahl", "RoboLedRot"), "Watchtower");
                b.motor.rideHeight = 3.2f;
                b.body.localPosition = new Vector3(0, 3.2f, 0);
                var box = b.root.GetComponent<BoxCollider>();
                box.center = new Vector3(0, 2f, 0); box.size = new Vector3(1.4f, 4f, 1.4f);
                b.robot.eyeHeight = 4f;
            }
            if (spec.cls == RobotClass.Wasp)
            {
                b.motor.hoverHeight = 5f; b.motor.turnSpeed = 320f; b.motor.acceleration = 26f;
                b.damage.explodeOnDeath = true; b.damage.explosionScale = 0.6f; b.damage.debrisLife = 12f;
            }
            if (spec.cls == RobotClass.Crusher)
            {
                b.motor.stepTime = 0.42f; b.motor.turnSpeed = 60f;
                b.damage.explosionScale = 2.4f; b.damage.plateAbsorb = 0.8f; b.damage.weakMultiplier = 3.2f;
                EnemyForge.CrusherArtillery(spec, b);
            }
        }

        static void BuildGrenade()
        {
            var go = new GameObject("Granate") { layer = LayerMask.NameToLayer("Geschoss") };
            var mb = New(0.3f);
            mb.Sub(Frame);
            mb.Sphere(Vector3.zero, Vector3.one * 0.09f, 10, 8);
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, 0.07f, 0), 0.03f, 0.03f, 0.05f, 8);
            var paint = new Paint("RoboFeind", "RoboRost", "RoboGelb");
            Attach(go.transform, "Koerper", mb, paint, "Granate");
            var g = new MeshBuilder();
            g.Cylinder(new Vector3(0, -0.012f, 0), 0.093f, 0.093f, 0.024f, 12, false, false);
            AttachSimple(go.transform, "Licht", g, Forge.LoadMat("LichtWarnRot"), "Granate");
            var col = go.AddComponent<SphereCollider>(); col.radius = 0.1f;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = 1.2f; rb.linearDamping = 0.2f; rb.angularDamping = 0.6f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            go.AddComponent<Grenade>();
            var prefab = Forge.SavePrefab(go, RobotKit.PrefabFolder, "Granate");
            LibraryForge.Prefab("Granate", prefab);
        }

        [MenuItem("Y2555/Roboter bauen")]
        public static void BuildAll()
        {
            BuildUnit7();
            BuildRoster();
            FriendForge.BuildAll();
            EnemyForge.BuildAll();
            AssetDatabase.SaveAssets();
            Forge.Log("Roboter gebaut");
        }
    }
}
