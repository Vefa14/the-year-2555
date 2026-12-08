using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Y2555.Core;
using Y2555.Enemies;
using Y2555.Minimap;
using Y2555.Robots;
using Y2555.Transformation;
using static Y2555.EditorTools.RobotKit;

namespace Y2555.EditorTools
{
    /// <summary>Besondere Gegner: THE WARDEN, die Artillerie-Form des CRUSHER, Mörsergranaten.</summary>
    public static class EnemyForge
    {
        static Transformer.Part Part(Transform t, Vector3 posB, Quaternion rotB, float delay, float duration = 0.4f, bool sparks = false, Vector3? scaleB = null)
        {
            return new Transformer.Part
            {
                transform = t, posA = t.localPosition, rotA = t.localRotation, scaleA = t.localScale,
                posB = posB, rotB = rotB, scaleB = scaleB ?? t.localScale, delay = delay, duration = duration, sparks = sparks,
            };
        }

        static void Rod(MeshBuilder mb, Vector3 p, float r0, float r1, float length, int segments = 10)
        {
            mb.Push(); mb.Translate(p); mb.Rotate(90f, 0, 0);
            mb.Cylinder(Vector3.zero, r0, r1, length, segments);
            mb.Pop();
        }

        // ------------------------------------------------------------------ Mörser

        public static void BuildShell()
        {
            var go = new GameObject("Moerser");
            var mb = new MeshBuilder();
            mb.Sphere(Vector3.zero, new Vector3(0.2f, 0.2f, 0.34f), 10, 8);
            AttachSimple(go.transform, "Glut", mb, Forge.LoadMat("Glut"), "Moerser");
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Forge.LoadMat("FxSpurRot");
            trail.time = 0.5f; trail.startWidth = 0.34f; trail.endWidth = 0f; trail.minVertexDistance = 0.3f;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            var l = Forge.Child(go.transform, "Licht").AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.4f, 0.15f); l.range = 9f; l.intensity = 14f; l.shadows = LightShadows.None;
            go.AddComponent<MortarShell>();
            go.layer = LayerMask.NameToLayer("Geschoss");
            var prefab = Forge.SavePrefab(go, RobotKit.PrefabFolder, "Moerser");
            LibraryForge.Prefab("Moerser", prefab);

            // Zielring am Boden (Radius 1, wird auf den Sprengradius skaliert)
            var ring = new GameObject("Zielring");
            var rm = new MeshBuilder();
            RobotKit.Ring(rm, 0.93f, 1f, 40);
            for (int i = 0; i < 8; i++)
            {
                rm.Push(); rm.Rotate(0, 0, i * 45f);
                rm.Box(new Vector3(0.84f, 0, 0), new Vector3(0.14f, 0.03f, 0.002f));
                rm.Pop();
            }
            var outer = AttachSimple(ring.transform, "Aussen", rm, Forge.LoadMat("LichtWarnRot"), "Zielring", default, Quaternion.Euler(-90f, 0, 0));
            var im = new MeshBuilder();
            RobotKit.Ring(im, 0.9f, 1f, 40);
            var innerRoot = Forge.Child(ring.transform, "Innen");
            AttachSimple(innerRoot.transform, "Ring", im, Forge.LoadMat("LichtWarnRot"), "Zielring", default, Quaternion.Euler(-90f, 0, 0));
            var rp = Forge.SavePrefab(ring, RobotKit.PrefabFolder, "Zielring");
            LibraryForge.Prefab("Zielring", rp);
        }

        // ------------------------------------------------------------------ CRUSHER: Artillerie

        /// <summary>Rüstet den CRUSHER zur Artillerie um: Rohr richtet sich auf, Stützen stemmen sich in den Boden.</summary>
        public static void CrusherArtillery(RobotSpec spec, RobotAssembler.Built b)
        {
            const string R = "Crusher";
            var paint = new Paint("RoboFeind", "RoboRost", "RoboGelb");
            float k = spec.scale;
            var morph = b.root.AddComponent<Transformer>();
            morph.heavy = true; morph.pitch = 0.7f;
            if (b.toolPivot != null)
                morph.parts.Add(Part(b.toolPivot, b.toolPivot.localPosition + new Vector3(0, 0.08f * k, -0.05f * k), b.toolPivot.localRotation * Quaternion.Euler(-38f, 0, 0), 0.45f, 0.6f, true));
            for (int s = -1; s <= 1; s += 2)
            {
                // Stütze: liegt am Rumpf an und schwenkt nach außen unten
                var pivot = Forge.Child(b.body, s < 0 ? "Stuetze links" : "Stuetze rechts", new Vector3(s * b.torsoWidth * 0.52f, -b.torsoHeight * 0.1f, -b.torsoLength * 0.25f), Quaternion.LookRotation(new Vector3(s * 0.12f, 0.2f, -1f).normalized, Vector3.up));
                var sm = New(0.4f + s * 0.1f);
                float len = b.rideHeight * 0.92f;
                Limb(sm, len, 0.11f * k, 0.12f * k, 0.07f * k, Second);
                sm.Sub(Frame);
                sm.Push(); sm.Translate(0, 0, len); sm.Rotate(90f, 0, 0);
                sm.Cylinder(new Vector3(0, -0.02f * k, 0), 0.16f * k, 0.2f * k, 0.06f * k, 10);
                sm.Pop();
                Attach(pivot.transform, "Strebe", sm, paint, R);
                Quaternion down = Quaternion.LookRotation(new Vector3(s * 0.62f, -1f, -0.1f).normalized, Vector3.forward);
                morph.parts.Add(Part(pivot.transform, pivot.transform.localPosition, down, 0.05f + (s > 0 ? 0.14f : 0f), 0.5f, true));
            }
            var ml = b.root.AddComponent<MorphLegs>();
            ml.rideHeightB = b.rideHeight * 0.8f;
            ml.restScaleB = new Vector3(1.4f, 1f, 1.25f);
            ml.modeB = Locomotion.Static;
            var art = b.root.AddComponent<CrusherArtillery>();
            var weapon = b.root.GetComponentInChildren<RobotWeapon>();
            if (weapon != null && weapon.muzzles != null && weapon.muzzles.Length > 0) art.muzzle = weapon.muzzles[0];
        }

        // ------------------------------------------------------------------ THE WARDEN

        public static GameObject BuildWarden()
        {
            const string R = "Warden";
            var spec = new RobotSpec
            {
                name = "THE WARDEN", designation = "THE WARDEN", cls = RobotClass.Warden, torso = TorsoKind.Box, head = HeadKind.Visor, legs = LegKind.BipedReverse,
                tool = ToolKind.None, scale = 4.4f, speed = 3.6f, health = 3200f, temper = Temper.Feral, style = CombatStyle.Heavy, armor = true, weakPoints = true,
                main = "RoboDunkel", second = "RoboGelb", accent = "RoboRost", seed = 99, viewRange = 140f,
            };
            var b = RobotAssembler.Assemble(spec);
            Object.DestroyImmediate(b.brain);
            var senses = b.root.GetComponent<RobotSenses>();
            if (senses != null) Object.DestroyImmediate(senses);
            var paint = new Paint("RoboDunkel", "RoboGelb", "RoboRost", "StahlDunkel");
            float tw = b.torsoWidth, th = b.torsoHeight, tl = b.torsoLength;
            b.motor.turnSpeed = 95f; b.motor.stepTime = 0.34f; b.motor.acceleration = 9f; b.motor.avoidDistance = 7f;
            b.robot.groupId = 77001;
            b.damage.explodeOnDeath = true; b.damage.explosionScale = 3.4f; b.damage.plateAbsorb = 0.78f; b.damage.weakMultiplier = 2.4f;
            b.damage.debrisLife = 90f; b.damage.dropChance = 0f;
            foreach (var p in b.damage.plates) p.health = 260f;
            // die Rückenkerne glimmen statt zu blenden
            var kern = Forge.Mat("Kernglut", "Y2555/Glow", m =>
            {
                m.SetColor("_Color", new Color(1f, 0.34f, 0.08f)); m.SetFloat("_Intensity", 3.4f); m.SetFloat("_Rim", 1f);
                m.SetFloat("_Pulse", 0.5f); m.SetFloat("_Flicker", 0.1f); m.SetFloat("_PulseSpeed", 2.4f);
            });
            if (b.damage.weakGlow != null) foreach (var g in b.damage.weakGlow) if (g != null) g.sharedMaterial = kern;
            var head = b.root.GetComponent<RobotHead>();
            if (head != null) { head.baseIntensity = 7f; head.speed = 3f; }

            var fortress = b.root.AddComponent<Transformer>();
            fortress.heavy = true; fortress.pitch = 0.55f;
            var storm = b.root.AddComponent<Transformer>();
            storm.heavy = true; storm.pitch = 0.75f;
            var warden = b.root.AddComponent<Warden>();
            warden.fortress = fortress; warden.storm = storm;

            // Schulterjoch und Kamm
            var yoke = New(0.2f);
            yoke.Sub(Frame);
            yoke.Box(new Vector3(0, th * 0.34f, 0.05f), new Vector3(tw * 1.75f, th * 0.3f, tl * 0.62f), 0.12f);
            yoke.Sub(Second);
            for (int s = -1; s <= 1; s += 2)
            {
                yoke.Box(new Vector3(s * tw * 0.78f, th * 0.52f, 0.05f), new Vector3(tw * 0.34f, 0.12f, tl * 0.66f), 0.04f);
                // Warnstreifen
                for (int i = 0; i < 4; i++) { yoke.Sub(Frame); yoke.Box(new Vector3(s * tw * 0.78f, th * 0.585f, -tl * 0.22f + i * tl * 0.16f), new Vector3(tw * 0.34f, 0.02f, tl * 0.05f)); }
                yoke.Sub(Second);
            }
            yoke.Sub(Main);
            for (int i = 0; i < 3; i++) { yoke.Push(); yoke.Translate(0, th * 0.62f + i * 0.02f, -tl * 0.12f - i * 0.3f); yoke.Rotate(-24f, 0, 0); yoke.Box(Vector3.zero, new Vector3(0.1f, 0.75f - i * 0.12f, 0.5f), 0.03f); yoke.Pop(); }
            yoke.Sub(Metal);
            for (int s = -1; s <= 1; s += 2) Antenna(yoke, new Vector3(s * tw * 0.5f, th * 0.55f, -tl * 0.3f), 1.5f, s * 0.2f);
            Attach(b.body, "Schulterjoch", yoke, paint, R);
            var beacon = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2) beacon.Box(new Vector3(s * tw * 0.92f, th * 0.55f, tl * 0.28f), new Vector3(0.16f, 0.12f, 0.16f), 0.03f);
            AttachSimple(b.body, "Warnlicht", beacon, Forge.LoadMat("LichtWarnRot"), R);

            // Armgeschütze
            var arms = new Transform[2];
            for (int s = -1; s <= 1; s += 2)
            {
                var arm = Forge.Child(b.body, s < 0 ? "ArmLinks" : "ArmRechts", new Vector3(s * (tw * 0.5f + 0.62f), th * 0.24f, 0.15f));
                var am = New(0.35f + s * 0.1f);
                am.Sub(Main);
                am.Sphere(Vector3.zero, Vector3.one * 0.56f, 14, 10);
                am.Sub(Frame);
                am.Box(new Vector3(0, -0.12f, 0.55f), new Vector3(0.6f, 0.68f, 1.0f), 0.08f);
                am.Sub(Second);
                am.Box(new Vector3(0, -0.16f, 1.42f), new Vector3(0.74f, 0.78f, 0.92f), 0.07f);
                am.Sub(Frame);
                for (int i = 0; i < 3; i++) am.Box(new Vector3(s * 0.376f, -0.16f, 1.12f + i * 0.28f), new Vector3(0.012f, 0.6f, 0.1f));
                am.Box(new Vector3(0, 0.26f, 1.42f), new Vector3(0.5f, 0.1f, 0.6f), 0.03f);
                am.Sub(Metal);
                Vector3[] bo = { new Vector3(-0.19f, -0.02f, 0), new Vector3(0.19f, -0.02f, 0), new Vector3(0, -0.34f, 0) };
                var muzzles = new List<Transform>();
                foreach (var o in bo)
                {
                    Rod(am, o + new Vector3(0, 0, 1.85f), 0.085f, 0.075f, 1.3f, 10);
                    am.Sub(Frame);
                    Rod(am, o + new Vector3(0, 0, 3.05f), 0.11f, 0.11f, 0.16f, 10);
                    am.Sub(Metal);
                    muzzles.Add(Forge.Child(arm.transform, "Muendung " + muzzles.Count, o + new Vector3(0, 0, 3.25f)).transform);
                }
                Cable(am, new Vector3(-s * 0.3f, 0.1f, 0.2f), new Vector3(-s * 0.2f, 0.25f, 1.2f), 0.2f, 0.05f);
                Attach(arm.transform, "Geschuetz", am, paint, R);
                var ac = arm.AddComponent<BoxCollider>();
                ac.center = new Vector3(0, -0.12f, 1.1f); ac.size = new Vector3(0.75f, 0.8f, 2.2f);
                b.damage.plates.Add(new RobotDamage.Plate { transform = null, collider = ac, health = 100000f });
                var w = arm.AddComponent<RobotWeapon>();
                w.aimPivot = arm.transform; w.muzzles = muzzles.ToArray();
                w.damage = 7f; w.range = 140f; w.spread = 2.8f; w.burst = 9; w.shotInterval = 0.08f; w.burstPause = s < 0 ? 1.7f : 2.2f; w.aimSpeed = 3.6f;
                w.tracer = "Leuchtspur Rot"; w.shotSound = "Feind Schuss";
                if (s < 0) warden.armLeft = w; else warden.armRight = w;
                arms[s < 0 ? 0 : 1] = arm.transform;
                fortress.parts.Add(Part(arm.transform, arm.transform.localPosition + new Vector3(-s * 0.2f, 0.1f, -0.2f), Quaternion.Euler(-78f, s * 14f, 0), 0.1f + (s > 0 ? 0.16f : 0f), 0.55f, true));
                storm.parts.Add(Part(arm.transform, arm.transform.localPosition + new Vector3(s * 0.15f, 0.2f, -0.3f), Quaternion.Euler(22f, s * 152f, 0), 0.1f + (s > 0 ? 0.12f : 0f), 0.5f, true));
            }

            // Mörserbatterie auf dem Rücken
            var rack = Forge.Child(b.body, "Moerser", new Vector3(0, th * 0.5f + 0.2f, -tl * 0.32f), Quaternion.Euler(-18f, 180f, 0));
            var mm = New(0.6f);
            mm.Sub(Frame);
            mm.Box(new Vector3(0, 0, 0.2f), new Vector3(1.5f, 0.34f, 1.0f), 0.06f);
            for (int ix = -1; ix <= 1; ix++)
            for (int iy = 0; iy < 2; iy++)
            {
                Vector3 o = new Vector3(ix * 0.46f, 0.02f + iy * 0.38f, 0.1f);
                mm.Sub(Second);
                Rod(mm, o, 0.19f, 0.17f, 1.5f, 12);
                mm.Sub(Frame);
                Rod(mm, o + new Vector3(0, 0, 1.44f), 0.2f, 0.2f, 0.1f, 12);
            }
            mm.Sub(Metal);
            for (int s = -1; s <= 1; s += 2) { mm.Push(); mm.Translate(s * 0.78f, 0.1f, 0.2f); mm.Rotate(0, 0, 90f); mm.Cylinder(new Vector3(0, -0.05f, 0), 0.16f, 0.16f, 0.1f, 12); mm.Pop(); }
            Attach(rack.transform, "Rohre", mm, paint, R);
            warden.mortarMuzzle = Forge.Child(rack.transform, "Muendung", new Vector3(0, 0.2f, 1.7f)).transform;
            fortress.parts.Add(Part(rack.transform, rack.transform.localPosition + new Vector3(0, 0.25f, 0.2f), Quaternion.Euler(-56f, 0, 0), 0.5f, 0.65f, true));

            // Kühlschächte: leuchten, wenn er verwundbar ist
            var vents = new MeshBuilder();
            var ventPoints = new List<Transform>();
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++) vents.Box(new Vector3(s * (tw * 0.5f + 0.02f), -th * 0.1f + i * 0.2f, -tl * 0.18f), new Vector3(0.04f, 0.1f, tl * 0.42f));
                ventPoints.Add(Forge.Child(b.body, "Schacht " + s, new Vector3(s * (tw * 0.5f + 0.1f), th * 0.1f, -tl * 0.18f), Quaternion.LookRotation(new Vector3(s, 0.4f, 0))).transform);
            }
            vents.Box(new Vector3(0, th * 0.1f, -tl * 0.5f - 0.02f), new Vector3(tw * 0.5f, 0.5f, 0.04f));
            var ventGo = AttachSimple(b.body, "Schaechte", vents, Forge.LoadMat("Glut"), R);
            warden.ventGlow = new[] { ventGo.GetComponent<Renderer>() };
            warden.ventPoints = ventPoints.ToArray();
            warden.hatches = new[]
            {
                Forge.Child(b.body, "Luke 0", new Vector3(-tw * 0.3f, th * 0.5f + 1.2f, -tl * 0.7f), Quaternion.LookRotation(new Vector3(-0.4f, 0.8f, -0.5f))).transform,
                Forge.Child(b.body, "Luke 1", new Vector3(tw * 0.3f, th * 0.5f + 1.2f, -tl * 0.7f), Quaternion.LookRotation(new Vector3(0.4f, 0.8f, -0.5f))).transform,
            };

            // Schürzen: hängen an der Hüfte, spreizen sich in der Festung zur Standfläche
            int si = 0;
            for (int s = -1; s <= 1; s += 2)
            for (int f = -1; f <= 1; f += 2)
            {
                var pivot = Forge.Child(b.body, "Schuerze " + si, new Vector3(s * tw * 0.56f, -th * 0.46f, f * tl * 0.27f), Quaternion.Euler(0, 0, s * 7f));
                var pm = New(0.15f * si + 0.1f);
                pm.Wear(0.4f);
                pm.Sub(Main);
                pm.Box(new Vector3(0, -0.95f, 0), new Vector3(0.14f, 1.9f, tl * 0.44f), 0.04f);
                pm.Sub(Second);
                pm.Box(new Vector3(s * 0.076f, -1.5f, 0), new Vector3(0.02f, 0.5f, tl * 0.4f));
                pm.Sub(Frame);
                for (int i = 0; i < 3; i++) pm.Box(new Vector3(s * 0.08f, -0.3f - i * 0.35f, 0), new Vector3(0.03f, 0.08f, tl * 0.36f));
                pm.Sub(Metal);
                Joint(pm, Vector3.zero, 0.14f, 0.3f);
                var plate = Attach(pivot.transform, "Platte", pm, paint, R);
                var pc = plate.AddComponent<BoxCollider>();
                pc.center = new Vector3(0, -0.95f, 0); pc.size = new Vector3(0.2f, 1.9f, tl * 0.44f);
                b.damage.plates.Add(new RobotDamage.Plate { transform = pivot.transform, collider = pc, health = 320f });
                fortress.parts.Add(Part(pivot.transform, pivot.transform.localPosition + new Vector3(s * 0.25f, 0.1f, 0), Quaternion.Euler(f * -14f, 0, s * 58f), 0.2f + si * 0.09f, 0.5f, si % 2 == 0));
                si++;
            }

            // Brusttore und Kern
            var core = new MeshBuilder();
            core.Sphere(new Vector3(0, 0.05f, tl * 0.5f - 0.08f), Vector3.one * 0.36f, 14, 10);
            var coreGo = AttachSimple(b.body, "Kern", core, Forge.LoadMat("Glut"), R);
            warden.coreGlow = coreGo.GetComponent<Renderer>();
            var coreCol = Forge.Child(b.body, "Kernpunkt", new Vector3(0, 0.05f, tl * 0.5f - 0.02f)).AddComponent<SphereCollider>();
            coreCol.radius = 0.42f;
            var weak = new List<Collider>(b.damage.weakPoints ?? new Collider[0]) { coreCol };
            b.damage.weakPoints = weak.ToArray();
            var cl = Forge.Child(b.body, "Kernlicht", new Vector3(0, 0.05f, tl * 0.5f + 0.5f)).AddComponent<Light>();
            cl.type = LightType.Point; cl.color = new Color(1f, 0.32f, 0.08f); cl.range = 16f; cl.intensity = 0f; cl.shadows = LightShadows.None;
            warden.coreLight = cl;
            for (int s = -1; s <= 1; s += 2)
            {
                var door = Forge.Child(b.body, s < 0 ? "Brusttor links" : "Brusttor rechts", new Vector3(s * 0.3f, 0.05f, tl * 0.5f + 0.34f));
                var dm = New(0.5f + s * 0.2f);
                dm.Sub(Second);
                dm.Box(Vector3.zero, new Vector3(0.6f, 1.0f, 0.12f), 0.04f);
                dm.Sub(Frame);
                dm.Box(new Vector3(-s * 0.2f, 0, 0.065f), new Vector3(0.12f, 0.8f, 0.02f));
                for (int i = 0; i < 4; i++) dm.Box(new Vector3(s * 0.08f, -0.3f + i * 0.2f, 0.065f), new Vector3(0.3f, 0.04f, 0.02f));
                var doorGo = Attach(door.transform, "Tor", dm, paint, R);
                var dc = doorGo.AddComponent<BoxCollider>();
                dc.size = new Vector3(0.62f, 1.02f, 0.16f);
                b.damage.plates.Add(new RobotDamage.Plate { transform = door.transform, collider = dc, health = 420f });
                storm.parts.Add(Part(door.transform, door.transform.localPosition + new Vector3(s * 0.62f, 0, -0.12f), Quaternion.Euler(0, s * 64f, 0), 0.3f + (s > 0 ? 0.1f : 0f), 0.4f, true));
            }

            // Lanze: fährt in der Sturmform aus
            var lance = Forge.Child(b.body, "Lanze", new Vector3(0, -th * 0.34f, tl * 0.42f));
            var lm = New(0.8f);
            lm.Sub(Frame);
            lm.Box(new Vector3(0, 0, 0.2f), new Vector3(0.5f, 0.4f, 0.6f), 0.06f);
            lm.Sub(Metal);
            Rod(lm, new Vector3(0, 0, 0.5f), 0.12f, 0.09f, 1.5f, 12);
            lm.Sub(Second);
            for (int i = 0; i < 4; i++) Rod(lm, new Vector3(0, 0, 0.7f + i * 0.32f), 0.17f, 0.17f, 0.06f, 12);
            for (int i = 0; i < 3; i++)
            {
                lm.Sub(Frame);
                lm.Push(); lm.Translate(0, 0, 1.6f); lm.Rotate(0, 0, i * 120f);
                lm.Box(new Vector3(0, 0.2f, 0.25f), new Vector3(0.04f, 0.12f, 0.7f), 0.01f);
                lm.Pop();
            }
            Attach(lance.transform, "Rohr", lm, paint, R);
            var tipGlow = new MeshBuilder();
            tipGlow.Sphere(new Vector3(0, 0, 2.05f), Vector3.one * 0.1f, 10, 8);
            AttachSimple(lance.transform, "Spitze", tipGlow, Forge.LoadMat("LichtWarnRot"), R);
            warden.lanceTip = Forge.Child(lance.transform, "Austritt", new Vector3(0, 0, 2.1f)).transform;
            lance.transform.localScale = new Vector3(1f, 1f, 0.2f);
            storm.parts.Add(Part(lance.transform, lance.transform.localPosition + new Vector3(0, 0, 0.3f), Quaternion.identity, 0.55f, 0.5f, true, Vector3.one));

            // Kopf zieht sich in der Festung ein, senkt sich im Sturm
            fortress.parts.Add(Part(b.head, b.head.localPosition + new Vector3(0, -0.3f, -0.15f), Quaternion.identity, 0f, 0.35f));
            storm.parts.Add(Part(b.head, b.head.localPosition + new Vector3(0, -0.15f, 0.45f), Quaternion.Euler(14f, 0, 0), 0f, 0.35f));

            // Beine falten sich in der Festung unter den Rumpf
            var ml = b.root.AddComponent<MorphLegs>();
            float rideB = b.rideHeight * 0.5f;
            ml.rideHeightB = rideB;
            ml.modeB = Locomotion.Static;
            var folded = new List<MorphLegs.LegPose>();
            for (int i = 0; i < 2; i++)
            {
                var leg = b.motor.legs[i];
                float sx = i == 0 ? -1f : 1f;
                Vector3 hip = new Vector3(sx * tw * 0.36f, rideB - th * 0.42f, 0);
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

            // Strahl
            var beamGo = Forge.Child(b.root.transform, "Strahl");
            var lr = beamGo.AddComponent<LineRenderer>();
            lr.sharedMaterial = Forge.LoadMat("FxSpurRot");
            lr.positionCount = 2; lr.startWidth = 0.5f; lr.endWidth = 0.35f; lr.useWorldSpace = true;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.textureMode = LineTextureMode.Stretch;
            lr.enabled = false;
            warden.beam = lr;

            var box = b.root.GetComponent<BoxCollider>();
            box.size = new Vector3(tw * 1.1f, box.size.y, tl * 1.05f);
            var marker = b.root.GetComponent<MapMarker>();
            if (marker != null) { marker.kind = MarkerKind.Enemy; marker.visible = false; }
            return RobotAssembler.Save(b);
        }

        [MenuItem("Y2555/Besondere Gegner bauen")]
        public static void BuildAll()
        {
            BuildShell();
            BuildWarden();
            AssetDatabase.SaveAssets();
            Forge.Log("Besondere Gegner gebaut");
        }
    }
}
