using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Bausteine, die jede Szene braucht: Himmel, Licht, Nachbearbeitung, Aufnahmepunkte.</summary>
    public static class SceneKit
    {
        public const string VolumeProfilePath = "Assets/Settings/WeltProfil.asset";

        public static VolumeProfile BuildVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            T Get<T>() where T : VolumeComponent
            {
                if (!profile.TryGet(out T c))
                {
                    c = profile.Add<T>(true);
                    c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                    AssetDatabase.AddObjectToAsset(c, profile);
                }
                c.active = true;
                return c;
            }

            var tone = Get<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = Get<Bloom>();
            bloom.threshold.Override(1.22f);
            bloom.intensity.Override(0.58f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(1f, 0.96f, 0.9f));
            bloom.highQualityFiltering.Override(true);

            var color = Get<ColorAdjustments>();
            color.postExposure.Override(0.22f);
            color.contrast.Override(9f);
            color.saturation.Override(6f);
            color.colorFilter.Override(Color.white);

            var wb = Get<WhiteBalance>();
            wb.temperature.Override(0f);
            wb.tint.Override(0f);

            var smh = Get<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(0.94f, 1.0f, 1.08f, -0.02f));
            smh.midtones.Override(new Vector4(1f, 1f, 1f, 0f));
            smh.highlights.Override(new Vector4(1.06f, 1.0f, 0.93f, 0.02f));

            var vig = Get<Vignette>();
            vig.intensity.Override(0.2f);
            vig.smoothness.Override(0.45f);

            var grain = Get<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.12f);
            grain.response.Override(0.8f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        public static Atmosphere CreateEnvironment(float hour = 6.35f)
        {
            var root = new GameObject("Himmel und Licht");

            var sunGo = Forge.Child(root.transform, "Sonne");
            var light = sunGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 1f;
            light.intensity = 2.5f;
            var ld = sunGo.AddComponent<UniversalAdditionalLightData>();
            ld.usePipelineSettings = true;
            sunGo.AddComponent<Y2555.World.CloudShadows>();

            var sky = Forge.LoadMat("Himmel");
            var atm = root.AddComponent<Atmosphere>();
            atm.sun = light;
            atm.noiseTexture = Forge.LoadTex("Rauschen");
            atm.skyMaterial = sky;
            atm.hour = hour;

            var refl = root.AddComponent<SkyReflection>();
            refl.skyMaterial = sky;

            var occ = root.AddComponent<SkyOcclusion>();
            occ.map = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyMapForge.MapPath);
            occ.mapLow = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyMapForge.LowPath);

            var volGo = Forge.Child(root.transform, "Nachbearbeitung");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 0;
            vol.sharedProfile = BuildVolumeProfile();

            RenderSettings.skybox = sky;
            RenderSettings.sun = light;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            atm.Apply();
            return atm;
        }

        public static ShotPoint Shot(Transform parent, string label, Vector3 pos, Vector3 lookAt, float hour = -1f, float fov = 62f)
        {
            var go = Forge.Child(parent, "Aufnahme " + label, pos, Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up));
            var sp = go.AddComponent<ShotPoint>();
            sp.label = label;
            sp.hour = hour;
            sp.fieldOfView = fov;
            return sp;
        }
    }
}
