using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using Y2555.Friends;
using Y2555.Robots;
using Y2555.Transformation;
using static Y2555.EditorTools.RobotKit;

namespace Y2555.EditorTools
{
    /// <summary>Die Roboterfreunde SPECTER, NOVA, ATLAS und ECHO – jeweils mit zwei Formen.</summary>
    public static class FriendForge
    {
        /// <summary>Entfernt, was nur gewöhnliche Roboter brauchen.</summary>
        static void MakeFriend(RobotAssembler.Built b, float health)
        {
            Object.DestroyImmediate(b.root.GetComponent<RobotBrain>());
            var dmg = b.root.GetComponent<RobotDamage>();
            if (dmg != null) Object.DestroyImmediate(dmg);
            var senses = b.root.GetComponent<RobotSenses>();
            if (senses != null) Object.DestroyImmediate(senses);
            b.robot.isFriend = true;
            b.robot.immortal = true;
            b.robot.maxHealth = health;
            b.robot.robotClass = RobotClass.Friend;
        }

        static Transformer.Part Part(Transform t, Vector3 posB, Quaternion rotB, float delay, float duration = 0.32f, bool sparks = false, Vector3? scaleB = null)
        {
            return new Transformer.Part
            {
                transform = t, posA = t.localPosition, rotA = t.localRotation, scaleA = t.localScale,
                posB = posB, rotB = rotB, scaleB = scaleB ?? t.localScale, delay = delay, duration = duration, sparks = sparks,
            };
        }

        // ------------------------------------------------------------------ SPECTER

        public static GameObject BuildSpecter()
        {
            const string R = "Specter";
            var spec = new RobotSpec { name = "SPECTER", designation = "SPECTER", torso = TorsoKind.Wedge, head = HeadKind.Visor, legs = LegKind.Quad, scale = 0.95f, speed = 8.5f, main = "RoboDunkel", second = "RoboStahl", accent = "RoboTeal", seed = 51, health = 160f };
            var b = RobotAssembler.Assemble(spec);
            MakeFriend(b, 160f);
            var paint = new Paint("RoboDunkel", "RoboStahl", "RoboTeal");
            float k = spec.scale;
            b.motor.turnSpeed = 240f; b.motor.acceleration = 16f; b.motor.lean = 0.8f;
            b.motor.stepTime = 0.14f; b.motor.stepLength = 0.42f;

            // Schlanker machen: langgezogener Rücken mit Leuchtlinien
            var spine = New(0.5f);
            spine.Sub(Frame);
            spine.Box(new Vector3(0, b.torsoHeight * 0.36f, -0.02f), new Vector3(0.14f, 0.07f, b.torsoLength * 1.2f), 0.02f);
            spine.Sub(Accent);
            for (int i = 0; i < 5; i++) spine.Box(new Vector3(0, b.torsoHeight * 0.4f, -b.torsoLength * 0.45f + i * b.torsoLength * 0.22f), new Vector3(0.16f, 0.02f, 0.05f));
            Attach(b.body, "Ruecken", spine, paint, R);
            var glow = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2) glow.Box(new Vector3(s * b.torsoWidth * 0.51f, b.torsoHeight * 0.08f, 0.04f), new Vector3(0.012f, 0.02f, b.torsoLength * 0.7f));
            AttachSimple(b.body, "Leuchtlinien", glow, Forge.LoadMat("AugeCyan"), R);
            // Schweif
            var tail = New(0.3f);
            Antenna(tail, new Vector3(0, b.torsoHeight * 0.3f, -b.torsoLength * 0.55f), 0.5f * k, 0f);
            var tailGo = Attach(b.body, "Schweif", tail, paint, R);
            tailGo.transform.localRotation = Quaternion.Euler(-58f, 0, 0);

            // Spinnenform: vier zusätzliche Kletterbeine liegen gefaltet am Rücken und klappen aus
            var morph = b.root.AddComponent<Transformer>();
            morph.pitch = 1.35f;
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1f : 1f, sz = i < 2 ? 1f : -1f;
                var pivot = Forge.Child(b.body, "Kletterbein " + i, new Vector3(sx * 0.1f, b.torsoHeight * 0.4f, sz * b.torsoLength * 0.22f), Quaternion.Euler(0, sz > 0 ? 0f : 180f, 0));
                var lm = New(0.2f + i * 0.2f);
                Limb(lm, 0.5f * k, 0.035f, 0.04f, 0.028f, Second, false);
                lm.Push(); lm.Translate(0, 0, 0.5f * k); lm.Rotate(70f, 0, 0);
                Limb(lm, 0.62f * k, 0.028f, 0.032f, 0.022f, Accent, false);
                lm.Sub(Metal);
                lm.Push(); lm.Translate(0, 0, 0.62f * k); lm.Rotate(90f, 0, 0); lm.Cylinder(Vector3.zero, 0.015f, 0.002f, 0.1f, 6); lm.Pop();
                lm.Pop();
                Attach(pivot.transform, "Glied", lm, paint, R);
                // A: flach am Rücken, B: seitlich hoch aufgestellt
                Quaternion rotB = Quaternion.Euler(-38f, sx * (sz > 0 ? 62f : 118f), 0);
                pivot.transform.localScale = new Vector3(1f, 1f, 0.55f);
                morph.parts.Add(Part(pivot.transform, pivot.transform.localPosition + new Vector3(sx * 0.12f, 0.02f, 0), rotB, 0.12f + i * 0.14f, 0.34f, true, Vector3.one));
            }
            // Kopf senkt sich, Rücken duckt sich
            morph.parts.Add(Part(b.head, b.head.localPosition + new Vector3(0, -0.06f, 0.08f), b.head.localRotation * Quaternion.Euler(18f, 0, 0), 0f, 0.3f));
            morph.parts.Add(Part(tailGo.transform, tailGo.transform.localPosition, Quaternion.Euler(-12f, 0, 0), 0.5f, 0.35f));

            var ml = b.root.AddComponent<MorphLegs>();
            ml.rideHeightB = b.rideHeight * 0.58f;
            ml.restScaleB = new Vector3(1.75f, 1f, 1.3f);
            ml.speedB = 6f;

            b.root.AddComponent<Specter>();
            return RobotAssembler.Save(b);
        }

        // ------------------------------------------------------------------ NOVA

        public static GameObject BuildNova()
        {
            const string R = "Nova";
            var spec = new RobotSpec { name = "NOVA", designation = "NOVA", torso = TorsoKind.Pod, head = HeadKind.Camera, legs = LegKind.Quad, scale = 1.35f, speed = 13f, main = "RoboWeiss", second = "RoboTeal", accent = "RoboKupfer", seed = 61, health = 220f };
            var b = RobotAssembler.Assemble(spec);
            MakeFriend(b, 220f);
            var paint = new Paint("RoboWeiss", "RoboTeal", "RoboKupfer");
            float k = spec.scale;
            b.motor.turnSpeed = 210f; b.motor.acceleration = 22f; b.motor.lean = 1f; b.motor.stepTime = 0.15f; b.motor.stepLength = 0.75f;

            // Langer, stromlinienförmiger Leib mit Bugnase und Heckflosse
            var hullM = New(0.4f);
            hullM.Sub(Main);
            hullM.Sphere(new Vector3(0, 0.02f, 0.1f), new Vector3(b.torsoWidth * 0.52f, b.torsoHeight * 0.42f, b.torsoLength * 0.95f), 16, 10);
            hullM.Sub(Second);
            hullM.Box(new Vector3(0, b.torsoHeight * 0.3f, -0.1f), new Vector3(b.torsoWidth * 0.36f, 0.06f, b.torsoLength * 1.2f), 0.025f);
            hullM.Sub(Accent);
            for (int s = -1; s <= 1; s += 2) hullM.Box(new Vector3(s * b.torsoWidth * 0.49f, 0.02f, 0.1f), new Vector3(0.02f, 0.05f, b.torsoLength * 1.1f), 0.008f);
            hullM.Sub(Frame);
            hullM.Push(); hullM.Translate(0, b.torsoHeight * 0.36f, -b.torsoLength * 0.62f); hullM.Rotate(-28f, 0, 0); hullM.Box(Vector3.zero, new Vector3(0.03f, 0.3f, 0.36f), 0.01f); hullM.Pop();
            Attach(b.body, "Leib", hullM, paint, R);

            // Hals: der Kopf sitzt stolz erhoben
            b.head.localPosition = new Vector3(0, b.torsoHeight * 0.5f + 0.32f * k, b.torsoLength * 0.6f);
            var neck = New(0.3f);
            neck.Sub(Second);
            neck.Tube(new List<Vector3> { new Vector3(0, b.torsoHeight * 0.2f, b.torsoLength * 0.42f), new Vector3(0, b.torsoHeight * 0.5f + 0.12f * k, b.torsoLength * 0.56f), b.head.localPosition + new Vector3(0, -0.06f * k, -0.02f) }, 0.055f * k, 8, t => 1f - t * 0.3f, false);
            var neckGo = Attach(b.body, "Hals", neck, paint, R);

            // Nur als Bike: Sitz, Lenker, Scheinwerfer
            var seat = Forge.Child(b.body, "Sitz", new Vector3(0, b.torsoHeight * 0.42f, -b.torsoLength * 0.12f));
            var sm = New(0.7f);
            sm.Sub(Rubber);
            sm.Box(new Vector3(0, 0.04f, 0), new Vector3(0.34f, 0.08f, 0.62f), 0.035f);
            sm.Box(new Vector3(0, 0.14f, -0.3f), new Vector3(0.3f, 0.2f, 0.08f), 0.03f);
            Attach(seat.transform, "Polster", sm, paint, R);
            var bars = Forge.Child(b.body, "Lenker", new Vector3(0, b.torsoHeight * 0.5f + 0.31f, b.torsoLength * 0.42f));
            var bm = New(0.8f);
            bm.Sub(Frame);
            bm.Tube(new List<Vector3> { new Vector3(-0.34f, 0.02f, -0.06f), new Vector3(-0.12f, 0, 0), new Vector3(0.12f, 0, 0), new Vector3(0.34f, 0.02f, -0.06f) }, 0.018f, 6, null, true);
            bm.Cylinder(new Vector3(0, -0.32f, 0), 0.03f, 0.025f, 0.32f, 8);
            bm.Sub(Rubber);
            for (int s = -1; s <= 1; s += 2) { bm.Push(); bm.Translate(s * 0.3f, 0.018f, -0.05f); bm.Rotate(0, 0, 90f); bm.Cylinder(new Vector3(0, -0.06f, 0), 0.026f, 0.026f, 0.12f, 8); bm.Pop(); }
            Attach(bars.transform, "Stange", bm, paint, R);
            var gripL = Forge.Child(bars.transform, "GriffLinks", new Vector3(-0.3f, 0.02f, -0.05f), Quaternion.Euler(0, 0, 90f) * Quaternion.Euler(0, -10f, 0));
            var gripR = Forge.Child(bars.transform, "GriffRechts", new Vector3(0.3f, 0.02f, -0.05f), Quaternion.Euler(0, 0, -90f) * Quaternion.Euler(0, 10f, 0));

            // Schubdüsen unter dem Leib
            var tm = new MeshBuilder();
            for (int i = 0; i < 4; i++) tm.Disc(new Vector3((i % 2 == 0 ? -1 : 1) * b.torsoWidth * 0.3f, -b.torsoHeight * 0.4f, (i < 2 ? 1 : -1) * b.torsoLength * 0.4f), 0.11f, 12, false);
            var thr = AttachSimple(b.body, "Duesen", tm, Forge.LoadMat("Triebwerk"), R);

            // Verwandlung: Beine falten sich als Seitenverkleidung an den Leib, der Kopf legt sich als Bug nach vorn
            var morph = b.root.AddComponent<Transformer>();
            morph.pitch = 1.1f;
            morph.onlyInB = new[] { seat, bars };
            morph.parts.Add(Part(b.head, new Vector3(0, b.torsoHeight * 0.12f, b.torsoLength * 0.92f), Quaternion.Euler(8f, 0, 0), 0.5f, 0.4f, true));
            morph.parts.Add(Part(neckGo.transform, new Vector3(0, -b.torsoHeight * 0.32f, b.torsoLength * 0.1f), Quaternion.Euler(52f, 0, 0), 0.4f, 0.4f));
            var ml = b.root.AddComponent<MorphLegs>();
            float rideB = 0f;      // im Schwebemodus liegt der Leib auf Höhe des Ursprungs
            ml.rideHeightB = 0.62f;
            ml.hoverHeightB = 0.62f;
            ml.modeB = Locomotion.Hover;
            var folded = new List<MorphLegs.LegPose>();
            for (int i = 0; i < 4; i++)
            {
                var leg = b.motor.legs[i];
                float sx = i % 2 == 0 ? -1f : 1f, sz = i < 2 ? 1f : -1f;
                Vector3 hip = new Vector3(sx * (b.torsoWidth * 0.5f + 0.06f), rideB + 0.02f, sz * b.torsoLength * 0.36f);
                Vector3 dirU = new Vector3(0, 0.12f, -sz).normalized;
                Vector3 knee = hip + dirU * leg.upperLength;
                Vector3 dirL = new Vector3(0, -0.2f, sz).normalized;
                folded.Add(new MorphLegs.LegPose
                {
                    upperPos = hip, upperRot = Quaternion.LookRotation(dirU, new Vector3(sx, 0, 0)),
                    lowerPos = knee, lowerRot = Quaternion.LookRotation(dirL, new Vector3(sx, 0, 0)),
                    footPos = knee + dirL * leg.lowerLength, footRot = Quaternion.LookRotation(Vector3.forward, Vector3.up),
                });
            }
            ml.folded = folded.ToArray();

            var vehicle = b.root.AddComponent<Y2555.Vehicles.HoverVehicle>();
            vehicle.seat = seat.transform;
            vehicle.gripLeft = gripL.transform; vehicle.gripRight = gripR.transform;
            vehicle.thrusters = new[] { thr.GetComponent<Renderer>() };
            vehicle.hoverHeight = 0.62f;
            vehicle.eyeHeight = 0.62f;
            b.root.AddComponent<Nova>();
            // leichte Bewaffnung im Bug
            var gun = Forge.Child(b.body, "Bugwaffe", new Vector3(0, -b.torsoHeight * 0.2f, b.torsoLength * 0.5f));
            var gm = New(0.9f);
            gm.Sub(Metal);
            gm.Push(); gm.Rotate(90f, 0, 0); gm.Cylinder(Vector3.zero, 0.025f, 0.02f, 0.3f, 8); gm.Pop();
            Attach(gun.transform, "Lauf", gm, paint, R);
            var w = gun.AddComponent<RobotWeapon>();
            w.muzzles = new[] { Forge.Child(gun.transform, "Muendung", new Vector3(0, 0, 0.32f)).transform };
            w.aimPivot = gun.transform; w.damage = 9f; w.spread = 1.6f; w.burst = 3; w.burstPause = 0.9f; w.range = 70f;
            w.tracer = "Hackstrahl"; w.shotSound = "Karabiner Schuss";
            return RobotAssembler.Save(b);
        }

        // ------------------------------------------------------------------ ATLAS

        public static GameObject BuildAtlas()
        {
            const string R = "Atlas";
            var spec = new RobotSpec { name = "ATLAS", designation = "ATLAS", torso = TorsoKind.Box, head = HeadKind.Dome, legs = LegKind.Biped, scale = 2.35f, speed = 5.4f, main = "RoboGelb", second = "RoboDunkel", accent = "RoboOrange", seed = 71, health = 900f };
            var b = RobotAssembler.Assemble(spec);
            MakeFriend(b, 900f);
            var paint = new Paint("RoboGelb", "RoboDunkel", "RoboOrange");
            float k = spec.scale;
            b.motor.turnSpeed = 110f; b.motor.stepTime = 0.34f; b.motor.stepSound = "Einrasten schwer";
            // Kopf sitzt tief zwischen den Schultern
            b.head.localScale = Vector3.one * 0.62f;
            b.head.localPosition = new Vector3(0, b.torsoHeight * 0.5f + 0.02f, b.torsoLength * 0.2f);

            // Breite Schultern und Lastengeschirr
            var sh = New(0.4f);
            sh.Sub(Frame);
            sh.Box(new Vector3(0, b.torsoHeight * 0.34f, -0.05f), new Vector3(b.torsoWidth * 1.9f, b.torsoHeight * 0.32f, b.torsoLength * 0.7f), 0.08f);
            sh.Sub(Main);
            for (int s = -1; s <= 1; s += 2) sh.Sphere(new Vector3(s * b.torsoWidth * 0.98f, b.torsoHeight * 0.36f, 0), Vector3.one * b.torsoHeight * 0.34f, 12, 8);
            sh.Sub(Accent);
            sh.Box(new Vector3(0, b.torsoHeight * 0.1f, -b.torsoLength * 0.56f), new Vector3(b.torsoWidth * 1.1f, b.torsoHeight * 0.8f, 0.14f), 0.04f);          // Tragegestell
            sh.Sub(Second);
            for (int i = 0; i < 3; i++) sh.Box(new Vector3(0, b.torsoHeight * (-0.2f + i * 0.26f), -b.torsoLength * 0.66f), new Vector3(b.torsoWidth * 1.3f, 0.06f, 0.1f));
            Attach(b.body, "Schultern", sh, paint, R);

            // Arme mit großen Unterarmplatten – sie werden zur Panzerwand
            var morph = b.root.AddComponent<Transformer>();
            morph.heavy = true;
            morph.pitch = 0.7f;
            float armLen = 0.62f * k, plateW = 0.86f * k, plateH = 1.25f * k;
            for (int s = -1; s <= 1; s += 2)
            {
                var shoulder = Forge.Child(b.body, s < 0 ? "ArmLinks" : "ArmRechts", new Vector3(s * b.torsoWidth * 1.0f, b.torsoHeight * 0.3f, 0), Quaternion.Euler(82f, 0, s * -6f));
                var am = New(0.3f + s * 0.1f);
                Limb(am, armLen, 0.2f * k, 0.22f * k, 0.13f * k, Main);
                Attach(shoulder.transform, "Oberarm", am, paint, R);
                var fore = Forge.Child(shoulder.transform, "Unterarm", new Vector3(0, 0, armLen), Quaternion.Euler(-28f, 0, 0));
                var fm = New(0.5f + s * 0.1f);
                Limb(fm, armLen * 0.95f, 0.18f * k, 0.2f * k, 0.11f * k, Second);
                fm.Sub(Frame);
                fm.Box(new Vector3(0, 0, armLen * 1.02f), new Vector3(0.2f * k, 0.16f * k, 0.18f * k), 0.03f * k);      // Faust
                Attach(fore.transform, "Glied", fm, paint, R);
                var plate = Forge.Child(fore.transform, "Schildplatte", new Vector3(s * 0.14f * k, 0.02f, armLen * 0.5f));
                var pm = New(0.7f + s * 0.1f);
                pm.Sub(Main); pm.Wear(0.4f);
                pm.Box(Vector3.zero, new Vector3(0.07f * k, plateW * 0.6f, plateH * 0.62f), 0.02f * k);
                pm.Sub(Accent);
                pm.Box(new Vector3(s * 0.04f * k, 0, 0), new Vector3(0.02f * k, plateW * 0.5f, 0.09f * k));
                pm.Sub(Frame);
                for (int i = -1; i <= 1; i += 2) pm.Box(new Vector3(s * 0.045f * k, i * plateW * 0.22f, 0), new Vector3(0.02f * k, 0.05f * k, plateH * 0.56f));
                Attach(plate.transform, "Platte", pm, paint, R);
                var pc = plate.AddComponent<BoxCollider>();
                pc.size = new Vector3(0.1f * k, plateW * 0.6f, plateH * 0.62f);

                // Deckung: Arme schwenken nach vorn-außen, Platten stellen sich quer und wachsen zur Wand
                morph.parts.Add(Part(shoulder.transform, shoulder.transform.localPosition + new Vector3(s * 0.1f, -b.torsoHeight * 0.1f, 0.25f), Quaternion.Euler(0f, s * 78f, 0), 0.15f + (s > 0 ? 0.12f : 0f), 0.42f, true));
                morph.parts.Add(Part(fore.transform, fore.transform.localPosition, Quaternion.identity, 0.45f + (s > 0 ? 0.12f : 0f), 0.36f));
                // die Platte steht hochkant vor dem ausgestreckten Arm und wächst zur Wand
                morph.parts.Add(Part(plate.transform, new Vector3(0, -0.1f * k, armLen * 0.5f), Quaternion.Euler(0, s * -78f + 90f, 0) , 0.7f + (s > 0 ? 0.1f : 0f), 0.4f, true, new Vector3(1.4f, 2.5f, 1.9f)));
            }
            // Rumpf neigt sich vor, Kopf zieht ein
            morph.parts.Add(Part(b.head, b.head.localPosition + new Vector3(0, -0.12f, -0.1f), Quaternion.identity, 0f, 0.3f));

            var ml = b.root.AddComponent<MorphLegs>();
            float rideB = b.rideHeight * 0.52f;
            ml.rideHeightB = rideB;
            ml.modeB = Locomotion.Static;
            var folded = new List<MorphLegs.LegPose>();
            for (int i = 0; i < 2; i++)
            {
                var leg = b.motor.legs[i];
                float sx = i == 0 ? -1f : 1f;
                Vector3 hip = new Vector3(sx * b.torsoWidth * 0.36f, rideB - b.torsoHeight * 0.42f, 0);
                Vector3 dirU = new Vector3(sx * 0.25f, -0.25f, 1f).normalized;
                Vector3 knee = hip + dirU * leg.upperLength;
                Vector3 dirL = new Vector3(0, -0.55f, -1f).normalized;
                folded.Add(new MorphLegs.LegPose
                {
                    upperPos = hip, upperRot = Quaternion.LookRotation(dirU, Vector3.up),
                    lowerPos = knee, lowerRot = Quaternion.LookRotation(dirL, Vector3.up),
                    footPos = knee + dirL * leg.lowerLength, footRot = Quaternion.identity,
                });
            }
            ml.folded = folded.ToArray();

            var box = b.root.GetComponent<BoxCollider>();
            box.size = new Vector3(b.torsoWidth * 1.9f, box.size.y, b.torsoLength * 1.1f);
            b.root.AddComponent<Atlas>();
            return RobotAssembler.Save(b);
        }

        // ------------------------------------------------------------------ ECHO

        public static GameObject BuildEcho()
        {
            const string R = "Echo";
            var spec = new RobotSpec { name = "ECHO", designation = "ECHO", torso = TorsoKind.Pod, head = HeadKind.None, legs = LegKind.Hover, scale = 0.52f, speed = 9f, main = "RoboWeiss", second = "RoboTeal", accent = "RoboOrange", seed = 81, health = 90f };
            var b = RobotAssembler.Assemble(spec);
            MakeFriend(b, 90f);
            var paint = new Paint("RoboWeiss", "RoboTeal", "RoboOrange");
            b.motor.hoverHeight = 1.7f; b.motor.bobAmplitude = 0.09f; b.motor.turnSpeed = 300f; b.motor.acceleration = 18f;
            b.robot.eyeHeight = 0.2f;

            // Zwei Ärmchen mit Werkzeugspitzen
            for (int s = -1; s <= 1; s += 2)
            {
                var am = New(0.3f + s * 0.2f);
                am.Sub(Frame);
                am.Tube(new List<Vector3> { new Vector3(s * b.torsoWidth * 0.45f, -0.02f, 0.05f), new Vector3(s * (b.torsoWidth * 0.5f + 0.1f), -0.1f, 0.16f), new Vector3(s * (b.torsoWidth * 0.5f + 0.06f), -0.14f, 0.28f) }, 0.014f, 6, null, false);
                am.Sub(Accent);
                am.Sphere(new Vector3(s * (b.torsoWidth * 0.5f + 0.06f), -0.14f, 0.28f), Vector3.one * 0.026f, 8, 6);
                Attach(b.body, s < 0 ? "ArmLinks" : "ArmRechts", am, paint, R);
            }

            // Schildblätter: liegen wie Blütenblätter am Körper und fächern zur Scheibe auf
            var morph = b.root.AddComponent<Transformer>();
            morph.pitch = 1.7f;
            const int petals = 6;
            for (int i = 0; i < petals; i++)
            {
                float a = i * 360f / petals;
                var pivot = Forge.Child(b.body, "Blatt " + i, Vector3.zero, Quaternion.Euler(0, 0, a) * Quaternion.Euler(-78f, 0, 0));
                var pm = New(0.1f * i);
                pm.Sub(i % 2 == 0 ? Main : Second);
                pm.Box(new Vector3(0, 0.3f, b.torsoLength * 0.42f), new Vector3(0.26f, 0.5f, 0.014f), 0.006f);
                pm.Sub(Accent);
                pm.Box(new Vector3(0, 0.5f, b.torsoLength * 0.425f), new Vector3(0.2f, 0.03f, 0.016f));
                Attach(pivot.transform, "Platte", pm, paint, R);
                pivot.transform.localScale = new Vector3(0.55f, 0.5f, 1f);
                morph.parts.Add(Part(pivot.transform, new Vector3(0, 0, 0.1f), Quaternion.Euler(0, 0, a), 0.05f + i * 0.09f, 0.3f, i % 2 == 0, new Vector3(1.9f, 1.9f, 1f)));
            }
            // Energiefeld vor den Blättern
            var shield = new MeshBuilder();
            shield.Seed(0.4f);
            RobotKit.Disc(shield, 1.25f, 24);
            var uv = shield.uv0;
            for (int i = 0; i < uv.Count; i++) uv[i] = new Vector2(shield.positions[i].x, shield.positions[i].y) * 0.5f + new Vector2(0.5f, 0.5f);
            var field = AttachSimple(b.body, "Schildfeld", shield, Forge.LoadMat("Schild"), R, new Vector3(0, 0, b.torsoLength * 0.5f + 0.16f));
            var fc = field.AddComponent<BoxCollider>();
            fc.size = new Vector3(2.4f, 2.4f, 0.1f);
            morph.onlyInB = new[] { field };

            // Reparaturstrahl
            var beamGo = Forge.Child(b.root.transform, "Reparaturstrahl");
            var lr = beamGo.AddComponent<LineRenderer>();
            lr.sharedMaterial = Forge.LoadMat("FxSpurCyan");
            lr.positionCount = 2; lr.startWidth = 0.035f; lr.endWidth = 0.02f; lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.enabled = false;
            var echo = b.root.AddComponent<Echo>();
            echo.beam = lr;
            return RobotAssembler.Save(b);
        }

        public static void BuildAll()
        {
            BuildSpecter();
            BuildNova();
            BuildAtlas();
            BuildEcho();
        }
    }
}
