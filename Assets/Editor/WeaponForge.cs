using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using Y2555.Player;
using Y2555.Weapons;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Die Startwaffe VESPER und die Arme im Anzug – das, was der Spieler ständig vor Augen hat.
    /// Koordinaten der Waffe: +Z zur Mündung, +Y oben; Seelenachse auf y = 0,01.
    /// </summary>
    public static class WeaponForge
    {
        const int MSteel = 0, MPoly = 1, MRubber = 2, MAccent = 3, MVoid = 4, MBare = 5;

        static Material[] GunMats() => new[]
        {
            Forge.LoadMat("Waffenstahl"), Forge.LoadMat("WaffePolymer"), Forge.LoadMat("WaffeGummi"), Forge.LoadMat("AnzugAkzent"), Forge.LoadMat("Dunkel"), Forge.LoadMat("WaffeBlank")
        };

        static void Box(MeshBuilder mb, int slot, float x, float y, float z, float sx, float sy, float sz, float bevel = 0f)
        {
            mb.Sub(slot);
            mb.Box(new Vector3(x, y, z), new Vector3(sx, sy, sz), bevel);
        }

        /// <summary>Zylinder entlang der Z-Achse.</summary>
        static void CylZ(MeshBuilder mb, int slot, float x, float y, float z0, float z1, float r0, float r1, int seg = 14, bool caps = true, float twist = 0f)
        {
            mb.Sub(slot);
            mb.Push();
            mb.Translate(x, y, z0);
            mb.Rotate(90f, 0, 0);
            if (twist != 0f) mb.Rotate(0, twist, 0);
            mb.Cylinder(Vector3.zero, r0, r1, z1 - z0, seg, caps, caps);
            mb.Pop();
        }

        /// <summary>Zylinder entlang der X-Achse (Stifte, Knöpfe).</summary>
        static void CylX(MeshBuilder mb, int slot, float x0, float x1, float y, float z, float r, int seg = 10)
        {
            mb.Sub(slot);
            mb.Push();
            mb.Translate(x0, y, z);
            mb.Rotate(0, 0, -90f);
            mb.Cylinder(Vector3.zero, r, r, x1 - x0, seg);
            mb.Pop();
        }

        // ------------------------------------------------------------------ Waffe

        public static void BuildGun(Transform viewModel, PlayerArsenal arsenal, System.Func<Transform, string, MeshBuilder, Material[], Vector3, GameObject> part)
        {
            var mats = GunMats();
            var gun = Forge.Child(viewModel, "Vesper");
            var mb = new MeshBuilder();
            mb.Seed(0.31f);
            mb.color = new Color(0.35f, 1f, 0.2f, 0f);

            // ---- Gehäuseoberteil (gefräster Stahl)
            Box(mb, MSteel, 0, 0.018f, 0.05f, 0.05f, 0.05f, 0.31f, 0.007f);
            Box(mb, MSteel, 0, 0.03f, -0.075f, 0.046f, 0.03f, 0.07f, 0.006f);                       // hinterer Aufsatz
            Box(mb, MSteel, 0, 0.047f, 0.11f, 0.024f, 0.01f, 0.52f, 0.002f);                         // Schienenbett
            for (float z = -0.142f; z < 0.365f; z += 0.0101f) Box(mb, MRubber, 0, 0.0548f, z, 0.0212f, 0.0062f, 0.0052f);  // Schienenzähne, matt eloxiert (spiegeln beim Zielen sonst den Himmel)
            // Klappkimme am hinteren Schienenende: Sockel, zwei Schutzbacken, Lochblende
            Box(mb, MRubber, 0, 0.0605f, -0.128f, 0.024f, 0.006f, 0.022f, 0.0015f);
            Box(mb, MRubber, -0.0095f, 0.0705f, -0.128f, 0.004f, 0.016f, 0.012f, 0.0012f);
            Box(mb, MRubber, 0.0095f, 0.0705f, -0.128f, 0.004f, 0.016f, 0.012f, 0.0012f);
            Box(mb, MRubber, -0.0045f, 0.0685f, -0.128f, 0.005f, 0.011f, 0.003f);
            Box(mb, MRubber, 0.0045f, 0.0685f, -0.128f, 0.005f, 0.011f, 0.003f);
            Box(mb, MRubber, 0, 0.0755f, -0.128f, 0.014f, 0.003f, 0.003f);
            CylX(mb, MBare, -0.0128f, 0.0128f, 0.0635f, -0.128f, 0.0022f, 8);
            Box(mb, MSteel, 0.0265f, 0.021f, -0.004f, 0.007f, 0.018f, 0.016f, 0.002f);               // Hülsenabweiser
            Box(mb, MSteel, 0.0262f, 0.008f, 0.04f, 0.003f, 0.012f, 0.066f, 0.001f);                 // Staubschutzklappe
            Box(mb, MVoid, 0.0252f, 0.023f, 0.04f, 0.0012f, 0.017f, 0.062f);                         // Auswurffenster
            CylZ(mb, MBare, 0.0185f, 0.023f, 0.012f, 0.068f, 0.0085f, 0.0085f, 10);                  // Verschluss im Fenster
            Box(mb, MSteel, 0, 0.0435f, -0.107f, 0.05f, 0.008f, 0.022f, 0.002f);                     // Spannschieber
            Box(mb, MSteel, -0.027f, 0.0435f, -0.1f, 0.006f, 0.007f, 0.012f, 0.001f);                // Raste
            mb.Push(); mb.Translate(0.024f, 0.012f, -0.062f); mb.Rotate(0, 38f, 0);
            CylZ(mb, MSteel, 0, 0, 0, 0.022f, 0.006f, 0.006f, 10);                                    // Schließhilfe
            mb.Pop();
            // Kühlschlitze hinten am Gehäuse
            for (int i = 0; i < 4; i++) Box(mb, MVoid, -0.0252f, 0.03f, -0.058f - i * 0.011f, 0.0012f, 0.014f, 0.004f);
            for (int i = 0; i < 4; i++) Box(mb, MVoid, 0.0252f, 0.03f, -0.058f - i * 0.011f, 0.0012f, 0.014f, 0.004f);
            // Seriennummernfeld und Kante
            Box(mb, MBare, -0.0252f, 0.004f, 0.105f, 0.0008f, 0.008f, 0.028f);
            Box(mb, MAccent, -0.0254f, 0.036f, 0.14f, 0.0008f, 0.004f, 0.05f);

            // ---- Gehäuseunterteil (Kunststoff)
            Box(mb, MPoly, 0, -0.016f, 0.03f, 0.044f, 0.04f, 0.22f, 0.006f);
            Box(mb, MPoly, 0, -0.036f, 0.1f, 0.04f, 0.05f, 0.072f, 0.005f);                          // Magazinschacht
            Box(mb, MPoly, 0, -0.063f, 0.1f, 0.047f, 0.008f, 0.078f, 0.003f);                        // Schachttrichter
            Box(mb, MPoly, 0, -0.0625f, 0.012f, 0.012f, 0.004f, 0.072f, 0.0015f);                    // Abzugsbügel unten
            Box(mb, MPoly, 0, -0.049f, 0.049f, 0.012f, 0.03f, 0.005f, 0.0015f);                      // Abzugsbügel vorn
            mb.Push(); mb.Translate(0, -0.04f, 0.012f); mb.Rotate(14f, 0, 0);
            Box(mb, MBare, 0, 0, 0, 0.0062f, 0.02f, 0.005f, 0.0015f);                                // Abzug
            Box(mb, MBare, 0, -0.011f, 0.003f, 0.0062f, 0.006f, 0.008f, 0.0015f);
            mb.Pop();
            // Bedienelemente
            CylX(mb, MBare, -0.0245f, -0.022f, -0.004f, -0.022f, 0.0062f);                            // Feuerwahl links
            mb.Push(); mb.Translate(-0.0255f, -0.004f, -0.022f); mb.Rotate(-30f, 0, 0);
            Box(mb, MSteel, 0, 0, 0.008f, 0.003f, 0.005f, 0.018f, 0.001f);
            mb.Pop();
            CylX(mb, MBare, 0.022f, 0.0252f, -0.018f, 0.064f, 0.005f);                                // Magazinhalter rechts
            Box(mb, MSteel, -0.0235f, -0.004f, 0.062f, 0.004f, 0.022f, 0.012f, 0.0015f);              // Verschlussfang links
            foreach (float pz in new[] { -0.05f, 0.135f })
            {
                CylX(mb, MBare, -0.0228f, 0.0228f, -0.012f, pz, 0.0038f, 8);                          // Gehäusestifte
            }
            CylX(mb, MBare, -0.0228f, 0.0228f, -0.028f, 0.02f, 0.0028f, 8);
            CylX(mb, MBare, -0.0228f, 0.0228f, -0.02f, -0.004f, 0.0028f, 8);

            // ---- Griff
            mb.Push(); mb.Translate(0, -0.084f, -0.04f); mb.Rotate(-17f, 0, 0);
            Box(mb, MPoly, 0, 0, 0, 0.034f, 0.106f, 0.044f, 0.009f);
            Box(mb, MRubber, -0.0172f, -0.004f, 0, 0.003f, 0.078f, 0.03f, 0.001f);
            Box(mb, MRubber, 0.0172f, -0.004f, 0, 0.003f, 0.078f, 0.03f, 0.001f);
            for (int i = 0; i < 3; i++) Box(mb, MRubber, 0, 0.02f - i * 0.026f, 0.0225f, 0.03f, 0.016f, 0.004f, 0.0018f);   // Fingermulden vorn
            for (int i = 0; i < 6; i++) Box(mb, MRubber, 0, 0.036f - i * 0.013f, -0.0225f, 0.028f, 0.006f, 0.003f, 0.001f);  // Rippen hinten
            Box(mb, MPoly, 0, -0.057f, 0, 0.037f, 0.008f, 0.049f, 0.003f);
            Box(mb, MAccent, 0, -0.0615f, 0, 0.03f, 0.0018f, 0.04f);
            mb.Pop();
            Box(mb, MPoly, 0, -0.03f, -0.064f, 0.03f, 0.022f, 0.032f, 0.007f);                       // Daumenauflage

            // ---- Schaft
            CylZ(mb, MSteel, 0, 0.01f, -0.275f, -0.1f, 0.0165f, 0.0165f, 14);
            CylZ(mb, MSteel, 0, 0.01f, -0.112f, -0.098f, 0.021f, 0.021f, 14);                         // Kontermutter
            Box(mb, MPoly, 0, 0.008f, -0.2f, 0.037f, 0.046f, 0.15f, 0.009f);
            mb.Push(); mb.Translate(0, -0.036f, -0.215f); mb.Rotate(-14f, 0, 0);
            Box(mb, MPoly, 0, 0, 0, 0.024f, 0.016f, 0.125f, 0.005f);
            mb.Pop();
            Box(mb, MPoly, 0, 0.035f, -0.19f, 0.03f, 0.012f, 0.112f, 0.005f);                        // Wangenauflage
            Box(mb, MRubber, 0, 0.0418f, -0.19f, 0.024f, 0.002f, 0.1f, 0.0008f);
            Box(mb, MRubber, 0, -0.012f, -0.284f, 0.041f, 0.118f, 0.018f, 0.008f);                   // Schaftkappe
            for (int i = 0; i < 7; i++) Box(mb, MRubber, 0, 0.034f - i * 0.0155f, -0.2935f, 0.034f, 0.006f, 0.003f, 0.001f);
            Box(mb, MVoid, 0.0188f, 0.006f, -0.215f, 0.001f, 0.022f, 0.06f);                         // Aussparungen
            Box(mb, MVoid, -0.0188f, 0.006f, -0.215f, 0.001f, 0.022f, 0.06f);
            mb.Sub(MBare);
            mb.Tube(new List<Vector3> { new Vector3(0.019f, -0.02f, -0.262f), new Vector3(0.027f, -0.03f, -0.262f), new Vector3(0.027f, -0.044f, -0.262f), new Vector3(0.019f, -0.052f, -0.262f) }, 0.0022f, 6, null, false);   // Riemenöse

            // ---- Handschutz: Achtkantrohr mit Schlitzen
            CylZ(mb, MSteel, 0, 0.008f, 0.2f, 0.4f, 0.0325f, 0.0325f, 8, true, 22.5f);
            for (int side = 0; side < 8; side++)
            {
                if (side == 2) continue;                                     // oben sitzt die Schiene
                float a = side * 45f;
                mb.Push(); mb.Translate(0, 0.008f, 0); mb.Rotate(0, 0, a);
                for (int k = 0; k < 4; k++) Box(mb, MVoid, 0.0302f, 0, 0.228f + k * 0.045f, 0.0012f, 0.009f, 0.03f);
                mb.Pop();
            }
            CylZ(mb, MAccent, 0, 0.008f, 0.39f, 0.398f, 0.0338f, 0.0338f, 8, true, 22.5f);
            CylZ(mb, MSteel, 0, 0.008f, 0.398f, 0.406f, 0.03f, 0.027f, 8, true, 22.5f);
            Box(mb, MPoly, 0, -0.032f, 0.27f, 0.022f, 0.014f, 0.055f, 0.005f);                       // Handanschlag
            Box(mb, MRubber, 0, -0.0395f, 0.27f, 0.018f, 0.002f, 0.045f);
            // Lampenmodul rechts mit Kabel
            CylZ(mb, MSteel, 0.045f, 0.014f, 0.3f, 0.372f, 0.0125f, 0.0125f, 12);
            CylZ(mb, MSteel, 0.045f, 0.014f, 0.372f, 0.386f, 0.0145f, 0.0145f, 12);
            CylZ(mb, MVoid, 0.045f, 0.014f, 0.386f, 0.3865f, 0.0118f, 0.0118f, 12);
            Box(mb, MSteel, 0.035f, 0.014f, 0.33f, 0.012f, 0.012f, 0.03f, 0.002f);
            mb.Sub(MRubber);
            mb.Tube(new List<Vector3> { new Vector3(0.045f, 0.014f, 0.3f), new Vector3(0.043f, 0.02f, 0.26f), new Vector3(0.031f, 0.036f, 0.215f), new Vector3(0.027f, 0.034f, 0.17f) }, 0.0022f, 6, null, false);

            // ---- Lauf, Gasblock, Mündungsbremse
            CylZ(mb, MSteel, 0, 0.01f, 0.4f, 0.605f, 0.0108f, 0.0098f, 14);
            Box(mb, MSteel, 0, 0.022f, 0.43f, 0.022f, 0.03f, 0.024f, 0.003f);
            CylZ(mb, MSteel, 0, 0.034f, 0.405f, 0.43f, 0.0055f, 0.0055f, 8);
            CylZ(mb, MSteel, 0, 0.01f, 0.598f, 0.612f, 0.014f, 0.014f, 14);
            CylZ(mb, MSteel, 0, 0.01f, 0.612f, 0.658f, 0.0168f, 0.0168f, 14);
            CylZ(mb, MVoid, 0, 0.01f, 0.658f, 0.6585f, 0.0075f, 0.0075f, 12);
            for (int i = 0; i < 3; i++)
            {
                Box(mb, MVoid, 0.0162f, 0.01f, 0.622f + i * 0.012f, 0.0015f, 0.012f, 0.006f);
                Box(mb, MVoid, -0.0162f, 0.01f, 0.622f + i * 0.012f, 0.0015f, 0.012f, 0.006f);
                Box(mb, MVoid, 0, 0.0262f, 0.622f + i * 0.012f, 0.012f, 0.0015f, 0.006f);
            }
            // Korn (klappbar, aufgestellt)
            Box(mb, MSteel, 0, 0.062f, 0.345f, 0.02f, 0.008f, 0.022f, 0.002f);
            Box(mb, MSteel, -0.008f, 0.076f, 0.345f, 0.003f, 0.022f, 0.008f, 0.001f);
            Box(mb, MSteel, 0.008f, 0.076f, 0.345f, 0.003f, 0.022f, 0.008f, 0.001f);
            Box(mb, MBare, 0, 0.074f, 0.345f, 0.0016f, 0.018f, 0.0016f);

            // ---- Holovisier
            Box(mb, MSteel, 0, 0.064f, 0.04f, 0.032f, 0.011f, 0.056f, 0.002f);                       // Montage
            CylX(mb, MBare, -0.021f, -0.016f, 0.064f, 0.028f, 0.005f, 8);                              // Klemmschrauben
            CylX(mb, MBare, -0.021f, -0.016f, 0.064f, 0.052f, 0.005f, 8);
            Box(mb, MSteel, 0, 0.076f, 0.018f, 0.032f, 0.016f, 0.018f, 0.003f);                      // Senderkasten
            Box(mb, MSteel, -0.0215f, 0.094f, 0.042f, 0.0035f, 0.05f, 0.036f, 0.0015f);
            Box(mb, MSteel, 0.0215f, 0.094f, 0.042f, 0.0035f, 0.05f, 0.036f, 0.0015f);
            Box(mb, MSteel, 0, 0.1195f, 0.042f, 0.0465f, 0.0035f, 0.036f, 0.0015f);
            Box(mb, MSteel, 0, 0.1225f, 0.036f, 0.03f, 0.003f, 0.02f, 0.001f);                       // Sonnendach
            CylX(mb, MBare, 0.0232f, 0.031f, 0.078f, 0.03f, 0.0058f, 10);                              // Helligkeitsrad
            Box(mb, MRubber, -0.0236f, 0.086f, 0.03f, 0.0016f, 0.006f, 0.006f);                      // Tasten
            Box(mb, MRubber, -0.0236f, 0.086f, 0.042f, 0.0016f, 0.006f, 0.006f);

            // Munitionsanzeige und Visierpunkt als eigene Objekte (leuchten)
            var glow = new MeshBuilder();
            glow.Box(new Vector3(-0.0262f, 0.018f, 0.06f), new Vector3(0.0016f, 0.01f, 0.1f));
            var dot = new MeshBuilder();
            dot.Sphere(new Vector3(0, 0.094f, 0.045f), Vector3.one * 0.002f, 8, 6);
            Box(mb, MVoid, -0.0256f, 0.018f, 0.06f, 0.001f, 0.014f, 0.106f);                         // Rahmen der Anzeige

            part(gun.transform, "Gehaeuse", mb, mats, Vector3.zero);
            var glowGo = part(gun.transform, "Anzeige", glow, new[] { Forge.LoadMat("WaffeGlut") }, Vector3.zero);
            part(gun.transform, "Visierpunkt", dot, new[] { Forge.LoadMat("VisierPunkt") }, Vector3.zero);
            // Visierscheibe
            var lens = new MeshBuilder();
            lens.Quad(new Vector3(-0.0195f, 0.071f, 0.052f), new Vector3(-0.0195f, 0.1175f, 0.052f), new Vector3(0.0195f, 0.1175f, 0.052f), new Vector3(0.0195f, 0.071f, 0.052f));
            lens.Quad(new Vector3(0.0195f, 0.071f, 0.052f), new Vector3(0.0195f, 0.1175f, 0.052f), new Vector3(-0.0195f, 0.1175f, 0.052f), new Vector3(-0.0195f, 0.071f, 0.052f));
            part(gun.transform, "Visierglas", lens, new[] { Forge.LoadMat("Visierglas") }, Vector3.zero);

            // ---- Magazin (gebogen, mit Rippen und Bodenplatte)
            var mag = new MeshBuilder();
            mag.Seed(0.8f);
            mag.color = new Color(0.4f, 1f, 0.3f, 0f);
            mag.Push(); mag.Rotate(8f, 0, 0);
            for (int i = 0; i < 3; i++)
            {
                mag.Push(); mag.Translate(0, -0.03f - i * 0.04f, i * i * 0.0035f); mag.Rotate(-i * 5f, 0, 0);
                Box(mag, MPoly, 0, 0, 0, 0.03f, 0.048f, 0.057f, 0.005f);
                for (int k = 0; k < 3; k++)
                {
                    Box(mag, MPoly, -0.0155f, 0.012f - k * 0.012f, 0, 0.0016f, 0.004f, 0.046f, 0.0006f);
                    Box(mag, MPoly, 0.0155f, 0.012f - k * 0.012f, 0, 0.0016f, 0.004f, 0.046f, 0.0006f);
                }
                mag.Pop();
            }
            mag.Push(); mag.Translate(0, -0.136f, 0.018f); mag.Rotate(-12f, 0, 0);
            Box(mag, MRubber, 0, 0, 0, 0.034f, 0.014f, 0.062f, 0.004f);
            Box(mag, MAccent, 0, -0.0078f, 0, 0.026f, 0.0016f, 0.05f);
            mag.Pop();
            mag.Pop();
            var magGo = part(gun.transform, "Magazin", mag, mats, new Vector3(0, -0.035f, 0.1f));

            var muzzle = Forge.Child(gun.transform, "Muendung", new Vector3(0, 0.01f, 0.66f));
            var ejector = Forge.Child(gun.transform, "Auswurf", new Vector3(0.03f, 0.03f, 0.03f), Quaternion.Euler(-25f, 70f, 0f));
            var gripR = Forge.Child(gun.transform, "GriffRechts", new Vector3(0.012f, -0.075f, -0.07f), Quaternion.Euler(-12f, -6f, -78f));
            var gripL = Forge.Child(gun.transform, "GriffLinks", new Vector3(-0.004f, -0.058f, 0.24f), Quaternion.Euler(8f, 62f, 168f));
            var lightGo = Forge.Child(muzzle.transform, "Blitzlicht", new Vector3(0, 0, 0.1f));
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.74f, 0.42f); light.range = 9f; light.intensity = 0f; light.enabled = false;
            light.shadows = LightShadows.None;

            arsenal.gun = gun.transform;
            arsenal.muzzle = muzzle.transform;
            arsenal.magazine = magGo.transform;
            arsenal.ejector = ejector.transform;
            arsenal.gripRight = gripR.transform;
            arsenal.gripLeft = gripL.transform;
            arsenal.ammoGlow = glowGo.GetComponent<Renderer>();
            arsenal.muzzleLight = light;
        }

        // ------------------------------------------------------------------ Arme und Hände

        const int HGlove = 0, HPlate = 1, HAccent = 2, HGlow = 3, HFabric = 4, HRubber = 5;

        static Material[] SuitMats() => new[]
        {
            Forge.LoadMat("Handschuh"), Forge.LoadMat("AnzugPlatte"), Forge.LoadMat("AnzugAkzent"), Forge.LoadMat("WaffeGlut"), Forge.LoadMat("Anzug"), Forge.LoadMat("WaffeGummi")
        };

        /// <summary>Fingerglied: sich verjüngende Walze mit Gelenkkugel am Ansatz und gepolstertem Rücken.</summary>
        static MeshBuilder Segment(float length, float r0, float r1, bool tip, bool pad)
        {
            var mb = new MeshBuilder();
            mb.color = new Color(0f, 1f, 0.3f, 0f);
            mb.Sub(HGlove);
            mb.Sphere(Vector3.zero, new Vector3(r0 * 1.06f, r0 * 1.06f, r0 * 1.06f), 10, 6);
            mb.Push(); mb.Rotate(90f, 0, 0);
            mb.Cylinder(Vector3.zero, r0, r1, length, 10, false, false);
            mb.Pop();
            if (tip) mb.Sphere(new Vector3(0, 0, length), new Vector3(r1, r1, r1 * 1.25f), 10, 6);
            if (pad)
            {
                mb.Sub(HPlate);
                mb.Box(new Vector3(0, r0 * 0.92f, length * 0.5f), new Vector3(r0 * 1.5f, r0 * 0.45f, length * 0.62f), r0 * 0.14f);
            }
            return mb;
        }

        public static void BuildArm(Transform viewModel, PlayerHands.Arm arm, bool right, System.Func<Transform, string, MeshBuilder, Material[], Vector3, GameObject> part)
        {
            float s = right ? 1f : -1f;
            string side = right ? "Rechts" : "Links";
            var suit = SuitMats();
            var armRoot = Forge.Child(viewModel, "Arm" + side);

            // ---- Unterarm: entlang +Z vom Ellbogen zum Handgelenk
            var fa = new MeshBuilder();
            fa.Seed(right ? 0.2f : 0.7f);
            fa.color = new Color(0.1f, 1f, 0.3f, 0f);
            fa.Sub(HFabric);
            fa.Push(); fa.Rotate(90f, 0, 0);
            fa.Cylinder(new Vector3(0, -0.1f, 0), 0.052f, 0.048f, 0.1f, 14, true, false);
            fa.Cylinder(Vector3.zero, 0.048f, 0.036f, 0.33f, 14, false, false);
            fa.Sub(HRubber);
            fa.Cylinder(new Vector3(0, 0.3f, 0), 0.0375f, 0.0385f, 0.012f, 14);                      // Manschette aus drei Ringen
            fa.Cylinder(new Vector3(0, 0.316f, 0), 0.039f, 0.039f, 0.012f, 14);
            fa.Cylinder(new Vector3(0, 0.332f, 0), 0.0395f, 0.037f, 0.016f, 14);
            // Gurte um den Ärmel
            fa.Cylinder(new Vector3(0, 0.06f, 0), 0.0475f, 0.0468f, 0.014f, 14, false, false);
            fa.Cylinder(new Vector3(0, 0.235f, 0), 0.0412f, 0.0405f, 0.012f, 14, false, false);
            fa.Pop();
            fa.Box(new Vector3(s * 0.046f, 0, 0.067f), new Vector3(0.008f, 0.02f, 0.02f), 0.002f);                // Gurtschnallen
            fa.Box(new Vector3(s * 0.041f, 0, 0.241f), new Vector3(0.007f, 0.018f, 0.018f), 0.002f);
            fa.Sub(HPlate);
            fa.Wear(0.25f);
            fa.Box(new Vector3(0, 0.037f, 0.165f), new Vector3(0.06f, 0.02f, 0.2f), 0.008f);                      // Rückenplatte
            fa.Box(new Vector3(0, 0.049f, 0.165f), new Vector3(0.044f, 0.006f, 0.16f), 0.002f);
            fa.Box(new Vector3(s * 0.041f, 0.004f, 0.15f), new Vector3(0.018f, 0.052f, 0.16f), 0.006f);           // Seitenplatte
            fa.Box(new Vector3(0, 0.034f, 0.008f), new Vector3(0.07f, 0.024f, 0.07f), 0.01f);                     // Ellbogenschale
            fa.Wear(0f);
            fa.Sub(HAccent);
            fa.Box(new Vector3(0, 0.041f, 0.274f), new Vector3(0.062f, 0.02f, 0.012f), 0.003f);
            fa.Box(new Vector3(s * 0.0505f, 0.004f, 0.15f), new Vector3(0.002f, 0.012f, 0.1f));
            // Schrauben der Platten
            fa.Sub(HRubber);
            foreach (float bz in new[] { 0.08f, 0.25f })
                foreach (float bx in new[] { -0.022f, 0.022f })
                {
                    fa.Push(); fa.Translate(bx, 0.047f, bz);
                    fa.Cylinder(Vector3.zero, 0.0035f, 0.0035f, 0.0035f, 8);
                    fa.Pop();
                }
            // Schlauch vom Ellbogen zur Manschette
            fa.Tube(new List<Vector3> { new Vector3(-s * 0.03f, 0.03f, 0.0f), new Vector3(-s * 0.046f, 0.022f, 0.08f), new Vector3(-s * 0.042f, 0.018f, 0.2f), new Vector3(-s * 0.03f, 0.022f, 0.3f) }, 0.0045f, 6, null, false);
            if (!right)
            {
                // Anzeige am linken Unterarm: Gehäuse, Rahmen, Leuchtfläche
                fa.Sub(HRubber);
                fa.Box(new Vector3(0, 0.0525f, 0.16f), new Vector3(0.046f, 0.006f, 0.088f), 0.002f);
                fa.Sub(HGlow);
                fa.Box(new Vector3(0, 0.0558f, 0.16f), new Vector3(0.036f, 0.0012f, 0.072f));
            }
            var forearm = part(armRoot.transform, "Unterarm", fa, suit, Vector3.zero);

            // ---- Hand
            var hand = Forge.Child(armRoot.transform, "Hand");
            var palm = new MeshBuilder();
            palm.Seed(right ? 0.4f : 0.9f);
            palm.color = new Color(0f, 1f, 0.3f, 0f);
            palm.Sub(HGlove);
            palm.Box(new Vector3(0, 0, 0.05f), new Vector3(0.086f, 0.03f, 0.098f), 0.011f);
            palm.Box(new Vector3(0, -0.002f, -0.008f), new Vector3(0.068f, 0.04f, 0.04f), 0.014f);                // Handwurzel
            palm.Box(new Vector3(s * 0.03f, -0.012f, 0.024f), new Vector3(0.034f, 0.026f, 0.05f), 0.011f);        // Daumenballen
            palm.Sub(HRubber);
            palm.Box(new Vector3(0, -0.0158f, 0.056f), new Vector3(0.07f, 0.004f, 0.07f), 0.0015f);               // Griffpolster innen
            palm.Sub(HPlate);
            palm.Box(new Vector3(0, 0.0185f, 0.048f), new Vector3(0.072f, 0.012f, 0.066f), 0.004f);               // Handrücken
            palm.Sub(HAccent);
            palm.Box(new Vector3(0, 0.0252f, 0.048f), new Vector3(0.028f, 0.0018f, 0.05f));
            palm.Sub(HPlate);
            for (int k = 0; k < 4; k++) palm.Box(new Vector3(-0.031f + k * 0.0207f, 0.019f, 0.096f), new Vector3(0.0175f, 0.013f, 0.016f), 0.004f); // Knöchelschutz
            part(hand.transform, "Flaeche " + side, palm, suit, Vector3.zero);

            // Fingerlängen: Zeige-, Mittel-, Ring-, kleiner Finger
            float[] l1 = { 0.04f, 0.044f, 0.041f, 0.032f }, l2 = { 0.025f, 0.029f, 0.027f, 0.02f }, l3 = { 0.022f, 0.023f, 0.022f, 0.02f };
            float[] rad = { 0.0096f, 0.0098f, 0.0094f, 0.0084f };
            arm.fingerRoots = new Transform[4];
            arm.fingerTips = new Transform[4];
            arm.fingerEnds = new Transform[4];
            for (int k = 0; k < 4; k++)
            {
                int f = right ? k : 3 - k;                      // Zeigefinger liegt beim Daumen
                float x = -0.031f + k * 0.0207f;
                var root = Forge.Child(hand.transform, "Finger " + k, new Vector3(x, 0f, 0.1f));
                part(root.transform, $"Glied {side} {k} A", Segment(l1[f], rad[f], rad[f] * 0.92f, false, true), suit, Vector3.zero);
                var mid = Forge.Child(root.transform, "Mitte", new Vector3(0, 0, l1[f]));
                part(mid.transform, $"Glied {side} {k} B", Segment(l2[f], rad[f] * 0.92f, rad[f] * 0.84f, false, true), suit, Vector3.zero);
                var end = Forge.Child(mid.transform, "Spitze", new Vector3(0, 0, l2[f]));
                part(end.transform, $"Glied {side} {k} C", Segment(l3[f], rad[f] * 0.84f, rad[f] * 0.7f, true, false), suit, Vector3.zero);
                arm.fingerRoots[k] = root.transform;
                arm.fingerTips[k] = mid.transform;
                arm.fingerEnds[k] = end.transform;
            }
            var thumb = Forge.Child(hand.transform, "Daumen", new Vector3(s * 0.044f, -0.008f, 0.03f), Quaternion.Euler(0, s * 40f, 0));
            part(thumb.transform, $"Glied {side} Daumen A", Segment(0.036f, 0.0112f, 0.0102f, false, true), suit, Vector3.zero);
            var thumbTip = Forge.Child(thumb.transform, "Spitze", new Vector3(0, 0, 0.036f), Quaternion.Euler(12f, 0, 0));
            part(thumbTip.transform, $"Glied {side} Daumen B", Segment(0.03f, 0.0102f, 0.0088f, true, false), suit, Vector3.zero);

            arm.hand = hand.transform;
            arm.forearm = forearm.transform;
            arm.thumb = thumb.transform;
            arm.elbowLocal = right ? new Vector3(0.34f, -0.46f, -0.06f) : new Vector3(-0.3f, -0.52f, 0.02f);
        }
    }
}
