using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Y2555.Rendering;

namespace Y2555.EditorTools
{
    /// <summary>Stellt URP, Qualität, Ebenen und Projektwerte ein. Idempotent.</summary>
    public static class ProjectSetup
    {
        public const string PipelinePath = "Assets/Settings/PC_RPAsset.asset";
        public const string RendererPath = "Assets/Settings/PC_Renderer.asset";

        public static readonly string[] Layers =
        {
            "Spieler", "Roboter", "Welt", "Truemmer", "Interaktion", "Geschoss", "Ansichtsmodell", "Wasser", "Karte", "Fernsicht", "Schild"
        };

        [MenuItem("Y2555/Projekt einrichten")]
        public static void Run()
        {
            SetupLayers();
            SetupPipeline();
            SetupRenderer();
            SetupQuality();
            SetupPlayer();
            AssetDatabase.SaveAssets();
            Forge.Log("Projekt eingerichtet");
        }

        static void SetupLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 0; i < Layers.Length; i++)
            {
                var p = layers.GetArrayElementAtIndex(6 + i);
                p.stringValue = Layers[i];
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetupPipeline()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            var so = new SerializedObject(asset);
            void I(string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; else Forge.Fail("URP-Feld fehlt: " + n); }
            void F(string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; else Forge.Fail("URP-Feld fehlt: " + n); }
            void B(string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; else Forge.Fail("URP-Feld fehlt: " + n); }

            B("m_RequireDepthTexture", true);
            B("m_RequireOpaqueTexture", true);
            I("m_OpaqueDownsampling", 0);                 // volle Auflösung: Brechung und Spiegelung im Wasser bleiben scharf
            B("m_SupportsLightCookies", true);            // Wolkenschatten als Lichtmaske der Sonne
            B("m_SupportsHDR", true);
            I("m_MSAA", 4);
            F("m_RenderScale", 1f);
            // FSR als Hochrechner: greift nur, wenn der Bildraten-Regler die innere Auflösung senkt (und nur dann)
            I("m_UpscalingFilter", 3);
            I("m_MainLightShadowmapResolution", 4096);
            F("m_ShadowDistance", 240f);
            // vier Kaskaden: feine Schatten direkt vor dem Spieler (Bildqualität geht vor Bildrate)
            I("m_ShadowCascadeCount", 4);
            F("m_Cascade2Split", 0.17f);
            so.FindProperty("m_Cascade4Split").vector3Value = new Vector3(0.055f, 0.17f, 0.44f);
            F("m_CascadeBorder", 0.12f);
            F("m_ShadowDepthBias", 0.6f);
            F("m_ShadowNormalBias", 0.8f);
            B("m_SoftShadowsSupported", true);
            I("m_SoftShadowQuality", 2);
            I("m_AdditionalLightsRenderingMode", 1);
            I("m_AdditionalLightsPerObjectLimit", 8);
            B("m_AdditionalLightShadowsSupported", true);
            I("m_AdditionalLightsShadowmapResolution", 2048);
            I("m_ColorGradingMode", 1);
            I("m_ColorGradingLutSize", 32);
            B("m_UseAdaptivePerformance", false);
            B("m_EnableLODCrossFade", true);
            I("m_GPUResidentDrawerMode", 1);
            F("m_SmallMeshScreenPercentage", 0.4f);
            B("m_GPUResidentDrawerEnableOcclusionCullingInCameras", true);
            B("m_UseSRPBatcher", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);

            GraphicsSettings.defaultRenderPipeline = asset;

            // BatchRendererGroup-Varianten behalten (für den GPU Resident Drawer nötig)
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var brg = gs.FindProperty("m_BrgStripping");
            if (brg != null) { brg.intValue = 2; gs.ApplyModifiedPropertiesWithoutUndo(); }
            else Forge.Fail("m_BrgStripping nicht gefunden");
        }

        static void SetupRenderer()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            var mat = Forge.Mat("Atmosphaere", "Hidden/Y2555/Atmosphere");

            var feature = data.rendererFeatures.OfType<AtmosphereFeature>().FirstOrDefault();
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<AtmosphereFeature>();
                feature.name = "Atmosphaere";
                AssetDatabase.AddObjectToAsset(feature, data);
                data.rendererFeatures.Add(feature);
            }
            feature.material = mat;
            feature.skyOcclusionMaterial = Forge.Mat("Himmelsverdeckung", "Hidden/Y2555/SkyOcclusion");
            feature.wetReflectionMaterial = Forge.Mat("Nassspiegelung", "Hidden/Y2555/WetReflection");
            feature.sharpenMaterial = Forge.Mat("Schaerfung", "Hidden/Y2555/Sharpen", m => m.SetFloat("_Sharp", 0.5f));
            EditorUtility.SetDirty(feature);

            var ssao = data.rendererFeatures.FirstOrDefault(f => f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion");
            if (ssao != null)
            {
                var so = new SerializedObject(ssao);
                var s = so.FindProperty("m_Settings");
                s.FindPropertyRelative("Intensity").floatValue = 1.35f;
                s.FindPropertyRelative("Radius").floatValue = 0.9f;
                s.FindPropertyRelative("Falloff").floatValue = 140f;
                s.FindPropertyRelative("DirectLightingStrength").floatValue = 0.3f;
                s.FindPropertyRelative("Source").intValue = 1;
                s.FindPropertyRelative("AfterOpaque").boolValue = false;
                s.FindPropertyRelative("Samples").intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ssao);
            }

            var dso = new SerializedObject(data);
            dso.Update();
            var features = dso.FindProperty("m_RendererFeatures");
            var map = dso.FindProperty("m_RendererFeatureMap");
            features.arraySize = data.rendererFeatures.Count;
            map.arraySize = data.rendererFeatures.Count;
            for (int i = 0; i < data.rendererFeatures.Count; i++)
            {
                features.GetArrayElementAtIndex(i).objectReferenceValue = data.rendererFeatures[i];
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(data.rendererFeatures[i], out _, out long id);
                map.GetArrayElementAtIndex(i).longValue = id;
            }
            dso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            data.SetDirty();
        }

        static void SetupQuality()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
                QualitySettings.vSyncCount = 1;
                QualitySettings.lodBias = 1.25f;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                QualitySettings.shadowDistance = 240f;
            }
            QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, false);
            Time.fixedDeltaTime = 1f / 60f;
        }

        static void SetupPlayer()
        {
            EditorSettings.serializationMode = SerializationMode.ForceBinary;
            PlayerSettings.companyName = "Brommel";
            PlayerSettings.productName = "THE YEAR 2555";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "de.brommel.theyear2555");
            PlayerSettings.enableFrameTimingStats = true;      // getrennte CPU-/GPU-Zeiten für die Probeläufe
        }
    }
}
