using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Y2555.CameraRig;
using Y2555.Core;
using Y2555.Input;
using Y2555.Interaction;
using Y2555.Player;
using Y2555.UI;
using Y2555.Weapons;

namespace Y2555.EditorTools
{
    /// <summary>Baut das Spieler-Prefab: Körper, Sicht, Hände im Anzug, Beine, die Startwaffe VESPER.</summary>
    public static class PlayerForge
    {
        public const string Folder = "Assets/Game/Prefabs/Spieler";
        public const string MeshFolder = "Assets/Game/Art/Meshes/Spieler";

        static Mesh Save(MeshBuilder mb, string name, Material[] all, out Material[] used)
        {
            var mesh = mb.ToMeshCompact(name, all, out used);
            return Forge.SaveMesh(mesh, MeshFolder, name);
        }

        static GameObject Part(Transform parent, string name, MeshBuilder mb, Material[] mats, Vector3 pos = default, Quaternion? rot = null, bool shadows = true)
        {
            var go = Forge.Child(parent, name, pos, rot);
            var mesh = Save(mb, parent.name + " " + name, mats, out var used);
            var mr = Forge.Render(go, mesh, used);
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ------------------------------------------------------------------ Waffe und Arme (siehe WeaponForge)

        static GameObject ViewPart(Transform parent, string name, MeshBuilder mb, Material[] mats, Vector3 pos)
        {
            return Part(parent, name, mb, mats, pos, null, false);
        }

        static void BuildGun(Transform viewModel, PlayerArsenal arsenal) => WeaponForge.BuildGun(viewModel, arsenal, ViewPart);

        static void BuildArm(Transform viewModel, PlayerHands.Arm arm, bool right) => WeaponForge.BuildArm(viewModel, arm, right, ViewPart);

        // ------------------------------------------------------------------ Beine

        static void BuildLegs(Transform body, PlayerLegs legs)
        {
            var suit = new[] { Forge.LoadMat("Anzug"), Forge.LoadMat("AnzugPlatte"), Forge.LoadMat("AnzugAkzent"), Forge.LoadMat("Handschuh"), Forge.LoadMat("WaffeGummi"), Forge.LoadMat("WaffeBlank") };
            var root = Forge.Child(body, "Beine", new Vector3(0, 0, -0.1f));
            legs.root = root.transform;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var hip = Forge.Child(root.transform, i == 0 ? "HuefteLinks" : "HuefteRechts", new Vector3(s * 0.13f, 0.93f, 0f));
                var th = new MeshBuilder();
                th.Seed(0.1f + i * 0.5f);
                th.color = new Color(0f, 1f, 0.3f, 0f);
                // Oberschenkel: Stoffbein mit Falten, Schutzplatte vorn, Seitentasche, Gurt
                th.Push(); th.Rotate(180f, 0, 0);
                th.Lathe(new List<Vector2> { new Vector2(0.088f, 0f), new Vector2(0.094f, 0.08f), new Vector2(0.086f, 0.2f), new Vector2(0.08f, 0.32f), new Vector2(0.07f, 0.45f) }, 12);
                th.Pop();
                th.Sub(1);
                th.Box(new Vector3(0, -0.19f, 0.07f), new Vector3(0.105f, 0.2f, 0.028f), 0.012f);
                th.Box(new Vector3(0, -0.34f, 0.064f), new Vector3(0.09f, 0.07f, 0.024f), 0.01f);
                th.Sub(3);
                th.Box(new Vector3(s * 0.088f, -0.2f, -0.005f), new Vector3(0.035f, 0.13f, 0.085f), 0.012f);          // Seitentasche
                th.Box(new Vector3(s * 0.09f, -0.145f, -0.005f), new Vector3(0.04f, 0.035f, 0.09f), 0.008f);          // Klappe
                th.Sub(5);
                th.Box(new Vector3(s * 0.112f, -0.15f, -0.005f), new Vector3(0.006f, 0.014f, 0.02f));                 // Druckknopf
                th.Sub(4);
                th.Push(); th.Rotate(180f, 0, 0); th.Cylinder(new Vector3(0, 0.1f, 0), 0.095f, 0.093f, 0.022f, 12, false, false); th.Pop();     // Beingurt
                th.Sub(2);
                th.Box(new Vector3(s * 0.078f, -0.3f, 0f), new Vector3(0.016f, 0.1f, 0.06f), 0.004f);
                Part(hip.transform, "Oberschenkel", th, suit);
                var knee = Forge.Child(hip.transform, "Knie", new Vector3(0, -0.45f, 0));
                var sh = new MeshBuilder();
                sh.Seed(0.3f + i * 0.4f);
                sh.color = new Color(0f, 1f, 0.3f, 0f);
                // Unterschenkel: Stoff, Knieschoner mit Gurten, Schienbeinschale, Stiefel mit Schaft, Schnallen und Profilsohle
                sh.Push(); sh.Rotate(180f, 0, 0);
                sh.Lathe(new List<Vector2> { new Vector2(0.066f, 0f), new Vector2(0.07f, 0.1f), new Vector2(0.062f, 0.24f), new Vector2(0.055f, 0.34f) }, 12);
                sh.Pop();
                sh.Sphere(Vector3.zero, new Vector3(0.07f, 0.07f, 0.08f), 10, 6);
                sh.Sub(1);
                sh.Box(new Vector3(0, -0.17f, 0.052f), new Vector3(0.088f, 0.22f, 0.03f), 0.014f);                   // Schienbeinschale
                sh.Box(new Vector3(0, 0.0f, 0.068f), new Vector3(0.098f, 0.1f, 0.034f), 0.016f);                     // Knieschoner
                sh.Sub(2);
                sh.Box(new Vector3(0, -0.085f, 0.07f), new Vector3(0.05f, 0.012f, 0.006f));
                sh.Sub(4);
                sh.Push(); sh.Rotate(180f, 0, 0);
                sh.Cylinder(new Vector3(0, -0.045f, 0), 0.074f, 0.074f, 0.02f, 12, false, false);                    // Gurte des Knieschoners
                sh.Cylinder(new Vector3(0, 0.045f, 0), 0.072f, 0.072f, 0.02f, 12, false, false);
                sh.Pop();
                // Stiefel
                sh.Sub(3);
                sh.Push(); sh.Rotate(180f, 0, 0);
                sh.Lathe(new List<Vector2> { new Vector2(0.064f, 0.26f), new Vector2(0.066f, 0.34f), new Vector2(0.06f, 0.42f) }, 12);      // Schaft
                sh.Pop();
                sh.Box(new Vector3(0, -0.44f, 0.055f), new Vector3(0.108f, 0.085f, 0.265f), 0.03f);                  // Schuh
                sh.Box(new Vector3(0, -0.425f, -0.05f), new Vector3(0.1f, 0.11f, 0.08f), 0.03f);                     // Ferse
                sh.Sub(1);
                sh.Box(new Vector3(0, -0.415f, 0.15f), new Vector3(0.096f, 0.05f, 0.09f), 0.02f);                    // Zehenkappe
                sh.Sub(5);
                for (int k = 0; k < 3; k++) sh.Box(new Vector3(s * 0.058f, -0.3f - k * 0.045f, 0.01f), new Vector3(0.012f, 0.02f, 0.026f), 0.003f);      // Schnallen
                sh.Sub(4);
                sh.Box(new Vector3(0, -0.488f, 0.05f), new Vector3(0.114f, 0.02f, 0.28f), 0.006f);                   // Sohle
                for (int k = 0; k < 7; k++) sh.Box(new Vector3(0, -0.5f, -0.07f + k * 0.04f), new Vector3(0.1f, 0.008f, 0.02f));                          // Profil
                for (int k = 0; k < 3; k++) sh.Box(new Vector3(s * 0.058f, -0.3f - k * 0.045f, 0.0f), new Vector3(0.004f, 0.016f, 0.13f));              // Riemen
                Part(knee.transform, "Unterschenkel", sh, suit);
                if (i == 0) { legs.hipLeft = hip.transform; legs.kneeLeft = knee.transform; }
                else { legs.hipRight = hip.transform; legs.kneeRight = knee.transform; }
            }
            // Schattenkörper: Rumpf und Helm werfen Schatten, ohne die Sicht zu stören
            var shadow = new MeshBuilder();
            shadow.Box(new Vector3(0, 1.22f, -0.02f), new Vector3(0.44f, 0.56f, 0.26f), 0.08f);
            shadow.Sphere(new Vector3(0, 1.66f, 0f), new Vector3(0.14f, 0.16f, 0.15f), 10, 8);
            shadow.Box(new Vector3(0, 1.3f, -0.2f), new Vector3(0.32f, 0.4f, 0.14f), 0.04f);
            var sgo = Forge.Child(body, "Schatten");
            var smr = Forge.Render(sgo, Forge.SaveMesh(shadow.ToMesh("Schattenkoerper"), MeshFolder, "Schattenkoerper"), Forge.LoadMat("Anzug"));
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        // ------------------------------------------------------------------ Prefab

        [MenuItem("Y2555/Spieler bauen")]
        public static GameObject Build()
        {
            int playerLayer = LayerMask.NameToLayer("Spieler");
            int viewLayer = LayerMask.NameToLayer("Ansichtsmodell");
            var root = new GameObject("Spieler") { layer = playerLayer, tag = "Player" };
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.34f; cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.42f; cc.slopeLimit = 52f; cc.skinWidth = 0.03f; cc.minMoveDistance = 0f;

            root.AddComponent<DesktopInput>();
            var eye = Forge.Child(root.transform, "Auge", new Vector3(0, 1.68f, 0));
            var camGo = Forge.Child(eye.transform, "Kamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 9000f; cam.fieldOfView = 78f;
            cam.allowHDR = true; cam.allowMSAA = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            data.requiresDepthTexture = true;
            data.requiresColorTexture = true;
            data.renderShadows = true;
            camGo.AddComponent<AudioListener>();

            var rig = root.AddComponent<FirstPersonRig>();
            rig.body = root.transform; rig.eye = eye.transform; rig.cam = cam;

            root.AddComponent<PlayerMotor>();
            var health = root.AddComponent<PlayerHealth>();
            var arsenal = root.AddComponent<PlayerArsenal>();
            var interactor = root.AddComponent<Interactor>();
            root.AddComponent<PlayerEffects>();
            root.AddComponent<Y2555.Appease.AppeaseController>();
            root.AddComponent<Y2555.Friends.PlayerFriends>();

            var viewModel = Forge.Child(eye.transform, "Ansichtsmodell");
            var hands = viewModel.AddComponent<PlayerHands>();
            arsenal.viewModel = viewModel.transform;
            arsenal.hands = hands;
            BuildGun(viewModel.transform, arsenal);
            BuildArm(viewModel.transform, hands.right, true);
            BuildArm(viewModel.transform, hands.left, false);
            // Kapselvorrat: vier Leuchtpunkte auf der Anzeige am linken Unterarm
            var capsules = root.AddComponent<Y2555.Capsules.PlayerCapsules>();
            var pips = new Renderer[4];
            var pipMesh = new MeshBuilder();
            pipMesh.Box(Vector3.zero, new Vector3(0.022f, 0.003f, 0.011f));
            var pm = Forge.SaveMesh(pipMesh.ToMesh("Kapselpunkt"), MeshFolder, "Kapselpunkt");
            for (int i = 0; i < 4; i++)
            {
                var pip = Forge.Child(hands.left.forearm, "Kapselpunkt " + i, new Vector3(0, 0.0572f, 0.135f + i * 0.0165f));
                var pr = Forge.Render(pip, pm, Forge.LoadMat("KapselCyan"));
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pips[i] = pr;
            }
            capsules.pips = pips;
            // Der Chip im rechten Unterarm: kupferne Fassung unter der Haut des Anzugs, glimmt schwach – und leuchtet auf, wenn der Spiegelring ihn erkennt
            {
                var chipGo = Forge.Child(hands.right.forearm, "Chip", new Vector3(0, 0.0565f, 0.17f));
                var cm = new MeshBuilder();
                cm.Box(Vector3.zero, new Vector3(0.03f, 0.004f, 0.046f), 0.001f);
                for (int q = 0; q < 4; q++) cm.Box(new Vector3((q % 2 == 0 ? -1f : 1f) * 0.018f, -0.001f, (q < 2 ? -1f : 1f) * 0.012f), new Vector3(0.008f, 0.002f, 0.003f));
                Forge.Render(chipGo, Forge.SaveMesh(cm.ToMesh("Armchip"), MeshFolder, "Armchip"), Forge.LoadMat("RoboKupferBlank")).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var gm = new MeshBuilder();
                gm.Box(new Vector3(0, 0.0024f, 0), new Vector3(0.012f, 0.0012f, 0.028f));
                gm.Box(new Vector3(0, 0.0024f, 0), new Vector3(0.022f, 0.0012f, 0.006f));
                var glowGo = Forge.Child(chipGo.transform, "Glimmen");
                var gr = Forge.Render(glowGo, Forge.SaveMesh(gm.ToMesh("Armchip_Licht"), MeshFolder, "Armchip_Licht"), Forge.LoadMat("DrohneRing"));
                gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var chip = chipGo.AddComponent<Y2555.Home.ChipGlow>();
                chip.glow = gr; chip.idle = 0.35f; chip.lit = 5f;
            }
            Forge.SetLayerRecursive(viewModel, viewLayer);

            var body = Forge.Child(root.transform, "Koerper");
            var legs = body.AddComponent<PlayerLegs>();
            BuildLegs(body.transform, legs);
            Forge.SetLayerRecursive(body, playerLayer);

            var hudGo = Forge.Child(root.transform, "Anzeige");
            var hud = hudGo.AddComponent<Hud>();
            hud.health = health; hud.arsenal = arsenal; hud.interactor = interactor;
            hudGo.AddComponent<Y2555.Minimap.MinimapUI>();
            hudGo.AddComponent<Y2555.UI.PauseMenu>();

            var prefab = Forge.SavePrefab(root, Folder, "Spieler");
            LibraryForge.Prefab("Spieler", prefab);
            AssetDatabase.SaveAssets();
            Forge.Log("Spieler gebaut");
            return prefab;
        }
    }
}
