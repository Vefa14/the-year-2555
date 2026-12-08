using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Y2555.Core;
using Y2555.Weapons;

namespace Y2555.EditorTools
{
    /// <summary>Partikel- und Lichteffekte als Prefabs.</summary>
    public static class FxForge
    {
        public const string Folder = "Assets/Game/Prefabs/Effekte";

        static Material PMat(string name, string texture, Color color, float intensity, bool additive, float lit = 0f, float soft = 0.5f)
        {
            return Forge.Mat(name, "Y2555/Particle", m =>
            {
                m.SetTexture("_MainTex", Forge.LoadTex(texture));
                m.SetColor("_Color", color);
                m.SetFloat("_Intensity", intensity);
                m.SetFloat("_Lit", lit);
                m.SetFloat("_Soft", soft);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
                m.renderQueue = additive ? 3100 : 3000;
            });
        }

        public static void BuildMaterials()
        {
            PMat("FxGlut", "PartikelWeich", new Color(1f, 0.62f, 0.25f), 5f, true);
            PMat("FxFunke", "PartikelFunke", new Color(1f, 0.75f, 0.35f), 7f, true, 0f, 0f);
            PMat("FxBlitz", "PartikelBlitz", new Color(1f, 0.8f, 0.45f), 8f, true, 0f, 0.2f);
            PMat("FxBlitzCyan", "PartikelBlitz", new Color(0.35f, 0.95f, 1f), 7f, true, 0f, 0.2f);
            PMat("FxBlitzRot", "PartikelBlitz", new Color(1f, 0.25f, 0.12f), 8f, true, 0f, 0.2f);
            PMat("FxCyan", "PartikelWeich", new Color(0.3f, 0.95f, 1f), 5f, true);
            PMat("FxRot", "PartikelWeich", new Color(1f, 0.15f, 0.08f), 6f, true);
            PMat("FxRauch", "PartikelRauch", new Color(0.24f, 0.23f, 0.22f, 0.8f), 1f, false, 1f, 1.2f);
            PMat("FxStaub", "PartikelRauch", new Color(0.62f, 0.55f, 0.46f, 0.6f), 1f, false, 1f, 1.2f);
            PMat("FxSand", "PartikelRauch", new Color(0.8f, 0.55f, 0.32f, 0.55f), 1f, false, 1f, 1.5f);
            PMat("FxDampf", "PartikelRauch", new Color(0.92f, 0.94f, 0.96f, 0.5f), 1f, false, 1f, 1f);
            PMat("FxFeuer", "PartikelRauch", new Color(1f, 0.5f, 0.14f), 5f, true, 0f, 0.8f);
            PMat("FxSpur", "PartikelFunke", new Color(1f, 0.85f, 0.5f), 10f, true, 0f, 0f);
            PMat("FxSpurRot", "PartikelFunke", new Color(1f, 0.2f, 0.1f), 10f, true, 0f, 0f);
            PMat("FxSpurCyan", "PartikelFunke", new Color(0.3f, 0.95f, 1f), 10f, true, 0f, 0f);
            Forge.Mat("Infrarot", "Y2555/XRay");
            Forge.Mat("Schild", "Y2555/Holo", m =>
            {
                m.SetFloat("_Pattern", 0f);
                m.SetTexture("_MainTex", null);
                m.SetColor("_Color", new Color(0.07f, 0.55f, 0.85f));
                m.SetColor("_Color2", new Color(0.07f, 0.55f, 0.85f));
                m.SetFloat("_Hex", 6.5f);
                m.SetFloat("_Fresnel", 0.5f);
                m.SetFloat("_Glitch", 0.03f);
                m.SetFloat("_Flicker", 0.08f);
                m.SetFloat("_ScanDensity", 22f);
                m.SetFloat("_BuildHeight", 50f);
            });
            PMat("FxRegen", "PartikelFunke", new Color(0.7f, 0.8f, 0.9f, 0.5f), 1.2f, true, 0f, 0f);
            PMat("FxGluehwurm", "PartikelWeich", new Color(0.8f, 1f, 0.5f), 7f, true, 0f, 0.2f);
            PMat("FxPollen", "PartikelWeich", new Color(1f, 0.97f, 0.85f, 0.9f), 1.6f, false, 1f, 0.2f);
            PMat("FxAsche", "PartikelBrockenAtlas", new Color(1f, 1f, 1f, 0.9f), 1.4f, false, 0.6f, 0f);
            var lib = LibraryForge.Get();
            foreach (string name in new[] { "Infrarot", "Schild", "FxSpurCyan", "FxRegen", "FxGluehwurm", "FxPollen", "FxAsche", "FxSand", "FxStaub", "FxRauch", "FxCyan", "FxGlut", "FxFunke", "FxSpur", "FxBlitzCyan", "FxDampf", "FxRot" })
                lib.SetMaterial(name, Forge.LoadMat(name));
            EditorUtility.SetDirty(lib);
        }

        static ParticleSystem NewSystem(Transform parent, string name, Material mat, bool stretched = false)
        {
            var go = Forge.Child(parent, name);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = stretched ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretched) { r.lengthScale = 2.2f; r.velocityScale = 0.06f; }
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission;
            em.rateOverTime = 0f;
            return ps;
        }

        static void Burst(ParticleSystem ps, int count, float lifeMin, float lifeMax, float speedMin, float speedMax, float sizeMin, float sizeMax, float gravity, Color a, Color b, float coneAngle = 25f, float radius = 0.05f, bool sphere = false)
        {
            var main = ps.main;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = gravity;
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.maxParticles = Mathf.Max(count * 4, 16);
            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var sh = ps.shape;
            sh.enabled = true;
            if (sphere) { sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = radius; }
            else { sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = coneAngle; sh.radius = radius; }
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        static void Grow(ParticleSystem ps, float from, float to)
        {
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, from), new Keyframe(1f, to)));
        }

        static void Drag(ParticleSystem ps, float drag)
        {
            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.drag = drag;
            lim.dampen = 0.1f;
            lim.limit = 100f;
        }

        static GameObject Finish(GameObject root, string name)
        {
            var prefab = Forge.SavePrefab(root, Folder, name);
            LibraryForge.Prefab(name, prefab);
            return prefab;
        }

        /// <summary>Kachelatlas (2 × 2 Spielarten): jedes Teilchen zeigt zufällig eine davon.</summary>
        static void Sheet(ParticleSystem ps)
        {
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = 2; tsa.numTilesY = 2;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
            tsa.cycleCount = 1;
        }

        static void Spin(ParticleSystem ps, float degrees)
        {
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-degrees * Mathf.Deg2Rad, degrees * Mathf.Deg2Rad);
        }

        static void Fade(ParticleSystem ps, Color start, Color mid, Color end, float midAt = 0.35f, float alphaIn = 0.05f)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(start, 0f), new GradientColorKey(mid, midAt), new GradientColorKey(end, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, alphaIn), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        /// <summary>Gefechtseffekte in mehreren Schichten: Blitz, Flamme, Funken, Splitter, Rauch, Druckring – dazu der bleibende Brandfleck.</summary>
        static void BuildCombat()
        {
            PMat("FxRauchA", "PartikelRauchAtlas", new Color(0.2f, 0.19f, 0.18f, 0.85f), 1f, false, 1f, 1.2f);
            PMat("FxStaubA", "PartikelRauchAtlas", new Color(0.62f, 0.55f, 0.46f, 0.65f), 1f, false, 1f, 1.2f);
            PMat("FxDunstA", "PartikelRauchAtlas", new Color(0.9f, 0.9f, 0.92f, 0.4f), 1f, false, 1f, 1f);
            PMat("FxFeuerA", "PartikelFeuerAtlas", new Color(1f, 0.82f, 0.6f), 4.5f, true, 0f, 0.6f);
            PMat("FxBlitzA", "PartikelBlitzAtlas", new Color(1f, 0.8f, 0.45f), 9f, true, 0f, 0.15f);
            PMat("FxBrocken", "PartikelBrockenAtlas", new Color(0.3f, 0.28f, 0.26f, 1f), 1f, false, 1f, 0f);
            PMat("FxRing", "PartikelRing", new Color(1f, 0.85f, 0.65f, 0.5f), 2.2f, true, 0f, 0.4f);
            PMat("FxSchmauch", "PartikelSchmauch", new Color(1f, 1f, 1f, 0.62f), 1f, false, 0.7f, 0f);
            Material rauchA = Forge.LoadMat("FxRauchA"), staubA = Forge.LoadMat("FxStaubA"), dunstA = Forge.LoadMat("FxDunstA"), feuerA = Forge.LoadMat("FxFeuerA"),
                blitzA = Forge.LoadMat("FxBlitzA"), brocken = Forge.LoadMat("FxBrocken"), ring = Forge.LoadMat("FxRing"), glut = Forge.LoadMat("FxGlut"), funke = Forge.LoadMat("FxFunke");

            // Mündungsfeuer: Kernblitz, Flammenzunge nach vorn, Seitenstöße der Mündungsbremse, Funken, Schmauch, Lichtschein
            {
                var root = new GameObject("Muendungsfeuer");
                var core = NewSystem(root.transform, "Blitz", blitzA);
                Burst(core, 1, 0.04f, 0.06f, 0f, 0.1f, 0.44f, 0.64f, 0f, Color.white, Color.white, 1f, 0.005f);
                Sheet(core);
                var m = core.main; m.simulationSpace = ParticleSystemSimulationSpace.Local;
                var tongue = NewSystem(root.transform, "Zunge", feuerA, true);
                Burst(tongue, 2, 0.04f, 0.07f, 5f, 9f, 0.16f, 0.26f, 0f, Color.white, new Color(1f, 0.85f, 0.6f), 3f, 0.005f);
                Sheet(tongue);
                var tr = tongue.GetComponent<ParticleSystemRenderer>(); tr.lengthScale = 2.6f; tr.velocityScale = 0.02f;
                m = tongue.main; m.simulationSpace = ParticleSystemSimulationSpace.Local;
                for (int s = -1; s <= 1; s += 2)
                {
                    var side = NewSystem(root.transform, s < 0 ? "Stoss links" : "Stoss rechts", feuerA, true);
                    side.transform.localRotation = Quaternion.Euler(0, s * 82f, 0);
                    Burst(side, 2, 0.035f, 0.06f, 3f, 6f, 0.09f, 0.15f, 0f, Color.white, new Color(1f, 0.8f, 0.5f), 5f, 0.004f);
                    Sheet(side);
                    var sr = side.GetComponent<ParticleSystemRenderer>(); sr.lengthScale = 2.2f; sr.velocityScale = 0.02f;
                    m = side.main; m.simulationSpace = ParticleSystemSimulationSpace.Local;
                }
                var sparks = NewSystem(root.transform, "Funken", funke, true);
                Burst(sparks, 6, 0.08f, 0.22f, 9f, 24f, 0.012f, 0.03f, 0.4f, Color.white, new Color(1f, 0.7f, 0.3f), 15f, 0.01f);
                var smoke = NewSystem(root.transform, "Rauch", dunstA);
                Burst(smoke, 3, 0.45f, 0.9f, 0.5f, 1.8f, 0.07f, 0.14f, -0.06f, new Color(1, 1, 1, 0.2f), new Color(1, 1, 1, 0.1f), 12f, 0.01f);
                Sheet(smoke); Grow(smoke, 0.5f, 3.2f); Spin(smoke, 40f); Drag(smoke, 1.5f);
                var light = Forge.Child(root.transform, "Feuerschein", new Vector3(0, 0, 0.25f)).AddComponent<Light>();
                light.type = LightType.Point; light.color = new Color(1f, 0.7f, 0.35f); light.intensity = 7f; light.range = 6f; light.shadows = LightShadows.None;
                light.gameObject.AddComponent<Y2555.Rendering.LightFlash>().duration = 0.07f;
                Finish(root, "Muendungsfeuer");
            }
            // Treffer auf Metall: Blitz, Funkenfächer, nachglühender Punkt, Splitter, Rauchfahne
            {
                var root = new GameObject("Treffer Funken");
                var flash = NewSystem(root.transform, "Blitz", blitzA);
                Burst(flash, 1, 0.05f, 0.07f, 0f, 0f, 0.34f, 0.56f, 0f, Color.white, Color.white, 1f, 0.01f);
                Sheet(flash);
                var sparks = NewSystem(root.transform, "Funken", funke, true);
                Burst(sparks, 20, 0.25f, 0.75f, 4f, 17f, 0.014f, 0.04f, 1.7f, Color.white, new Color(1f, 0.6f, 0.25f), 52f, 0.02f);
                Drag(sparks, 0.6f);
                var hot = NewSystem(root.transform, "Glut", glut);
                Burst(hot, 1, 0.5f, 0.8f, 0f, 0f, 0.1f, 0.16f, 0f, new Color(1f, 0.7f, 0.4f, 1f), new Color(1f, 0.5f, 0.25f, 1f), 1f, 0.001f);
                Grow(hot, 1f, 0.3f);
                var chips = NewSystem(root.transform, "Splitter", brocken);
                Burst(chips, 4, 0.5f, 1.1f, 2.5f, 7f, 0.02f, 0.05f, 2.4f, Color.white, new Color(0.7f, 0.7f, 0.7f, 1f), 55f, 0.02f);
                Sheet(chips); Spin(chips, 520f);
                var smoke = NewSystem(root.transform, "Rauch", rauchA);
                Burst(smoke, 3, 0.6f, 1.2f, 0.3f, 1.1f, 0.12f, 0.22f, -0.05f, new Color(1, 1, 1, 0.34f), new Color(1, 1, 1, 0.2f), 30f, 0.03f);
                Sheet(smoke); Grow(smoke, 0.6f, 2.8f); Spin(smoke, 50f);
                Finish(root, "Treffer Funken");
            }
            // Treffer auf Stein und Erde: Staubwolke, Dreckbrocken, feiner Nachhall
            {
                var root = new GameObject("Treffer Staub");
                var dust = NewSystem(root.transform, "Staub", staubA);
                Burst(dust, 8, 0.7f, 1.5f, 0.8f, 3.6f, 0.16f, 0.36f, 0.06f, new Color(1, 1, 1, 0.6f), new Color(1, 1, 1, 0.35f), 40f, 0.03f);
                Sheet(dust); Grow(dust, 0.5f, 3f); Drag(dust, 2f); Spin(dust, 40f);
                var chips = NewSystem(root.transform, "Brocken", brocken);
                Burst(chips, 9, 0.5f, 1.2f, 2.5f, 8f, 0.02f, 0.07f, 2.6f, new Color(0.9f, 0.85f, 0.8f, 1f), new Color(0.6f, 0.55f, 0.5f, 1f), 55f, 0.03f);
                Sheet(chips); Spin(chips, 480f);
                var haze = NewSystem(root.transform, "Dunst", staubA);
                Burst(haze, 2, 1.6f, 2.6f, 0.1f, 0.5f, 0.4f, 0.7f, -0.01f, new Color(1, 1, 1, 0.16f), new Color(1, 1, 1, 0.1f), 60f, 0.05f);
                Sheet(haze); Grow(haze, 0.6f, 2.2f);
                Finish(root, "Treffer Staub");
            }
            // Explosion: Blitz, Feuerball, der zu Rauch wird, Druckring, Trümmer, Funken, Glutregen, Staubwalze am Boden
            {
                var root = new GameObject("Explosion");
                var flash = NewSystem(root.transform, "Blitz", blitzA);
                Burst(flash, 2, 0.08f, 0.12f, 0f, 0f, 5f, 8f, 0f, Color.white, Color.white, 1f, 0.01f, true);
                Sheet(flash);
                var fire = NewSystem(root.transform, "Feuer", feuerA);
                Burst(fire, 26, 0.45f, 0.95f, 2.5f, 11f, 1.7f, 3.6f, -0.3f, Color.white, new Color(1f, 0.8f, 0.6f), 0f, 0.6f, true);
                Sheet(fire); Grow(fire, 0.55f, 1.6f); Drag(fire, 3.2f); Spin(fire, 90f);
                Fade(fire, new Color(1f, 0.97f, 0.85f), new Color(1f, 0.5f, 0.15f), new Color(0.35f, 0.06f, 0.02f), 0.3f, 0.02f);
                var smoke = NewSystem(root.transform, "Rauch", rauchA);
                Burst(smoke, 24, 2.4f, 5.2f, 1.5f, 7.5f, 1.8f, 3.6f, -0.16f, new Color(1, 1, 1, 0.8f), new Color(1, 1, 1, 0.5f), 0f, 0.8f, true);
                Sheet(smoke); Grow(smoke, 0.5f, 3f); Drag(smoke, 2.2f); Spin(smoke, 35f);
                var wave = NewSystem(root.transform, "Druckring", ring);
                Burst(wave, 1, 0.38f, 0.42f, 0f, 0f, 1f, 1f, 0f, Color.white, Color.white, 0f, 0.01f, true);
                Grow(wave, 0.3f, 13f);
                var wr = wave.GetComponent<ParticleSystemRenderer>(); wr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                var debris = NewSystem(root.transform, "Truemmer", brocken);
                Burst(debris, 26, 0.9f, 2.2f, 7f, 22f, 0.08f, 0.26f, 2.4f, Color.white, new Color(0.6f, 0.6f, 0.6f, 1f), 0f, 0.3f, true);
                Sheet(debris); Spin(debris, 600f);
                var sparks = NewSystem(root.transform, "Funken", funke, true);
                Burst(sparks, 54, 0.5f, 1.6f, 8f, 32f, 0.03f, 0.08f, 1.8f, Color.white, new Color(1f, 0.55f, 0.2f), 0f, 0.2f, true);
                Drag(sparks, 0.5f);
                var embers = NewSystem(root.transform, "Glutregen", glut);
                Burst(embers, 26, 1.6f, 3.2f, 2f, 9f, 0.03f, 0.07f, 0.5f, new Color(1f, 0.75f, 0.4f, 1f), new Color(1f, 0.45f, 0.15f, 1f), 0f, 0.5f, true);
                Drag(embers, 1.4f);
                var roll = NewSystem(root.transform, "Staubwalze", staubA);
                Burst(roll, 16, 1.8f, 3.4f, 3f, 9f, 0.9f, 1.8f, 0.02f, new Color(1, 1, 1, 0.42f), new Color(1, 1, 1, 0.24f), 86f, 0.4f);
                roll.transform.localRotation = Quaternion.Euler(-90f, 0, 0);
                Sheet(roll); Grow(roll, 0.5f, 2.8f); Drag(roll, 2.6f); Spin(roll, 30f);
                var light = Forge.Child(root.transform, "Licht").AddComponent<Light>();
                light.type = LightType.Point; light.color = new Color(1f, 0.62f, 0.3f); light.intensity = 90f; light.range = 26f;
                light.gameObject.AddComponent<Y2555.Rendering.LightFlash>();
                Finish(root, "Explosion");
            }
            // Brandfleck: flaches Bild auf der getroffenen Fläche (+Z = Flächennormale)
            {
                var root = new GameObject("Brandfleck");
                var mb = new MeshBuilder();
                mb.color = Color.white;
                mb.Quad(new Vector3(-0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(0.5f, -0.5f, 0), Vector3.forward,
                    new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                mb.Quad(new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(-0.5f, -0.5f, 0), Vector3.forward,
                    new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, 0));
                var mesh = Forge.SaveMesh(mb.ToMesh("Brandfleck"), Forge.Meshes + "/Effekte", "Brandfleck");
                var mr = Forge.Render(root, mesh, Forge.LoadMat("FxSchmauch"));
                mr.shadowCastingMode = ShadowCastingMode.Off;
                root.AddComponent<FxDecal>();
                Finish(root, "Brandfleck");
            }
        }

        [MenuItem("Y2555/Effekte erzeugen")]
        public static void BuildAll()
        {
            BuildMaterials();
            Material glut = Forge.LoadMat("FxGlut"), funke = Forge.LoadMat("FxFunke"), blitz = Forge.LoadMat("FxBlitz"), rauch = Forge.LoadMat("FxRauch"),
                staub = Forge.LoadMat("FxStaub"), feuer = Forge.LoadMat("FxFeuer"), cyan = Forge.LoadMat("FxCyan"), dampf = Forge.LoadMat("FxDampf"), rot = Forge.LoadMat("FxRot");

            // Mündungsfeuer
            {
                var root = new GameObject("Muendungsfeuer");
                var flash = NewSystem(root.transform, "Blitz", blitz);
                Burst(flash, 2, 0.035f, 0.055f, 0f, 0.2f, 0.32f, 0.5f, 0f, Color.white, Color.white, 2f, 0.01f);
                var m = flash.main; m.simulationSpace = ParticleSystemSimulationSpace.Local;
                var sparks = NewSystem(root.transform, "Funken", funke, true);
                Burst(sparks, 5, 0.08f, 0.2f, 9f, 22f, 0.012f, 0.03f, 0.4f, Color.white, new Color(1f, 0.7f, 0.3f), 16f, 0.01f);
                var smoke = NewSystem(root.transform, "Rauch", dampf);
                Burst(smoke, 2, 0.35f, 0.6f, 0.6f, 1.6f, 0.08f, 0.16f, -0.05f, new Color(1, 1, 1, 0.22f), new Color(1, 1, 1, 0.12f), 10f, 0.01f);
                Grow(smoke, 0.5f, 2.6f);
                Finish(root, "Muendungsfeuer");
            }
            // Funken beim Treffer auf Metall
            {
                var root = new GameObject("Treffer Funken");
                var flash = NewSystem(root.transform, "Blitz", blitz);
                Burst(flash, 1, 0.05f, 0.07f, 0f, 0f, 0.35f, 0.55f, 0f, Color.white, Color.white, 1f, 0.01f);
                var sparks = NewSystem(root.transform, "Funken", funke, true);
                Burst(sparks, 14, 0.25f, 0.7f, 4f, 15f, 0.015f, 0.04f, 1.6f, Color.white, new Color(1f, 0.6f, 0.25f), 48f, 0.02f);
                Drag(sparks, 0.6f);
                var smoke = NewSystem(root.transform, "Rauch", rauch);
                Burst(smoke, 2, 0.5f, 0.9f, 0.3f, 1f, 0.14f, 0.25f, -0.04f, new Color(1, 1, 1, 0.3f), new Color(1, 1, 1, 0.2f), 30f, 0.03f);
                Grow(smoke, 0.6f, 2.4f);
                Finish(root, "Treffer Funken");
            }
            // Staub beim Treffer auf Stein und Erde
            {
                var root = new GameObject("Treffer Staub");
                var dust = NewSystem(root.transform, "Staub", staub);
                Burst(dust, 6, 0.6f, 1.3f, 0.8f, 3.2f, 0.18f, 0.4f, 0.08f, new Color(1, 1, 1, 0.55f), new Color(1, 1, 1, 0.35f), 38f, 0.03f);
                Grow(dust, 0.5f, 2.8f);
                Drag(dust, 2f);
                var chips = NewSystem(root.transform, "Splitter", funke, true);
                Burst(chips, 6, 0.3f, 0.6f, 3f, 8f, 0.012f, 0.03f, 2.2f, new Color(0.5f, 0.45f, 0.4f, 1f), new Color(0.9f, 0.7f, 0.4f, 1f), 50f, 0.02f);
                Finish(root, "Treffer Staub");
            }
            // ausgeworfene Hülse
            {
                var root = new GameObject("Huelse");
                var ps = NewSystem(root.transform, "Huelse", funke, true);
                Burst(ps, 1, 0.9f, 1.2f, 2.4f, 3.4f, 0.022f, 0.026f, 2.6f, new Color(1f, 0.8f, 0.35f, 1f), new Color(1f, 0.7f, 0.3f, 1f), 12f, 0.005f);
                var r = ps.GetComponent<ParticleSystemRenderer>(); r.lengthScale = 1.6f; r.velocityScale = 0.01f;
                Finish(root, "Huelse");
            }
            // Leuchtspur
            {
                var root = new GameObject("Leuchtspur");
                var lr = root.AddComponent<LineRenderer>();
                lr.sharedMaterial = Forge.LoadMat("FxSpur");
                lr.textureMode = LineTextureMode.Stretch;
                lr.shadowCastingMode = ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.numCapVertices = 2;
                lr.alignment = LineAlignment.View;
                lr.positionCount = 2;
                root.AddComponent<Tracer>();
                Finish(root, "Leuchtspur");
            }
            {
                var root = new GameObject("Leuchtspur Rot");
                var lr = root.AddComponent<LineRenderer>();
                lr.sharedMaterial = Forge.LoadMat("FxSpurRot");
                lr.textureMode = LineTextureMode.Stretch;
                lr.shadowCastingMode = ShadowCastingMode.Off;
                lr.numCapVertices = 2;
                lr.alignment = LineAlignment.View;
                lr.positionCount = 2;
                var t = root.AddComponent<Tracer>();
                t.speed = 170f; t.length = 6f; t.width = 0.07f;
                Finish(root, "Leuchtspur Rot");
            }
            {
                var root = new GameObject("Hackstrahl");
                var lr = root.AddComponent<LineRenderer>();
                lr.sharedMaterial = Forge.LoadMat("FxSpurCyan");
                lr.textureMode = LineTextureMode.Stretch;
                lr.shadowCastingMode = ShadowCastingMode.Off;
                lr.numCapVertices = 2;
                lr.alignment = LineAlignment.View;
                lr.positionCount = 2;
                var t = root.AddComponent<Tracer>();
                t.speed = 260f; t.length = 40f; t.width = 0.09f;
                Finish(root, "Hackstrahl");
            }
            // Explosion
            {
                var root = new GameObject("Explosion");
                var flash = NewSystem(root.transform, "Blitz", blitz);
                Burst(flash, 2, 0.08f, 0.12f, 0f, 0f, 4.5f, 7f, 0f, Color.white, Color.white, 1f, 0.01f, true);
                var fire = NewSystem(root.transform, "Feuer", feuer);
                Burst(fire, 16, 0.35f, 0.75f, 2f, 8f, 1.1f, 2.4f, -0.25f, Color.white, new Color(1f, 0.75f, 0.5f), 0f, 0.4f, true);
                Grow(fire, 0.5f, 1.7f);
                Drag(fire, 3f);
                var smoke = NewSystem(root.transform, "Rauch", rauch);
                Burst(smoke, 14, 1.6f, 3.4f, 1.5f, 6f, 1.3f, 2.6f, -0.12f, new Color(1, 1, 1, 0.75f), new Color(1, 1, 1, 0.5f), 0f, 0.5f, true);
                Grow(smoke, 0.6f, 2.6f);
                Drag(smoke, 2.2f);
                var sparks = NewSystem(root.transform, "Funken", funke, true);
                Burst(sparks, 46, 0.5f, 1.5f, 8f, 30f, 0.03f, 0.08f, 1.8f, Color.white, new Color(1f, 0.55f, 0.2f), 0f, 0.2f, true);
                Drag(sparks, 0.5f);
                var light = Forge.Child(root.transform, "Licht").AddComponent<Light>();
                light.type = LightType.Point; light.color = new Color(1f, 0.62f, 0.3f); light.intensity = 60f; light.range = 22f;
                light.gameObject.AddComponent<Y2555.Rendering.LightFlash>();
                Finish(root, "Explosion");
            }
            // Staubstoß (Einschlag der Kapsel, schwere Landungen)
            {
                var root = new GameObject("Staubstoss");
                var dust = NewSystem(root.transform, "Staub", staub);
                Burst(dust, 40, 2.5f, 5.5f, 3f, 13f, 2.2f, 5f, 0.02f, new Color(1, 1, 1, 0.6f), new Color(1, 1, 1, 0.38f), 82f, 1.2f);
                Grow(dust, 0.5f, 2.8f);
                Drag(dust, 1.6f);
                var chips = NewSystem(root.transform, "Brocken", funke, true);
                Burst(chips, 40, 0.8f, 2.2f, 8f, 26f, 0.04f, 0.12f, 2.4f, new Color(0.45f, 0.4f, 0.35f, 1f), new Color(0.7f, 0.6f, 0.5f, 1f), 60f, 0.8f);
                Finish(root, "Staubstoss");
            }
            // Düsenstoß des Anzugs
            {
                var root = new GameObject("Duesenstoss");
                var jet = NewSystem(root.transform, "Flamme", cyan);
                Burst(jet, 10, 0.12f, 0.26f, 4f, 9f, 0.12f, 0.3f, 0f, Color.white, new Color(0.6f, 0.9f, 1f), 14f, 0.06f);
                var dust = NewSystem(root.transform, "Staub", staub);
                Burst(dust, 8, 0.6f, 1.2f, 1f, 4f, 0.3f, 0.6f, 0f, new Color(1, 1, 1, 0.4f), new Color(1, 1, 1, 0.25f), 70f, 0.2f);
                Grow(dust, 0.5f, 2.5f);
                Drag(dust, 2.5f);
                Finish(root, "Duesenstoss");
            }
            // Dampf (Luke, überhitzte Läufe)
            {
                var root = new GameObject("Dampfstoss");
                var st = NewSystem(root.transform, "Dampf", dampf);
                Burst(st, 26, 0.9f, 2.2f, 2f, 7f, 0.35f, 0.9f, -0.08f, new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0.3f), 22f, 0.15f);
                Grow(st, 0.4f, 3.2f);
                Drag(st, 2.2f);
                Finish(root, "Dampfstoss");
            }
            // Lichtpixel (Holo-Zerfall, Signal)
            {
                var root = new GameObject("Lichtpixel");
                var px = NewSystem(root.transform, "Pixel", cyan);
                Burst(px, 60, 0.6f, 1.6f, 0.5f, 3.5f, 0.03f, 0.09f, -0.2f, Color.white, new Color(0.6f, 1f, 1f), 0f, 0.8f, true);
                Drag(px, 1.2f);
                Finish(root, "Lichtpixel");
            }
            {
                var root = new GameObject("Signalring");
                var px = NewSystem(root.transform, "Ring", cyan);
                Burst(px, 1, 0.7f, 0.7f, 0f, 0f, 1f, 1f, 0f, new Color(1, 1, 1, 0.55f), new Color(1, 1, 1, 0.55f), 0f, 0.01f, true);
                Grow(px, 0.2f, 9f);
                Finish(root, "Signalring");
            }
            // Lichtblitz, wenn ein Hologramm fest und echt wird
            {
                var root = new GameObject("Aufbaublitz");
                var flash = NewSystem(root.transform, "Blitz", Forge.LoadMat("FxBlitzCyan"));
                Burst(flash, 1, 0.16f, 0.2f, 0f, 0f, 3.2f, 3.6f, 0f, Color.white, Color.white, 0f, 0.01f, true);
                var ring = NewSystem(root.transform, "Ring", cyan);
                Burst(ring, 1, 0.45f, 0.45f, 0f, 0f, 1f, 1f, 0f, new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0.5f), 0f, 0.01f, true);
                Grow(ring, 0.3f, 5f);
                var px = NewSystem(root.transform, "Pixel", cyan);
                Burst(px, 50, 0.4f, 1.1f, 2f, 7f, 0.03f, 0.08f, 0.3f, Color.white, new Color(0.6f, 1f, 1f), 0f, 0.5f, true);
                Drag(px, 2f);
                var light = Forge.Child(root.transform, "Licht").AddComponent<Light>();
                light.type = LightType.Point; light.color = new Color(0.4f, 0.95f, 1f); light.intensity = 40f; light.range = 14f;
                light.gameObject.AddComponent<Y2555.Rendering.LightFlash>();
                Finish(root, "Aufbaublitz");
            }
            // roter Blitz an Antennen (Funknetz)
            {
                var root = new GameObject("Funkblitz");
                var f = NewSystem(root.transform, "Blitz", Forge.LoadMat("FxBlitzRot"));
                Burst(f, 1, 0.22f, 0.26f, 0f, 0f, 0.9f, 1.2f, 0f, Color.white, Color.white, 0f, 0.01f, true);
                Finish(root, "Funkblitz");
            }
            // Dauerrauch (Wracks, Schornsteine)
            {
                var root = new GameObject("Rauchsaeule");
                var ps = NewSystem(root.transform, "Rauch", rauch);
                var main = ps.main;
                main.loop = true; main.duration = 5f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0.3f));
                main.gravityModifier = -0.03f;
                main.maxParticles = 80;
                var em = ps.emission; em.rateOverTime = 5f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.25f;
                Grow(ps, 0.5f, 4f);
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var fo = ps.forceOverLifetime; fo.enabled = true; fo.space = ParticleSystemSimulationSpace.World; fo.x = 0.5f; fo.z = 0.35f;
                root.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                var prefab = Forge.SavePrefab(root, Folder, "Rauchsaeule");
                LibraryForge.Prefab("Rauchsaeule", prefab);
            }
            // Dampf aus Straßenschächten (Neon District)
            {
                var root = new GameObject("Schachtdampf");
                var ps = NewSystem(root.transform, "Dampf", dampf);
                var main = ps.main;
                main.loop = true; main.duration = 4f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 4.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.9f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, 0.3f), new Color(1, 1, 1, 0.16f));
                main.gravityModifier = -0.02f;
                main.maxParticles = 40;
                var em = ps.emission; em.rateOverTime = 7f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.3f;
                Grow(ps, 0.5f, 3.4f);
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var fo = ps.forceOverLifetime; fo.enabled = true; fo.space = ParticleSystemSimulationSpace.World; fo.x = 0.35f; fo.z = 0.2f;
                root.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                var prefab = Forge.SavePrefab(root, Folder, "Schachtdampf");
                LibraryForge.Prefab("Schachtdampf", prefab);
            }
            // Gischt (Wasserfälle, Brandung)
            {
                var root = new GameObject("Gischt");
                var ps = NewSystem(root.transform, "Nebel", dampf);
                var main = ps.main;
                main.loop = true; main.duration = 4f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
                main.startSize = new ParticleSystem.MinMaxCurve(5f, 11f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, 0.28f), new Color(1, 1, 1, 0.16f));
                main.gravityModifier = -0.02f;
                main.maxParticles = 60;
                var em = ps.emission; em.rateOverTime = 7f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(26f, 2f, 6f);
                Grow(ps, 0.6f, 2f);
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                root.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                var prefab = Forge.SavePrefab(root, Folder, "Gischt");
                LibraryForge.Prefab("Gischt", prefab);
            }
            // Fabrikrauch: schwere, dunkle Schwaden aus den Schornsteinen
            {
                var root = new GameObject("Fabrikrauch");
                var ps = NewSystem(root.transform, "Rauch", rauch);
                var main = ps.main;
                main.loop = true; main.duration = 8f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 22f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 9f);
                main.startSize = new ParticleSystem.MinMaxCurve(14f, 24f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, 0.75f), new Color(1, 1, 1, 0.5f));
                main.gravityModifier = -0.01f;
                main.maxParticles = 70;
                var em = ps.emission; em.rateOverTime = 2.6f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 3f;
                Grow(ps, 0.5f, 5f);
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.55f, 0.3f), 0f), new GradientColorKey(Color.white, 0.12f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var fo = ps.forceOverLifetime; fo.enabled = true; fo.space = ParticleSystemSimulationSpace.World; fo.x = 1.6f; fo.z = 1.1f;
                root.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                var prefab = Forge.SavePrefab(root, Folder, "Fabrikrauch");
                LibraryForge.Prefab("Fabrikrauch", prefab);
            }
            // Dauerfunken (beschädigte Maschinen)
            {
                var root = new GameObject("Funkenregen");
                var ps = NewSystem(root.transform, "Funken", funke, true);
                var main = ps.main;
                main.loop = true; main.duration = 2f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
                main.gravityModifier = 1.6f;
                main.maxParticles = 60;
                var em = ps.emission;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0.1f, 6, 12, 3, 0.55f) });
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 55f; sh.radius = 0.03f;
                var prefab = Forge.SavePrefab(root, Folder, "Funkenregen");
                LibraryForge.Prefab("Funkenregen", prefab);
            }
            BuildCombat();
            AssetDatabase.SaveAssets();
            Forge.Log("Effekte erzeugt");
        }
    }
}
