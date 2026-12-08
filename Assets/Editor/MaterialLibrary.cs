using UnityEditor;
using UnityEngine;

namespace Y2555.EditorTools
{
    /// <summary>Alle Materialien des Spiels, zentral definiert.</summary>
    public static class MaterialLibrary
    {
        static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        static Material Structure(string name, Color baseCol, Color second, float metallic, float smooth, float rust, float moss, float dirt, float panel, float panelStrength, bool objectSpace = false, float detailScale = 0.35f, float bump = 0.6f)
        {
            return Forge.Mat(name, "Y2555/Structure", m =>
            {
                m.SetColor("_BaseColor", baseCol);
                m.SetColor("_SecondColor", second);
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_RustAmount", rust);
                m.SetFloat("_MossAmount", moss);
                m.SetFloat("_DirtAmount", dirt);
                m.SetFloat("_PanelSize", panel);
                m.SetFloat("_PanelStrength", panelStrength);
                m.SetFloat("_DetailScale", detailScale);
                m.SetFloat("_BumpStrength", bump);
                m.SetFloat("_ObjectSpace", objectSpace ? 1f : 0f);
                if (objectSpace) m.EnableKeyword("_OBJECT_SPACE"); else m.DisableKeyword("_OBJECT_SPACE");
                m.SetColor("_EmissionColor", Color.black);
                m.SetFloat("_PbrTex", 0f);
                m.DisableKeyword("_PBR_TEX");
            });
        }

        /// <summary>Werkstoff aus einem echten PBR-Satz (siehe PbrForge). tint färbt die Textur auf die gewünschte Grundfarbe um.</summary>
        static Material Pbr(string name, string set, Color tint, float tintAmount, float tile, float metal = 1f, float smooth = 1f,
            float rust = 0f, float moss = 0f, float dirt = 0.3f, bool objectSpace = false, float normal = 1f, float puddles = 0f,
            bool paintOnly = false, float panel = 0f, float panelSize = 2f, Color? second = null, bool cutout = false, float bump = 0.6f, float detailScale = 0.35f, float edge = 0f)
        {
            var s = PbrForge.Load(set);
            var rustSet = PbrForge.Load("RostA");
            var mossSet = PbrForge.Load("Moos");
            return Forge.Mat(name, cutout ? "Y2555/StructureCutout" : "Y2555/Structure", m =>
            {
                m.SetTexture("_MainTex", s.albedo);
                m.SetTexture("_NormalTex", s.normal);
                m.SetTexture("_MaskTex", s.mask);
                m.SetTexture("_RustTex", rustSet.albedo);
                m.SetTexture("_MossTex", mossSet.albedo);
                m.SetColor("_TexMean", s.mean.gamma);
                m.SetColor("_MossColor", new Color(0.74f, 0.76f, 0.6f));
                m.SetFloat("_PbrTex", 1f);
                m.EnableKeyword("_PBR_TEX");
                m.SetColor("_BaseColor", tint);
                m.SetColor("_SecondColor", second ?? tint);
                m.SetFloat("_TexTint", tintAmount);
                m.SetFloat("_PaintOnly", paintOnly ? 1f : 0f);
                m.SetFloat("_Tile", tile);
                m.SetFloat("_NormalStrength", normal);
                m.SetFloat("_Metallic", metal);
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_RustAmount", rust);
                m.SetFloat("_MossAmount", moss);
                m.SetFloat("_DirtAmount", dirt);
                m.SetFloat("_PanelSize", panelSize);
                m.SetFloat("_PanelStrength", panel);
                m.SetFloat("_DetailScale", objectSpace ? 1.6f : detailScale);
                m.SetFloat("_BumpStrength", bump);
                m.SetFloat("_Puddles", puddles);
                m.SetFloat("_EdgeMetal", edge);
                m.SetFloat("_ObjectSpace", objectSpace ? 1f : 0f);
                if (objectSpace) m.EnableKeyword("_OBJECT_SPACE"); else m.DisableKeyword("_OBJECT_SPACE");
                m.SetColor("_EmissionColor", Color.black);
                m.SetFloat("_Glitch", 0f);
            });
        }

        static Material Glow(string name, Color color, float intensity, float rim = 1.2f, float pulse = 0f, float flicker = 0f, float pulseSpeed = 2f)
        {
            return Forge.Mat(name, "Y2555/Glow", m =>
            {
                m.SetColor("_Color", color);
                m.SetFloat("_Intensity", intensity);
                m.SetFloat("_Rim", rim);
                m.SetFloat("_Pulse", pulse);
                m.SetFloat("_Flicker", flicker);
                m.SetFloat("_PulseSpeed", pulseSpeed);
            });
        }

        static Material Facade(string name, string wallSet, float wallTile, Color wall, Color wall2, Color glass, float growth, float broken, float lit, float neon, Color neonColor, float style, Color? frame = null)
        {
            var ws = PbrForge.Load(wallSet);
            var leak = PbrForge.Load("Laufspur1");
            return Forge.Mat(name, "Y2555/Facade", m =>
            {
                m.SetColor("_WallColor", wall);
                m.SetColor("_WallColor2", wall2);
                m.SetColor("_GlassColor", glass);
                m.SetColor("_MossColor", new Color(0.82f, 0.86f, 0.76f));
                m.SetColor("_FrameColor", frame ?? new Color(0.16f, 0.17f, 0.18f));
                m.SetFloat("_Growth", growth);
                m.SetFloat("_Broken", broken);
                m.SetFloat("_Lit", lit);
                m.SetFloat("_Neon", neon);
                m.SetColor("_NeonColor", neonColor);
                m.SetFloat("_Style", style);
                m.SetTexture("_WallTex", ws.albedo);
                m.SetTexture("_WallNormal", ws.normal);
                m.SetTexture("_WallMask", ws.mask);
                m.SetColor("_WallMean", ws.mean.gamma);
                m.SetFloat("_WallTile", wallTile);
                m.SetFloat("_WallTint", 0.75f);
                m.SetTexture("_LeakTex", leak.albedo);
                m.SetTexture("_IvyTex", Forge.LoadTex("Efeuwand"));
                m.SetTexture("_IvyNormal", Forge.LoadTex("Efeuwand_N"));
            });
        }

        static Material Foliage(string name, string texture, Color dark, Color light, Color variation, float wind, float translucency, bool cards = true, Color? emission = null)
        {
            return Forge.Mat(name, "Y2555/Foliage", m =>
            {
                if (texture != null) m.SetTexture("_MainTex", Forge.LoadTex(texture));
                m.SetColor("_ColorDark", dark);
                m.SetColor("_ColorLight", light);
                m.SetColor("_ColorVar", variation);
                m.SetFloat("_WindAmount", wind);
                m.SetFloat("_Translucency", translucency);
                m.SetFloat("_AlphaTest", cards ? 1f : 0f);
                if (cards) m.EnableKeyword("_ALPHATEST"); else m.DisableKeyword("_ALPHATEST");
                m.SetColor("_EmissionColor", emission ?? Color.black);
                m.SetFloat("_Photo", 0f);
                m.SetFloat("_TreeSway", 0f);
                m.renderQueue = cards ? 2450 : 2000;
            });
        }

        /// <summary>Laub aus gescannten Blättern (Atlas aus FoliageAtlasForge oder gebackene Baumbilder).</summary>
        static Material Leaf(string name, string atlas, Color tint, Color variation, float wind, float translucency, float spherical = 0.5f, float sway = 0f, float smooth = 0.32f, float cutoff = 0.38f)
        {
            return Forge.Mat(name, "Y2555/Foliage", m =>
            {
                m.SetTexture("_MainTex", Forge.LoadTex(atlas));
                m.SetTexture("_NormalTex", Forge.LoadTex(atlas + "_N"));
                m.SetColor("_Tint", tint);
                m.SetColor("_ColorVar", variation);
                m.SetFloat("_Photo", 1f);
                m.SetFloat("_Spherical", spherical);
                m.SetFloat("_NormalStrength", 1f);
                m.SetFloat("_TreeSway", sway);
                m.SetFloat("_WindAmount", wind);
                m.SetFloat("_Translucency", translucency);
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_Cutoff", cutoff);
                m.SetFloat("_AlphaTest", 1f);
                m.EnableKeyword("_ALPHATEST");
                m.SetFloat("_TexStrength", 0f);
                m.SetColor("_EmissionColor", Color.black);
                m.renderQueue = 2450;
            });
        }

        static Material Bark(string name, string set, Color tint, float moss, float tileU, float tileV, float sway = 1f)
        {
            var s = PbrForge.Load(set);
            var mossSet = PbrForge.Load("Moos");
            return Forge.Mat(name, "Y2555/Bark", m =>
            {
                m.SetTexture("_MainTex", s.albedo);
                m.SetTexture("_NormalTex", s.normal);
                m.SetTexture("_MaskTex", s.mask);
                m.SetTexture("_MossTex", mossSet.albedo);
                m.mainTextureScale = new Vector2(tileU, tileV);
                m.SetColor("_Tint", tint);
                m.SetColor("_MossColor", new Color(0.7f, 0.74f, 0.56f));
                m.SetFloat("_MossAmount", moss);
                m.SetFloat("_NormalStrength", 1.3f);
                m.SetFloat("_WindAmount", 1f);
                m.SetFloat("_TreeSway", sway);
                m.SetFloat("_Smoothness", 1f);
            });
        }

        /// <summary>Material der Fernstufe; braucht den gebackenen Atlas der Baumbilder.</summary>
        public static void BuildTreeFar()
        {
            Leaf("Baumbild", "Baumbilder", new Color(0.8f, 0.8f, 0.8f), new Color(0.56f, 0.5f, 0.34f), 0f, 0.5f, 1f, 0f, 0.2f, 0.4f);
        }

        static readonly Color LeafVar = new Color(0.62f, 0.52f, 0.3f);

        [MenuItem("Y2555/Materialien erzeugen")]
        public static void BuildAll()
        {
            PbrForge.ImportAll();
            Forge.Mat("Himmel", "Y2555/Sky");

            // Werkstoffe der Welt
            Pbr("Stahl", "BlechNieten", Hex("7c8088"), 0.55f, 2.6f, 1f, 1f, 0.3f, 0.12f, 0.4f);
            Pbr("StahlDunkel", "BlechRostig", Hex("4a4d52"), 0.7f, 2.4f, 1f, 1f, 0.2f, 0.06f, 0.4f);
            Pbr("Rost", "BlechRost", Hex("6b4a36"), 0.25f, 2.4f, 1f, 1f, 0.7f, 0.18f, 0.5f);
            Pbr("Schrott", "BlechRostig", Hex("6a6058"), 0.4f, 1.6f, 1f, 1f, 0.6f, 0.3f, 0.6f);
            Pbr("Beton", "BetonPlatte", Hex("a9a59c"), 0.6f, 3.2f, 1f, 1f, 0.06f, 0.42f, 0.55f);
            Pbr("BetonDunkel", "BetonSchalung", Hex("74726b"), 0.6f, 3.2f, 1f, 1f, 0.08f, 0.36f, 0.6f);
            Pbr("BetonRoh", "BetonRoh", Hex("9a968c"), 0.5f, 3.4f, 1f, 1f, 0.05f, 0.4f, 0.6f);
            Pbr("BetonBruch", "BetonBruch", Hex("9a968c"), 0.3f, 2.6f, 1f, 1f, 0.2f, 0.4f, 0.6f);
            Pbr("Asphalt", "AsphaltRiss", Hex("5b5b5c"), 0.5f, 3.5f, 1f, 1f, 0f, 0.3f, 0.4f, puddles: 0.8f);
            Pbr("AsphaltBruch", "AsphaltBruch", Hex("5e5d5a"), 0.3f, 4f, 1f, 1f, 0f, 0.35f, 0.4f, puddles: 0.9f);
            Pbr("Warnlack", "Warnstreifen", Color.white, 0f, 1.4f, 1f, 1f, 0.1f, 0.05f, 0.45f);
            Pbr("Algenbewuchs", "BetonRoh", Hex("2c3a2a"), 0.8f, 3f, 1f, 1.3f, 0.1f, 1f, 0.9f);
            Structure("Schnee", Hex("e6eaf0"), Hex("cfd6e2"), 0f, 0.35f, 0f, 0f, 0.1f, 9f, 0f, false, 0.05f, 0.6f);
            Pbr("Dach", "BetonRoh", Hex("6a6c68"), 0.7f, 4f, 1f, 1f, 0.2f, 0.75f, 0.6f, puddles: 0.5f);
            Pbr("Pflaster", "PflasterMoos", Hex("77756f"), 0.3f, 2.2f, 1f, 1f, 0f, 0.35f, 0.4f, puddles: 0.6f);
            Pbr("Platten", "Platten", Hex("8a8880"), 0.4f, 2.4f, 1f, 1f, 0f, 0.3f, 0.45f, puddles: 0.6f);
            Pbr("Wellblech", "Wellblech", Hex("7a7e80"), 0.4f, 1.6f, 1f, 1f, 0.35f, 0.1f, 0.4f);
            Pbr("WellblechRost", "WellblechRost", Hex("8a6a58"), 0.15f, 1.6f, 1f, 1f, 0.3f, 0.12f, 0.5f);
            Pbr("Rolltor", "Rolltor", Hex("4a4c50"), 0.5f, 1.4f, 1f, 1f, 0.35f, 0.05f, 0.5f);
            Pbr("Riffelblech", "Riffelblech", Hex("3c3e42"), 0.5f, 1.0f, 1f, 1f, 0.25f, 0.05f, 0.5f);
            Pbr("BlechWabe", "BlechWabe", Hex("5a5e64"), 0.5f, 1.6f, 1f, 1f, 0.15f, 0.04f, 0.4f);
            Pbr("Warnstreifen", "Warnstreifen", Hex("ffffff"), 0f, 1.2f, 1f, 1f, 0.2f, 0f, 0.4f);
            Pbr("Kacheln", "Kacheln", Hex("9a9a94"), 0.4f, 1.6f, 1f, 1f, 0f, 0.2f, 0.5f);
            Pbr("Putz", "Putz", Hex("8a8478"), 0.3f, 2.6f, 1f, 1f, 0f, 0.3f, 0.5f);
            Pbr("Bordstein", "BetonHell", Hex("b8b4aa"), 0.5f, 2.2f, 1f, 1f, 0f, 0.3f, 0.5f);
            Structure("Schaufenster", Hex("0a1014"), Hex("0c1418"), 0f, 0.93f, 0f, 0f, 0.45f, 50f, 0f, false, 0.5f, 0.15f);
            Structure("Dunkel", Hex("050506"), Hex("050506"), 0f, 0.05f, 0f, 0f, 0f, 50f, 0f);
            SignForge.Build();
            Forge.Mat("Leuchtschild", "Y2555/Sign", sm =>
            {
                sm.SetTexture("_MainTex", Forge.LoadTex("Schilder"));
                sm.SetFloat("_Intensity", 5f);
                sm.SetFloat("_DayPart", 0.3f);
                sm.SetFloat("_Flicker", 0.8f);
            });
            Forge.Mat("Laufschrift", "Y2555/Ticker", tm =>
            {
                tm.SetTexture("_MainTex", Forge.LoadTex("Schilder"));
                tm.SetFloat("_Intensity", 6.5f);
                tm.SetFloat("_DayPart", 0.45f);
                tm.SetFloat("_Flicker", 0.8f);
                tm.SetFloat("_Scroll", 0.1f);
                tm.SetFloat("_Dots", 34f);
            });
            Pbr("Gitterrost", "Gitterrost", Hex("4a4c4e"), 0.4f, 1.0f, 1f, 1f, 0.3f, 0f, 0.3f, cutout: true);
            Pbr("Gitterzaun", "Gitterzaun", Hex("5a5650"), 0.2f, 1.6f, 1f, 1f, 0.2f, 0f, 0.3f, cutout: true);
            Pbr("Maschendraht", "Maschendraht", Hex("6a6c6e"), 0.3f, 1.2f, 1f, 1f, 0.1f, 0f, 0.3f, cutout: true);
            Structure("Kabel", Hex("1d1e21"), Hex("1d1e21"), 0.3f, 0.35f, 0.2f, 0.2f, 0.4f, 50f, 0f);
            Pbr("LackWeiss", "LackAbgeplatzt", Hex("d8d6cf"), 1f, 1.8f, 1f, 1f, 0.1f, 0f, 0.3f, paintOnly: true);
            Pbr("LackOrange", "LackAbgeplatzt", Hex("d26a1c"), 1f, 1.8f, 1f, 1f, 0.14f, 0f, 0.35f, paintOnly: true);
            Pbr("LackGelb", "LackAbgeplatzt", Hex("d2a31e"), 1f, 1.8f, 1f, 1f, 0.18f, 0.05f, 0.4f, paintOnly: true);
            Pbr("LackRot", "LackAbgeplatzt", Hex("8f1f1a"), 1f, 1.8f, 1f, 1f, 0.22f, 0f, 0.4f, paintOnly: true);
            Pbr("LackTeal", "LackAbgeplatzt", Hex("1f7f86"), 1f, 1.8f, 1f, 1f, 0.16f, 0.08f, 0.35f, paintOnly: true);
            Structure("Hitzeschild", Hex("1b1a19"), Hex("2a2623"), 0.2f, 0.18f, 0.1f, 0f, 0.8f, 0.42f, 1f, false, 0.6f, 1.2f);

            // Roboter-Werkstoffe (Objektraum, damit Muster an den Teilen kleben)
            // Kachelgröße in Metern: fein genug, dass Abplatzer und Kratzer zur Größe der Maschinen passen
            Pbr("RoboStahl", "StahlMatt", Hex("8a8e94"), 0.5f, 0.42f, 1f, 0.9f, 0.1f, 0f, 0.35f, true, 0.8f);
            Pbr("RoboDunkel", "StahlGeschwaerzt", Hex("2c2e33"), 0.75f, 0.4f, 1f, 0.7f, 0.08f, 0f, 0.4f, true, 0.8f);
            // Lacke: feine Abplatzer, an den Kanten bis aufs Metall durchgescheuert
            Pbr("RoboWeiss", "LackFleckig", Hex("d2d0c8"), 1f, 0.5f, 1f, 1f, 0.07f, 0f, 0.35f, true, paintOnly: true, edge: 1f);
            Pbr("RoboOrange", "LackFleckig", Hex("c9621f"), 1f, 0.46f, 1f, 1f, 0.09f, 0f, 0.4f, true, paintOnly: true, edge: 1f);
            Pbr("RoboGelb", "LackAbgeplatzt", Hex("c49a2e"), 1f, 0.62f, 1f, 1f, 0.08f, 0f, 0.4f, true, paintOnly: true, edge: 1f);
            Pbr("RoboTeal", "LackFleckig", Hex("357b7d"), 1f, 0.54f, 1f, 1f, 0.09f, 0f, 0.35f, true, paintOnly: true, edge: 1f);
            Pbr("RoboBlau", "LackFleckig", Hex("3d5a78"), 1f, 0.48f, 1f, 1f, 0.1f, 0f, 0.4f, true, paintOnly: true, edge: 1f);
            Pbr("RoboRot", "LackAbgeplatzt", Hex("8a3226"), 1f, 0.66f, 1f, 1f, 0.08f, 0f, 0.4f, true, paintOnly: true, edge: 1f);
            Pbr("RoboOliv", "LackFleckig", Hex("5c6247"), 1f, 0.5f, 1f, 1f, 0.12f, 0f, 0.45f, true, paintOnly: true, edge: 1f);
            Pbr("RoboCreme", "LackFleckig", Hex("c8bd9c"), 1f, 0.44f, 1f, 1f, 0.09f, 0f, 0.4f, true, paintOnly: true, edge: 1f);
            Pbr("RoboGrau", "LackFleckig", Hex("7d8185"), 1f, 0.52f, 1f, 1f, 0.08f, 0f, 0.4f, true, paintOnly: true, edge: 1f);
            Pbr("RoboRost", "BlechRost", Hex("6e4b34"), 0.2f, 0.6f, 1f, 1f, 0.7f, 0f, 0.5f, true);
            Pbr("RoboGummi", "Gummi", Hex("1c1d1f"), 0.8f, 0.22f, 1f, 1f, 0f, 0f, 0.3f, true, 1.2f);
            Pbr("RoboKupfer", "LackFleckig", Hex("8f5a3a"), 1f, 0.5f, 1f, 1f, 0.1f, 0f, 0.4f, true, paintOnly: true, edge: 1f);
            Pbr("RoboMoos", "LackFleckig", Hex("6c7a58"), 1f, 0.5f, 1f, 1f, 0.2f, 0.5f, 0.5f, true, paintOnly: true, edge: 1f);
            // Feinteile
            Pbr("RoboChrom", "Chrom", Hex("c6c9ce"), 0.3f, 0.25f, 1f, 1f, 0f, 0f, 0.06f, true, 0.4f);
            Pbr("RoboKupferBlank", "Kupfer", Hex("b87345"), 0.5f, 0.25f, 1f, 0.9f, 0f, 0f, 0.2f, true, 0.6f);
            Pbr("RoboWarn", "Warnstreifen", Color.white, 0f, 0.3f, 1f, 1f, 0.05f, 0f, 0.3f, true, edge: 1f);
            Structure("RoboGlas", Hex("05070a"), Hex("05070a"), 0f, 0.96f, 0f, 0f, 0.05f, 9f, 0f, true, 2.2f, 0.08f);
            Glow("RoboLed", new Color(1f, 0.62f, 0.15f), 3.2f, 0.2f);
            Glow("RoboLedRot", new Color(1f, 0.12f, 0.06f), 4.5f, 0.2f, 0.6f, 0f, 2.4f);
            Glow("RoboLedCyan", new Color(0.2f, 0.9f, 1f), 3.4f, 0.2f);
            Glow("RoboLedGruen", new Color(0.3f, 1f, 0.45f), 3.2f, 0.2f, 0.4f, 0f, 1.3f);
            MarkForge.Build();
            Forge.Mat("RoboSchrift", "Y2555/Decal", m =>
            {
                m.SetTexture("_MainTex", Forge.LoadTex("Markierungen"));
                m.SetFloat("_Wear", 0.5f);
                m.SetFloat("_Smoothness", 0.3f);
            });
            Forge.Mat("RoboKuppel", "Y2555/Glass", gm => { gm.SetColor("_Color", new Color(0.55f, 0.8f, 0.75f, 0.12f)); gm.SetColor("_Inner", new Color(0.01f, 0.03f, 0.03f)); gm.SetFloat("_Facet", 0f); gm.SetFloat("_Fresnel", 2.6f); gm.SetFloat("_Smoothness", 0.96f); });
            Forge.Mat("RoboFeind", "Y2555/Structure", m =>
            {
                m.CopyPropertiesFromMaterial(Forge.LoadMat("RoboRost"));
                m.SetColor("_BaseColor", Hex("3a2e2a"));
                m.SetColor("_SecondColor", Hex("5a2018"));
                m.SetFloat("_TexTint", 0.6f);
                m.SetFloat("_Glitch", 0.5f);
                m.EnableKeyword("_OBJECT_SPACE");
                m.EnableKeyword("_PBR_TEX");
            });

            // Kabinenwand: gestepptes Polster zwischen den Spanten
            Pbr("KapselInnen", "Polster", Hex("b3ad9c"), 0.85f, 0.55f, 1f, 0.8f, 0f, 0f, 0.35f, false, 1.3f);
            // Anzug und Waffe des Spielers
            // Anzug und Waffe des Spielers: das, was ständig vor den Augen ist
            Pbr("Anzug", "Gewebe", Hex("454d5c"), 0.9f, 0.14f, 1f, 1f, 0f, 0f, 0.15f, true, 1.3f);
            Pbr("AnzugPlatte", "LackFleckig", Hex("cfcdc4"), 1f, 0.42f, 0.2f, 0.85f, 0f, 0f, 0.2f, true, paintOnly: true);
            Pbr("AnzugAkzent", "LackFleckig", Hex("d4691a"), 1f, 0.42f, 0.2f, 0.85f, 0f, 0f, 0.2f, true, paintOnly: true);
            Pbr("Handschuh", "Leder", Hex("3a332e"), 0.85f, 0.12f, 1f, 1.1f, 0f, 0f, 0.1f, true, 1.3f);
            Pbr("Waffenstahl", "Waffenstahl", Hex("3a3d43"), 0.9f, 0.3f, 1f, 0.58f, 0f, 0f, 0.1f, true, 0.5f);
            Pbr("WaffePolymer", "Polymer", Hex("2b2d31"), 0.8f, 0.12f, 1f, 1f, 0f, 0f, 0.1f, true, 1.1f);
            Pbr("WaffeGummi", "Gummi", Hex("26272a"), 0.7f, 0.1f, 1f, 1f, 0f, 0f, 0.1f, true, 1.2f);
            Pbr("WaffeBlank", "StahlBlank", Hex("9a9da2"), 0.5f, 0.2f, 1f, 0.8f, 0f, 0f, 0.08f, true, 0.7f);
            Pbr("WaffeDunkel", "StahlGeschwaerzt", Hex("2f3237"), 0.8f, 0.3f, 1f, 0.6f, 0.04f, 0f, 0.15f, true, 0.7f);
            Pbr("WaffePaneel", "Polymer", Hex("6f725c"), 1f, 0.16f, 1f, 1f, 0f, 0f, 0.15f, true);
            Forge.Mat("Visierglas", "Y2555/Glass", gm => { gm.SetColor("_Color", new Color(0.35f, 0.6f, 0.7f, 0.1f)); gm.SetColor("_Inner", new Color(0.02f, 0.05f, 0.06f)); gm.SetFloat("_Facet", 0f); gm.SetFloat("_Fresnel", 2.2f); });
            Glow("WaffeGlut", new Color(0.2f, 0.95f, 1f), 3f, 0.3f);
            Glow("VisierPunkt", new Color(1f, 0.2f, 0.1f), 6f, 0f);

            // Lichter
            Glow("AugeGruen", new Color(0.2f, 1f, 0.45f), 5f, 1.4f);
            Glow("AugeGelb", new Color(1f, 0.78f, 0.12f), 5f, 1.4f);
            Glow("AugeRot", new Color(1f, 0.1f, 0.06f), 6.5f, 1.4f, 0f, 0.15f);
            Glow("AugeCyan", new Color(0.2f, 0.9f, 1f), 5f, 1.4f);
            Glow("LichtWarm", new Color(1f, 0.72f, 0.4f), 4f, 0.4f);
            Glow("LichtKalt", new Color(0.55f, 0.8f, 1f), 4f, 0.4f);
            Glow("LichtWarnRot", new Color(1f, 0.12f, 0.05f), 7f, 0.6f, 0.9f, 0f, 3.2f);
            Glow("LichtWarnGelb", new Color(1f, 0.6f, 0.05f), 6f, 0.6f, 0.8f, 0f, 2.1f);
            Glow("NeonMagenta", new Color(1f, 0.12f, 0.7f), 6f, 0.2f, 0f, 0.2f);
            Glow("NeonCyan", new Color(0.1f, 0.9f, 1f), 6f, 0.2f, 0f, 0.15f);
            Glow("NeonGelb", new Color(1f, 0.8f, 0.1f), 6f, 0.2f, 0f, 0.25f);
            Glow("Glut", new Color(1f, 0.32f, 0.06f), 9f, 0.3f, 0.3f, 0.2f, 5f);
            Glow("KapselCyan", new Color(0.15f, 0.95f, 1f), 7f, 1.2f, 0.4f, 0f, 3f);
            Glow("Triebwerk", new Color(0.4f, 0.75f, 1f), 9f, 1.5f, 0.2f, 0.2f, 12f);

            // Fassaden
            FoliageAtlasForge.BuildAll();
            Facade("FassadeHell", "BetonPlatte", 3.2f, Hex("a8a49c"), Hex("8a8c90"), Hex("0e181c"), 1f, 0.3f, 0.05f, 0f, new Color(3f, 0.4f, 2.2f), 0f);
            Facade("FassadeDunkel", "BlechNieten", 2.6f, Hex("5b5f66"), Hex("4a4c52"), Hex("0a1216"), 1.1f, 0.35f, 0.05f, 0.08f, new Color(0.3f, 2.4f, 3f), 0.3f);
            Facade("FassadeWarm", "Putz", 3.4f, Hex("a58c72"), Hex("84705c"), Hex("12160f"), 1.2f, 0.4f, 0.04f, 0f, new Color(3f, 0.4f, 2.2f), 0.55f, Hex("3a2e24"));
            Facade("FassadeGlas", "BlechDunkel", 2.2f, Hex("6a7478"), Hex("57646a"), Hex("0b2026"), 0.8f, 0.22f, 0.07f, 0.05f, new Color(0.3f, 2.4f, 3f), 0.8f, Hex("9aa0a4"));
            Facade("FassadeNeon", "BetonSchalung", 3.2f, Hex("44474e"), Hex("36383e"), Hex("080d12"), 0.35f, 0.15f, 0.3f, 0.85f, new Color(3.2f, 0.35f, 2.4f), 0.15f);
            Facade("FassadeNeonCyan", "BlechRostig", 2.6f, Hex("3e444c"), Hex("30353b"), Hex("070e12"), 0.3f, 0.15f, 0.27f, 0.8f, new Color(0.25f, 2.6f, 3.2f), 0.65f);

            // Pflanzen
            Leaf("Laub", "Laubatlas", new Color(0.74f, 0.76f, 0.7f), LeafVar, 1f, 1.1f, 0.5f, 1f);
            Leaf("LaubDunkel", "Laubatlas", new Color(0.6f, 0.68f, 0.6f), new Color(0.5f, 0.52f, 0.36f), 0.9f, 1f, 0.5f, 1f);
            Leaf("LaubHerbst", "Laubatlas", new Color(0.95f, 0.8f, 0.6f), new Color(0.7f, 0.42f, 0.2f), 1f, 1.3f, 0.5f, 1f);
            Leaf("Nadeln", "Laubatlas", new Color(0.66f, 0.74f, 0.7f), new Color(0.5f, 0.54f, 0.4f), 0.7f, 0.8f, 0.55f, 1f, 0.26f);
            // dasselbe Laub ohne Wiegen des ganzen Baums: für Bewuchs, der an Bauten sitzt
            Leaf("LaubFest", "Laubatlas", new Color(0.74f, 0.76f, 0.7f), LeafVar, 1f, 1.1f, 0.5f, 0f);
            Leaf("Ranke", "Laubatlas", new Color(0.78f, 0.82f, 0.74f), new Color(0.56f, 0.56f, 0.34f), 1.2f, 1f, 0.35f, 0f);
            Leaf("Gras", "Bodenatlas", new Color(0.72f, 0.76f, 0.62f), new Color(0.62f, 0.56f, 0.3f), 1.6f, 0.8f, 0.8f, 0f, 0.2f);
            Leaf("GrasTrocken", "Bodenatlas", new Color(0.95f, 0.86f, 0.6f), new Color(0.6f, 0.5f, 0.3f), 1.6f, 0.9f, 0.8f, 0f, 0.2f);
            Leaf("LaubBoden", "Bodenatlas", new Color(0.72f, 0.78f, 0.66f), new Color(0.6f, 0.56f, 0.32f), 1.2f, 0.9f, 0.7f, 0f, 0.24f);
            Foliage("LaubFern", null, Hex("0b2109"), Hex("2c4a16"), Hex("3e4614"), 0f, 0.2f, false);
            Bark("BaumrindeEiche", "RindeEiche", new Color(0.78f, 0.74f, 0.7f), 0.3f, 1f, 1f);
            Bark("BaumrindeKiefer", "RindeKiefer", new Color(0.8f, 0.74f, 0.68f), 0.16f, 1f, 1f);
            Bark("BaumrindeMoos", "RindeMoos", new Color(0.7f, 0.7f, 0.64f), 0.6f, 1f, 1f);
            Bark("BaumrindeTot", "RindeEiche", new Color(0.95f, 0.92f, 0.88f), 0.12f, 1f, 1f);
            // Stämme an Bauten und in zusammengefassten Meshes (kein Wiegen)
            Bark("Stamm", "RindeEiche", new Color(0.78f, 0.74f, 0.7f), 0.35f, 1f, 1f, 0f);
            if (Forge.LoadTex("Baumbilder") != null) BuildTreeFar();
            Bark("StammTot", "RindeEiche", new Color(0.95f, 0.92f, 0.88f), 0.1f, 1f, 1f, 0f);
            Foliage("LaubFernDunkel", null, Hex("081c0c"), Hex("264a22"), Hex("2e4a1c"), 0f, 0.3f, false);
            Foliage("Pilzleuchten", null, Hex("0a2a30"), Hex("2fd0c8"), Hex("3a8cff"), 0.1f, 0.4f, false, new Color(0.12f, 2.6f, 2.4f));
            Foliage("PilzleuchtenViolett", null, Hex("1c0a30"), Hex("9a4fe0"), Hex("ff5ad0"), 0.1f, 0.4f, false, new Color(1.6f, 0.5f, 2.8f));

            Pbr("Liftkabel", "Carbon", Hex("30333a"), 0.8f, 7f, 1f, 1f, 0f, 0.3f, 0.55f, normal: 1.4f, detailScale: 0.2f);
            Pbr("Ankerturm", "BetonSchalung", Hex("7c7f82"), 0.7f, 7f, 1f, 1f, 0.08f, 0.25f, 0.65f, panel: 0.6f, panelSize: 14f, bump: 1.1f, detailScale: 0.12f);
            // Fels und Glas
            {
                var rock = AssetDatabase.LoadAssetAtPath<Texture2D>(Forge.Textures + "/Boden/rock_face_diff.jpg");
                void Rock(string name, Color tint, Color top, float amount, float scale)
                {
                    Forge.Mat(name, "Y2555/Rock", m =>
                    {
                        m.SetTexture("_MainTex", rock);
                        m.SetColor("_Tint", tint);
                        m.SetColor("_TopColor", top);
                        m.SetFloat("_TopAmount", amount);
                        m.SetFloat("_Scale", scale);
                    });
                }
                Rock("Fels", new Color(0.82f, 0.8f, 0.78f), Hex("2c4218"), 0.5f, 0.11f);
                Rock("FelsWald", new Color(0.62f, 0.66f, 0.6f), Hex("1f3a14"), 0.8f, 0.1f);
                Rock("FelsWueste", new Color(1.1f, 0.72f, 0.48f), Hex("b4743a"), 0.55f, 0.09f);
                Rock("FelsKueste", new Color(0.6f, 0.62f, 0.64f), Hex("3a4a34"), 0.3f, 0.12f);
                Rock("FelsDunkel", new Color(0.4f, 0.36f, 0.34f), Hex("1c1a18"), 0.3f, 0.12f);
            }
            Forge.Mat("Sandglas", "Y2555/Glass", m => { m.SetColor("_Color", new Color(0.55f, 0.75f, 0.5f, 0.42f)); m.SetColor("_Inner", new Color(0.3f, 0.6f, 0.25f) * 1.2f); m.SetFloat("_Facet", 0.5f); });
            Forge.Mat("SandglasBernstein", "Y2555/Glass", m => { m.SetColor("_Color", new Color(0.85f, 0.55f, 0.22f, 0.5f)); m.SetColor("_Inner", new Color(0.9f, 0.4f, 0.1f) * 1.4f); m.SetFloat("_Facet", 0.5f); });
            Glow("GlaskernGruen", new Color(0.45f, 1f, 0.55f), 1.5f, 2.2f, 0.25f, 0f, 0.6f);
            Glow("GlaskernBernstein", new Color(1f, 0.55f, 0.15f), 1.7f, 2.2f, 0.25f, 0f, 0.5f);
            Forge.Mat("Spiegelglas", "Y2555/Glass", m => { m.SetColor("_Color", new Color(0.1f, 0.14f, 0.2f, 0.88f)); m.SetColor("_Inner", new Color(0.02f, 0.05f, 0.1f)); m.SetFloat("_Facet", 0.05f); m.SetFloat("_Fresnel", 1.6f); });
            Pbr("Schiffsrumpf", "BlechRost", Hex("5a2a22"), 0.5f, 4.5f, 1f, 1f, 0.6f, 0.3f, 0.7f);
            Pbr("ContainerBlau", "Wellblech", Hex("2a4a66"), 1f, 1.5f, 0.6f, 1f, 0.5f, 0.15f, 0.5f);
            Pbr("ContainerRot", "Wellblech", Hex("7a2a1c"), 1f, 1.5f, 0.6f, 1f, 0.55f, 0.15f, 0.5f);
            Pbr("ContainerGruen", "Wellblech", Hex("2c5a3c"), 1f, 1.5f, 0.6f, 1f, 0.5f, 0.2f, 0.5f);
            Pbr("Frachterhaut", "LackFleckig", Hex("b9b4a6"), 1f, 3.2f, 1f, 1f, 0.32f, 0.12f, 0.7f, paintOnly: true, panel: 0.6f, panelSize: 5.5f, bump: 1.1f, detailScale: 0.18f, edge: 1f);
            // Titan: Panzerlack mit Plattenfugen, dunkles Gerippe, blanke Mechanik
            Pbr("Titanpanzer", "LackFleckig", Hex("a3acab"), 1f, 2.6f, 1f, 1f, 0.13f, 0.3f, 0.6f, paintOnly: true, panel: 0.55f, panelSize: 4.5f, bump: 1.1f, detailScale: 0.2f, edge: 1f);
            Pbr("TitanpanzerRot", "LackFleckig", Hex("b48a24"), 1f, 3.1f, 1f, 1f, 0.12f, 0.3f, 0.6f, paintOnly: true, panel: 0.55f, panelSize: 4.5f, bump: 1.1f, detailScale: 0.2f, edge: 1f);
            Pbr("Titangerippe", "BlechRost", Hex("4a4038"), 0.55f, 2.6f, 1f, 0.9f, 0.4f, 0.15f, 0.7f, panel: 0.35f, panelSize: 3f, detailScale: 0.25f);
            Pbr("Titandeck", "Riffelblech", Hex("5c5852"), 0.6f, 1.6f, 1f, 0.9f, 0.3f, 0.04f, 0.85f, panel: 0.5f, panelSize: 3.2f, detailScale: 0.3f);
            Glow("ReaktorGlut", new Color(0.25f, 0.9f, 1f), 0.8f, 1.6f, 0.35f, 0f, 1.1f);
            Pbr("Titanstahl", "StahlMatt", Hex("8f9498"), 0.5f, 2.2f, 1f, 0.9f, 0.2f, 0.05f, 0.5f, detailScale: 0.3f);
            Pbr("Titanhaut", "BlechRostig", Hex("6a7076"), 0.6f, 7f, 1f, 1f, 0.26f, 0.5f, 0.6f, panel: 0.5f, panelSize: 9f, bump: 1.2f, detailScale: 0.08f);
            Forge.LoadMat("Titanhaut").SetColor("_RustColor", Hex("3c2216"));
            Pbr("Fabrikwand", "WellblechRost", Hex("3c3a3a"), 0.75f, 3.2f, 0.7f, 1f, 0.5f, 0.05f, 0.7f, detailScale: 0.14f);
            Pbr("Solarzelle", "Solarmodul", Hex("0c1730"), 0f, 1.25f, 1f, 1f, 0f, 0f, 0.3f);
            Pbr("Holz", "Planken", Hex("6e5238"), 0.45f, 2.2f, 1f, 1f, 0f, 0.22f, 0.5f);
            Pbr("HolzGrau", "PlankenGrau", Hex("7a756c"), 0.4f, 2.4f, 1f, 1f, 0f, 0.2f, 0.5f);
            Pbr("PlaneRot", "Segeltuch", Hex("96392a"), 1f, 1.1f, 1f, 1f, 0f, 0f, 0.45f);
            Pbr("PlaneBlau", "Segeltuch", Hex("2f5878"), 1f, 1.1f, 1f, 1f, 0f, 0f, 0.45f);
            Pbr("PlaneGelb", "Segeltuch", Hex("c29a38"), 1f, 1.1f, 1f, 1f, 0f, 0f, 0.45f);
            Pbr("Ziegel", "Ziegel", Hex("8a4a38"), 0.25f, 1.5f, 1f, 1f, 0f, 0.15f, 0.5f);
            // ---- Zuhause: Hütte, Einrichtung, Spiegelring
            Pbr("HeimFischgrat", "Fischgrat", Hex("a07a52"), 0.25f, 1.5f, 1f, 1f, 0f, 0f, 0.08f);
            Pbr("HeimParkett", "Parkett", Hex("9a7350"), 0.25f, 1.7f, 1f, 1f, 0f, 0f, 0.1f);
            Pbr("HeimHolz", "Edelholz", Hex("7d5434"), 0.3f, 1.1f, 1f, 1f, 0f, 0f, 0.08f);
            Pbr("HeimHolzHell", "Planken", Hex("c0a078"), 0.5f, 1.9f, 1f, 1f, 0f, 0f, 0.08f);
            Pbr("HeimDeck", "Planken", Hex("7a5c40"), 0.4f, 2.2f, 1f, 1f, 0f, 0.06f, 0.3f);
            Pbr("HeimTeppich", "Teppich", Hex("8d3f33"), 0.75f, 0.8f, 1f, 1f, 0f, 0f, 0.05f);
            Pbr("HeimTeppichBlau", "Teppich", Hex("2f4a5a"), 0.75f, 0.8f, 1f, 1f, 0f, 0f, 0.05f);
            Pbr("HeimWolle", "Wolle", Hex("d8cfbd"), 0.8f, 0.42f, 1f, 1f, 0f, 0f, 0.03f);
            Pbr("HeimWolleSenf", "Wolle", Hex("c08a2e"), 0.85f, 0.42f, 1f, 1f, 0f, 0f, 0.03f);
            Pbr("HeimWolleGruen", "Wolle", Hex("4c6b53"), 0.85f, 0.42f, 1f, 1f, 0f, 0f, 0.03f);
            Pbr("HeimLeinen", "Leinen", Hex("e6e0d2"), 0.8f, 0.5f, 1f, 1f, 0f, 0f, 0.03f);
            Pbr("HeimLeinenGrau", "Leinen", Hex("7d8087"), 0.8f, 0.5f, 1f, 1f, 0f, 0f, 0.03f);
            Pbr("HeimLeder", "LederWeich", Hex("6b3d24"), 0.6f, 0.6f, 1f, 1f, 0f, 0f, 0.05f);
            Pbr("HeimTerrazzo", "Terrazzo", Hex("e4e0d6"), 0.15f, 1.0f, 1f, 1f, 0f, 0f, 0.04f);
            Pbr("HeimGeflecht", "Geflecht", Hex("b8925e"), 0.3f, 0.3f, 1f, 1f, 0f, 0f, 0.05f);
            Pbr("HeimSchale", "Putz", Hex("efe8da"), 0.85f, 2.2f, 1f, 1f, 0f, 0f, 0.05f);
            Pbr("HeimBronze", "Messing", Hex("5c4733"), 0.65f, 0.5f, 1f, 1f, 0f, 0f, 0.15f, edge: 0.3f);
            Pbr("HeimStahl", "StahlMatt", Hex("2c2f33"), 0.7f, 0.5f, 1f, 1f, 0f, 0f, 0.12f, edge: 0.25f);
            Pbr("Dachwiese", "Rasen", Hex("55702f"), 0.35f, 2.6f, 1f, 1f, 0f, 0.1f, 0.25f);
            Structure("HeimKeramik", Hex("ece6da"), Hex("e2dccf"), 0f, 0.86f, 0f, 0f, 0.05f, 50f, 0f);
            Structure("HeimTon", Hex("a4553a"), Hex("964b33"), 0f, 0.35f, 0f, 0f, 0.2f, 50f, 0f);
            Structure("Zimmerpflanze", Hex("2f5a26"), Hex("3d6e2c"), 0f, 0.45f, 0f, 0f, 0.05f, 50f, 0f);
            Structure("BuchRot", Hex("7c2b25"), Hex("6a231f"), 0f, 0.3f, 0f, 0f, 0.15f, 50f, 0f);
            Structure("BuchBlau", Hex("27425c"), Hex("21384f"), 0f, 0.3f, 0f, 0f, 0.15f, 50f, 0f);
            Structure("BuchOcker", Hex("b38436"), Hex("9c722d"), 0f, 0.3f, 0f, 0f, 0.15f, 50f, 0f);
            Structure("BuchGruen", Hex("35523c"), Hex("2c4532"), 0f, 0.3f, 0f, 0f, 0.15f, 50f, 0f);
            Structure("BuchCreme", Hex("d6cbb2"), Hex("c5b99f"), 0f, 0.3f, 0f, 0f, 0.15f, 50f, 0f);
            Forge.Mat("HeimGlas", "Y2555/Glass", gm => { gm.SetColor("_Color", new Color(0.75f, 0.9f, 0.95f, 0.05f)); gm.SetColor("_Inner", new Color(0.01f, 0.015f, 0.02f)); gm.SetFloat("_Facet", 0f); gm.SetFloat("_Fresnel", 4.2f); gm.SetFloat("_Smoothness", 0.97f); });
            Forge.Mat("HeimMilchglas", "Y2555/Glass", gm => { gm.SetColor("_Color", new Color(0.9f, 0.95f, 1f, 0.5f)); gm.SetColor("_Inner", new Color(0.25f, 0.3f, 0.32f)); gm.SetFloat("_Facet", 0.15f); gm.SetFloat("_Fresnel", 2.5f); gm.SetFloat("_Smoothness", 0.6f); });
            Forge.Mat("Tarnglas", "Y2555/Glass", gm => { gm.SetColor("_Color", new Color(0.6f, 0.85f, 1f, 0.012f)); gm.SetColor("_Inner", new Color(0f, 0.006f, 0.008f)); gm.SetFloat("_Facet", 0f); gm.SetFloat("_Fresnel", 8f); gm.SetFloat("_Smoothness", 0.97f); });
            Forge.Mat("Spiegel", "Y2555/Mirror");
            Glow("HeimLicht", new Color(1f, 0.78f, 0.5f), 3.4f, 0.3f);
            Glow("HeimLichtSanft", new Color(1f, 0.8f, 0.55f), 1.5f, 0.3f);
            Glow("HeimFeuer", new Color(1f, 0.5f, 0.14f), 7.5f, 0.5f, 0.25f, 0.35f, 9f);
            Glow("HeimHolo", new Color(0.35f, 0.9f, 1f), 2.4f, 0.4f, 0.2f, 0f, 2.2f);
            Glow("HeimBildschirm", new Color(0.3f, 0.6f, 0.95f), 1.3f, 0.2f, 0.08f, 0.05f, 3f);
            // ---- Drohne
            Forge.Mat("DrohneKanzel", "Y2555/Glass", gm => { gm.SetColor("_Color", new Color(0.5f, 0.8f, 0.9f, 0.12f)); gm.SetColor("_Inner", new Color(0.004f, 0.012f, 0.016f)); gm.SetFloat("_Facet", 0f); gm.SetFloat("_Fresnel", 3.6f); gm.SetFloat("_Smoothness", 0.97f); });
            Pbr("DrohneLack", "PolymerGlatt", Hex("0f5a60"), 0.94f, 0.5f, 0.6f, 1.05f, 0f, 0f, 0.07f, true, 0.5f, edge: 0.3f);
            Pbr("DrohneDunkel", "Carbon", Hex("1a1d21"), 0.85f, 0.3f, 0.35f, 1f, 0f, 0f, 0.08f, true, 0.7f, edge: 0.2f);
            Pbr("DrohneBoden", "Gummi", Hex("2b2d30"), 0.9f, 0.35f, 0f, 0.45f, 0f, 0f, 0.1f);
            Glow("DrohneAnzeige", new Color(0.12f, 0.3f, 0.5f), 0.5f, 0.1f, 0.06f, 0.03f, 2.4f);
            Glow("DrohneRing", new Color(0.3f, 0.9f, 1f), 1f, 0.5f);
            Glow("DrohneLampe", new Color(1f, 0.62f, 0.2f), 1f, 0.3f);
            Glow("DrohneVisier", new Color(1f, 0.45f, 0.2f), 2.2f, 0.2f);
            Glow("LichtFlut", new Color(1f, 0.92f, 0.75f), 9f, 0.2f);
            Glow("LeuchtturmLicht", new Color(1f, 0.95f, 0.7f), 14f, 0.2f, 0.3f, 0f, 1.5f);
            Glow("PilzCyan", new Color(0.15f, 1f, 0.9f), 3.2f, 1.8f, 0.5f, 0f, 0.9f);
            Glow("PilzViolett", new Color(0.7f, 0.3f, 1f), 3.2f, 1.8f, 0.5f, 0f, 0.7f);
            Forge.Mat("Wasserfall", "Y2555/Waterfall");
            Forge.Mat("Wasser", "Y2555/Water", m => { m.SetFloat("_Swell", 1f); m.SetFloat("_FoamWidth", 1.1f); });
            // Binnengewässer: kaum Dünung, kleine Wellen
            Forge.Mat("See", "Y2555/Water", m =>
            {
                m.SetColor("_ShallowColor", Hex("2a5a56"));
                m.SetColor("_DeepColor", Hex("061a22"));
                m.SetFloat("_DepthFade", 0.3f);
                m.SetFloat("_WaveStrength", 0.4f);
                m.SetFloat("_Swell", 0.12f);
                m.SetFloat("_FoamWidth", 0.3f);
            });
            Forge.Mat("Fluss", "Y2555/Water", m =>
            {
                m.SetColor("_ShallowColor", Hex("2c5a50"));
                m.SetColor("_DeepColor", Hex("0c2424"));
                m.SetFloat("_DepthFade", 0.5f);
                m.SetFloat("_WaveScale", 0.12f);
                m.SetFloat("_WaveSpeed", 0.12f);
                m.SetFloat("_WaveStrength", 0.4f);
                m.SetFloat("_FoamWidth", 0.14f);
                m.SetFloat("_Swell", 0.06f);
                m.SetVector("_Flow", new Vector4(-1f, 0, -0.5f, 0));
            });
            Forge.Mat("WasserTrueb", "Y2555/Water", m =>
            {
                m.SetColor("_ShallowColor", Hex("3d4a2c"));
                m.SetColor("_DeepColor", Hex("0c1410"));
                m.SetFloat("_DepthFade", 0.6f);
                m.SetFloat("_WaveStrength", 0.2f);
                m.SetFloat("_Swell", 0.1f);
            });

            Forge.Mat("Pfuetze", "Y2555/Water", m =>
            {
                m.SetColor("_ShallowColor", Hex("1c2428"));
                m.SetColor("_DeepColor", Hex("070a0c"));
                m.SetFloat("_DepthFade", 26f);
                m.SetFloat("_Swell", 0f);
                m.SetFloat("_WaveScale", 0.5f);
                m.SetFloat("_WaveSpeed", 0.05f);
                m.SetFloat("_WaveStrength", 0.06f);
                m.SetFloat("_FoamWidth", 0.001f);
            });
            Forge.Mat("HoloReklame", "Y2555/Holo", m =>
            {
                m.SetFloat("_Pattern", 1f);
                m.SetColor("_Color", new Color(0.2f, 1.7f, 2.3f));
                m.SetColor("_Color2", new Color(2.4f, 0.3f, 1.5f));
            });
            Forge.Mat("HoloReklameWarm", "Y2555/Holo", m =>
            {
                m.SetFloat("_Pattern", 1f);
                m.SetColor("_Color", new Color(2.4f, 1.2f, 0.2f));
                m.SetColor("_Color2", new Color(2.3f, 0.25f, 0.3f));
            });

            AssetDatabase.SaveAssets();
            Forge.Log("Materialien erzeugt");
        }
    }
}
