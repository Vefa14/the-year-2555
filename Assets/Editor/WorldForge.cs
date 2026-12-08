using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Baut die Hauptszene: Himmel, Gelände, Meer, Wahrzeichen, Aufnahmepunkte.</summary>
    public static class WorldForge
    {
        public const string ScenePath = "Assets/Game/Scenes/Welt.unity";

        [MenuItem("Y2555/Welt bauen")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneKit.CreateEnvironment(6.9f);

            var world = new GameObject("Welt");
            TerrainForge.PlaceTiles(world.transform);
            VegetationForge.PlaceField(world.transform);
            GrassForge.PlaceField(world.transform);
            BuildSea(world.transform);
            LandmarkForge.BuildAll(world.transform);
            LandmarkForge.BuildHome(world.transform);
            SectionForge.PlaceInWorld(world.transform);
            BuildStart(world.transform);
            BuildFriends(world.transform);
            BuildShots(world.transform);

            foreach (var hook in Hooks) hook(world.transform);

            Forge.EnsureFolder(Forge.Scenes);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = SectionForge.BuildSettingsScenes();
            Forge.Log("Welt gebaut");
        }

        /// <summary>Weitere Generatoren hängen sich hier ein (Stadt, Wahrzeichen, Leben …).</summary>
        public static readonly System.Collections.Generic.List<System.Action<Transform>> Hooks = new System.Collections.Generic.List<System.Action<Transform>>();

        static void BuildSea(Transform parent)
        {
            var mb = new MeshBuilder();
            // feines Gitter in der Nähe, weit hinaus bis zum Horizont
            const float ext = 9000f;
            const int n = 48;
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float x0 = Mathf.Lerp(-ext, ext, (float)x / n), x1 = Mathf.Lerp(-ext, ext, (float)(x + 1) / n);
                float z0 = Mathf.Lerp(-ext, ext, (float)z / n), z1 = Mathf.Lerp(-ext, ext, (float)(z + 1) / n);
                mb.Quad(new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), new Vector3(x1, 0, z0));
            }
            var mesh = Forge.SaveMesh(mb.ToMesh("Meer"), Forge.Meshes + "/Welt", "Meer");
            var go = Forge.Child(parent, "Meer", new Vector3(0, WorldMap.SeaLevel, 0));
            var mr = Forge.Render(go, mesh, Forge.LoadMat("Wasser"));
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.layer = LayerMask.NameToLayer("Wasser");
        }

        /// <summary>
        /// Spielbeginn und Spielleitung. Der Spieler wacht im eigenen Haus auf (dort wartet auch UNIT-7);
        /// die Landekapsel steht als altes Wrack am Landeplatz – so ist er einst angekommen.
        /// </summary>
        static void BuildStart(Transform parent)
        {
            var start = Forge.Child(parent, "Landeplatz");
            Vector2 pod = WorldMap.PodSite;
            Vector3 toCity = new Vector3(WorldMap.CityCenter.x - pod.x, 0f, WorldMap.CityCenter.y - pod.y).normalized;
            float yaw = Mathf.Atan2(toCity.x, toCity.z) * Mathf.Rad2Deg;

            LandingPod podComp = null;
            var podPrefab = Forge.LoadPrefab("Welt/Landekapsel");
            if (podPrefab != null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(podPrefab, start.transform);
                // leicht schief im Krater steckend, Luke zur Stadt
                go.transform.position = WorldMap.OnGround(pod, 0.12f);
                go.transform.rotation = Quaternion.Euler(-3.5f, yaw, 2.5f);
                podComp = go.GetComponent<LandingPod>();
                // längst erkaltet: Luke offen, kein Auftritt mehr
                podComp.playIntro = false;
            }

            // Zuhause: Bett (dort beginnt das Spiel), UNIT-7 im Garten
            var bed = Object.FindFirstObjectByType<Y2555.Home.Bed>();
            Y2555.Friends.Unit7 unit7 = null;
            var unitPrefab = Forge.LoadPrefab("Roboter/UNIT-7");
            if (unitPrefab != null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(unitPrefab, start.transform);
                Vector2 up = WorldMap.HomeWorld(6f, 11f);
                go.transform.position = WorldMap.OnGround(up.x, up.y, 0f);
                Vector2 toDoor = WorldMap.HomeWorld(-9f, 0f) - up;
                go.transform.rotation = Quaternion.LookRotation(new Vector3(toDoor.x, 0f, toDoor.y));
                unit7 = go.GetComponent<Y2555.Friends.Unit7>();
            }

            var dir = Forge.Child(parent, "Spielleitung");
            var gd = dir.AddComponent<GameDirector>();
            gd.playerPrefab = Forge.LoadPrefab("Spieler/Spieler");
            gd.spawnPoint = bed != null ? bed.edge : (podComp != null ? podComp.seat : null);
            gd.startHour = 7.2f;
            if (bed != null)
            {
                var hs = dir.AddComponent<Y2555.Home.HomeStart>();
                hs.bed = bed;
                hs.unit7 = unit7;
                Vector2 step = WorldMap.HomeWorld(-13.5f, 0f);
                hs.doorstep = Forge.Child(dir.transform, "Tuerschwelle", new Vector3(step.x, WorldMap.HomeGround + 0.4f, step.y)).transform;
            }
            else Forge.Fail("Bett im Zuhause fehlt – der Spielbeginn braucht es");

            // Zonen, Wetter, Klangwelt
            var zone = dir.AddComponent<ZoneSystem>();
            var volGo = Forge.Child(dir.transform, "Zonenfarbe");
            zone.volume = volGo.AddComponent<UnityEngine.Rendering.Volume>();
            zone.volume.isGlobal = true;
            zone.volume.priority = 5;
            dir.AddComponent<WeatherSystem>();
            dir.AddComponent<AmbientLife>();
            dir.AddComponent<Y2555.Reputation.RobotNetwork>();
            dir.AddComponent<Y2555.Audio.AudioDirector>();
        }

        /// <summary>Die Freunde warten an besonderen Orten der Welt.</summary>
        static void BuildFriends(Transform parent)
        {
            var root = Forge.Child(parent, "Freunde");
            var plan = CityPlan.Get();

            GameObject Place(string prefab, Vector2 at, float yaw)
            {
                var p = Forge.LoadPrefab("Roboter/" + prefab);
                if (p == null) { Forge.Fail("Freund fehlt: " + prefab); return null; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(p, root.transform);
                go.transform.position = WorldMap.OnGround(at, 0f);
                go.transform.rotation = Quaternion.Euler(0, yaw, 0);
                var spot = go.AddComponent<Y2555.Friends.FriendSpot>();
                spot.companion = go.GetComponent<Y2555.Friends.Companion>();
                return go;
            }

            // SPECTER lauert in einer Gasse des Neon District: nächster freier Straßenpunkt beim Zentrum
            Vector2 neon = WorldMap.NeonCenter;
            for (int i = 0; i < 400; i++)
            {
                float a = i * 2.4f, r = 6f + i * 0.6f;
                Vector2 c = WorldMap.NeonCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (plan.LotAt(c.x, c.y, 2.5f) == null && plan.StreetDistance(c.x, c.y) > 1f) { neon = c; break; }
            }
            Place("SPECTER", neon, 200f);
            // NOVA steht an der Funkstation im Hochland
            Place("NOVA", WorldMap.RadioSite + new Vector2(-15f, -17f), 220f);       // frei vor dem Mast, nicht im Sendehaus
            // ECHO schwebt über der Lichtung im Wald
            Place("ECHO", WorldMap.ClearingSite + new Vector2(6f, 8f), 40f);
            // ATLAS liegt in den Dünen unter einem Wrackträger eingeklemmt
            var atlas = Place("ATLAS", WorldMap.AtlasSite, 250f);
            if (atlas != null)
            {
                var beam = new MeshBuilder();
                beam.color = new Color(0.6f, 0.8f, 0.9f, 0f);
                beam.Box(Vector3.zero, new Vector3(9.5f, 0.9f, 1.1f), 0.08f);
                beam.Box(new Vector3(0, 0.55f, 0), new Vector3(9.5f, 0.16f, 1.6f));
                beam.Box(new Vector3(0, -0.55f, 0), new Vector3(9.5f, 0.16f, 1.6f));
                var bgo = Forge.Child(root.transform, "Wracktraeger", atlas.transform.position + new Vector3(0.4f, 3.4f, 0.3f), Quaternion.Euler(8f, 62f, -24f));
                var mesh = Forge.SaveMesh(beam.ToMesh("Wracktraeger"), Forge.Meshes + "/Welt", "Wracktraeger");
                Forge.Render(bgo, mesh, Forge.LoadMat("Rost"));
                var bc = bgo.AddComponent<BoxCollider>(); bc.size = new Vector3(9.5f, 1.2f, 1.6f);
                var rb = bgo.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = 400f;
                bgo.layer = LayerMask.NameToLayer("Truemmer");
                var a = atlas.GetComponent<Y2555.Friends.Atlas>();
                a.trapped = true;
                a.wreckBeam = bgo.transform;
            }
        }

        static void BuildShots(Transform parent)
        {
            var shots = Forge.Child(parent, "Aufnahmepunkte");
            Vector2 pod = WorldMap.PodSite;
            Vector3 skyline = WorldMap.OnGround(WorldMap.CityCenter, 200f);
            SceneKit.Shot(shots.transform, "01 Panorama", WorldMap.OnGround(pod.x + 15f, pod.y + 3f, 1.75f), skyline, 7.2f, 74f);
            SceneKit.Shot(shots.transform, "02 Landeplatz", WorldMap.OnGround(pod.x - 20f, pod.y - 13f, 4.5f), WorldMap.OnGround(pod.x + 40f, pod.y + 14f, 10f), 7.2f, 62f);
            SceneKit.Shot(shots.transform, "03 Strasse", WorldMap.OnGround(-250f, -40f, 1.75f), WorldMap.OnGround(120f, 20f, 60f), 7.6f, 70f);
            SceneKit.Shot(shots.transform, "04 Strasse Mittag", WorldMap.OnGround(-180f, 60f, 1.75f), WorldMap.OnGround(60f, 0f, 40f), 13f, 70f);
            SceneKit.Shot(shots.transform, "05 Dach", WorldMap.OnGround(-320f, -120f, 150f), WorldMap.OnGround(250f, 0f, 60f), 7.6f, 62f);
            SceneKit.Shot(shots.transform, "06 Nacht", WorldMap.OnGround(-250f, -40f, 1.75f), WorldMap.OnGround(120f, 20f, 70f), 22.5f, 70f);
            SceneKit.Shot(shots.transform, "07 Vogelschau", new Vector3(-1400f, 520f, -900f), WorldMap.OnGround(300f, 100f, 0f), 9f, 60f);
            SceneKit.Shot(shots.transform, "08 Karte Mittag", new Vector3(0f, 3400f, -600f), new Vector3(0f, 0f, 0f), 12f, 60f);
            // Wahrzeichen
            for (int i = 0; i < WorldMap.Factories.Length; i++)
            {
                var f = WorldMap.Factories[i];
                Vector3 front = LandmarkForge.FactoryFront(i);
                Vector3 fp = new Vector3(f.pos.x, WorldMap.FactoryGround(i), f.pos.y);
                SceneKit.Shot(shots.transform, $"1{i} Fabrik {i}", fp + front * (i == 0 ? 330f : 250f) + Quaternion.Euler(0, 90, 0) * front * 90f + Vector3.up * 14f, fp + Vector3.up * 60f, i == 1 ? 20.5f : 17.5f, 66f);
            }
            Vector3 titan = WorldMap.OnGround(WorldMap.TitanSite, 0f);
            SceneKit.Shot(shots.transform, "13 Titan", titan + new Vector3(-150f, 46f, -210f), titan + new Vector3(0f, 22f, 0f), 16.5f, 62f);
            SceneKit.Shot(shots.transform, "14 Titan Siedlung", titan + Quaternion.Euler(0, 32f, 0) * new Vector3(4f, 9f, -40f), titan + Quaternion.Euler(0, 32f, 0) * new Vector3(0f, 22f, 20f), 19.3f, 78f);
            Vector3 dam = new Vector3(WorldMap.DamSite.x, 100f, WorldMap.DamSite.y);
            Vector3 upstream = new Vector3(WorldMap.DamUpstream.x, 0, WorldMap.DamUpstream.y);
            SceneKit.Shot(shots.transform, "15 Staudamm", dam - upstream * 230f + Vector3.Cross(Vector3.up, upstream) * 120f + Vector3.up * 6f, dam + Vector3.up * 10f, 9.5f, 64f);
            SceneKit.Shot(shots.transform, "16 Stausee", dam + upstream * 30f + Vector3.up * 46f, dam + upstream * 300f + Vector3.up * 20f, 8.5f, 70f);
            var mag = LandmarkForge.MaglevLine(out _);
            Vector3 m1 = mag[Mathf.Min(mag.Count - 1, 150)];
            SceneKit.Shot(shots.transform, "17 Magnetbahn", m1 + new Vector3(-30f, -8f, 34f), mag[Mathf.Min(mag.Count - 1, 130)], 8f, 70f);
            SceneKit.Shot(shots.transform, "18 Auf der Trasse", mag[Mathf.Min(mag.Count - 1, 100)] + Vector3.up * 1.8f, mag[Mathf.Min(mag.Count - 1, 112)] + Vector3.up * 3f, 7.6f, 74f);
            var cable = LandmarkForge.CableSpine();
            Vector3 c1 = cable[cable.Count / 2];
            SceneKit.Shot(shots.transform, "19 Liftkabel", c1 + new Vector3(-230f, -10f, 60f), c1, 18.2f, 66f);
            Vector3 lh = WorldMap.OnGround(WorldMap.LighthouseSite, 0f);
            Vector2 ls = WorldMap.LighthouseSite;
            SceneKit.Shot(shots.transform, "21 Leuchtturm", WorldMap.OnGround(ls.x + 46f, ls.y - 30f, 26f), lh + new Vector3(0f, 34f, 0f), 19.6f, 70f);
            SceneKit.Shot(shots.transform, "22 Leuchtturm Nacht", WorldMap.OnGround(ls.x + 60f, ls.y + 40f, 30f), lh + new Vector3(0f, 50f, 0f), 22.5f, 70f);
            SceneKit.Shot(shots.transform, "23 Kueste", lh + new Vector3(40f, 46f, 20f), lh + new Vector3(-300f, 0f, -260f), 18.6f, 70f);
            Vector3 rs = WorldMap.OnGround(WorldMap.RadioSite, 0f);
            Vector2 r2 = WorldMap.RadioSite;
            SceneKit.Shot(shots.transform, "24 Funkstation", WorldMap.OnGround(r2.x - 62f, r2.y - 40f, 22f), rs + new Vector3(0f, 56f, 0f), 17.8f, 74f);
            Vector2 fs = WorldMap.FreighterSite;
            Vector3 fr = WorldMap.OnGround(fs, 0f);
            SceneKit.Shot(shots.transform, "25 Frachterwrack", new Vector3(fs.x - 210f, fr.y + 70f, fs.y - 150f), fr + new Vector3(0f, 6f, -20f), 17.6f, 62f);
            SceneKit.Shot(shots.transform, "26 Im Wrack", WorldMap.OnGround(fs.x - 54f, fs.y - 72f, 3f), fr + new Vector3(30f, 16f, 30f), 16f, 76f);
            SceneKit.Shot(shots.transform, "N21 Leuchtturm Hof", WorldMap.OnGround(ls.x - 33f, ls.y + 26f, 2.1f), lh + new Vector3(-7f, 6f, 5f), 16.4f, 68f);
            SceneKit.Shot(shots.transform, "N22 Leuchtturm Galerie", lh + new Vector3(5.6f, 59.75f, -2.6f), lh + new Vector3(-1.5f, 61.4f, 1.2f), 17.6f, 80f);
            SceneKit.Shot(shots.transform, "N23 Leuchtturm Fuss", WorldMap.OnGround(ls.x + 10f, ls.y + 19f, 1.9f), lh + new Vector3(0f, 13f, 0f), 15.2f, 76f);
            // Zuhause: von außen vor dem Spiegelring, im Garten, in der Hütte
            {
                System.Func<float, float, float, Vector3> hl = (u, v, y) => { Vector2 w = WorldMap.HomeWorld(u, v); return new Vector3(w.x, WorldMap.HomeGround + y, w.y); };
                System.Func<float, float, float, Vector3> hi = (x, y, z) => hl(-19f + z, -x, 0.55f + y);     // Hauskoordinaten (x entlang der Front, z aus der Front)
                SceneKit.Shot(shots.transform, "40 Zuhause aussen", WorldMap.OnGround(WorldMap.HomeWorld(70f, 16f), 1.8f), hl(30f, 4f, 5f), 15.5f, 66f);
                SceneKit.Shot(shots.transform, "44 Zuhause Ring nah", WorldMap.OnGround(WorldMap.HomeWorld(8f, 52f), 1.8f), hl(4f, 20f, 5f), 11f, 70f);
                SceneKit.Shot(shots.transform, "41 Zuhause Garten", hl(15f, 9f, 2.2f), hl(-16f, 0f, 2.6f), 17.2f, 70f);
                SceneKit.Shot(shots.transform, "42 Zuhause Abend", hl(4f, -10f, 1.8f), hl(-17f, 0f, 2.6f), 20.3f, 72f);
                SceneKit.Shot(shots.transform, "43 Zuhause von oben", hl(8f, -30f, 135f), hl(8f, 0f, 0f), 13f, 58f);
                SceneKit.Shot(shots.transform, "N28 Huette Stube", hi(3.4f, 1.65f, 1.2f), hi(-1.2f, 1.0f, -2.6f), 19.6f, 78f);
                SceneKit.Shot(shots.transform, "N29 Huette Bett", hi(-3.0f, 1.65f, 0.8f), hi(-6.2f, 0.7f, -2.8f), 20.5f, 76f);
                SceneKit.Shot(shots.transform, "N30 Huette Kueche", hi(1.6f, 1.65f, -0.4f), hi(5.6f, 1.0f, -2.6f), 12.5f, 78f);
                SceneKit.Shot(shots.transform, "N31 Huette Blick hinaus", hi(0.6f, 1.5f, -3.4f), hi(0f, 1.3f, 6f), 9.5f, 82f);
            }
            Vector2 sf = WorldMap.SolarFieldSite;
            SceneKit.Shot(shots.transform, "N24 Solar Spiegel", WorldMap.OnGround(sf.x + 38f, sf.y + 30f, 1.8f), WorldMap.OnGround(sf.x + 47f, sf.y + 20f, 5.5f), 16.2f, 72f);
            SceneKit.Shot(shots.transform, "N25 Solar Turm", WorldMap.OnGround(sf.x + 27f, sf.y + 34f, 2.2f), WorldMap.OnGround(sf, 13f), 15.6f, 74f);
            SceneKit.Shot(shots.transform, "27 Solarfeld", WorldMap.OnGround(sf.x - 150f, sf.y - 70f, 14f), WorldMap.OnGround(sf, 22f), 16.6f, 66f);
            Vector2 cs = WorldMap.ClearingSite;
            SceneKit.Shot(shots.transform, "28 Lichtung", WorldMap.OnGround(cs.x + 37f, cs.y + 62f, 2.2f), WorldMap.OnGround(cs.x + 46f, cs.y + 30f, 6f), 10.5f, 70f);
            Vector3 dn = WorldMap.OnGround(WorldMap.DunesCenter, 0f);
            SceneKit.Shot(shots.transform, "29 Wueste", new Vector3(dn.x - 300f, dn.y + 120f, dn.z + 260f), dn + new Vector3(200f, 0f, -300f), 17f, 66f);
            Vector2 nc = WorldMap.NeonCenter;
            SceneKit.Shot(shots.transform, "31 Neon Nacht", WorldMap.OnGround(nc.x - 46f, nc.y + 4f, 1.8f), WorldMap.OnGround(nc.x + 60f, nc.y + 8f, 9f), 22.8f, 74f);
            SceneKit.Shot(shots.transform, "32 Neon Regen", WorldMap.OnGround(nc.x + 10f, nc.y - 70f, 1.8f), WorldMap.OnGround(nc.x + 14f, nc.y + 40f, 12f), 21.5f, 74f);
            SceneKit.Shot(shots.transform, "33 Strassenleben", WorldMap.OnGround(-190f, -48f, 2.2f), WorldMap.OnGround(-60f, -40f, 16f), 8.4f, 72f);
            // Nahaufnahmen: daran misst sich die Detailtiefe
            {
                var plan = CityPlan.Get();
                Lot best = null; float bestD = 1e9f;
                foreach (var lot in plan.lots)
                {
                    if (lot.kind != LotKind.Tower && lot.kind != LotKind.Slab) continue;
                    float d = Vector2.Distance(lot.Center, new Vector2(-230f, -40f));
                    if (d < bestD) { bestD = d; best = lot; }
                }
                if (best != null)
                {
                    float z = best.rect.yMin, g = best.ground;
                    SceneKit.Shot(shots.transform, "N1 Sockel", new Vector3(best.Center.x - 7f, g + 1.7f, z - 6.5f), new Vector3(best.Center.x + 6f, g + 2.6f, z), 10.5f, 66f);
                    SceneKit.Shot(shots.transform, "N2 Eingang", new Vector3(best.Center.x + 1f, g + 1.7f, z - 9f), new Vector3(best.Center.x, g + 3.2f, z), 15.5f, 62f);
                    SceneKit.Shot(shots.transform, "N3 Gehweg", new Vector3(best.rect.xMin - 5f, g + 1.1f, z - 4.5f), new Vector3(best.rect.xMin + 14f, g + 0.2f, z - 2f), 9.5f, 60f);
                    SceneKit.Shot(shots.transform, "N4 Fassade", new Vector3(best.Center.x - 20f, g + 1.7f, z - 26f), new Vector3(best.Center.x + 4f, g + 30f, z), 16.5f, 70f);
                }
                SceneKit.Shot(shots.transform, "N5 Gras", WorldMap.OnGround(-190f, -48f, 0.55f), WorldMap.OnGround(-184f, -43f, 0.25f), 9.5f, 60f);
                {
                    // Waldboden auf Augenhöhe und dicht über dem Farn
                    Vector2 wp = WorldMap.PodSite + new Vector2(-34f, 22f);
                    Vector2 wf = new Vector2(-0.94f, -0.34f);
                    SceneKit.Shot(shots.transform, "N7 Waldboden", WorldMap.OnGround(wp.x, wp.y, 1.7f), WorldMap.OnGround(wp.x + wf.x * 5f, wp.y + wf.y * 5f, 0.3f), 9.5f, 66f);
                    SceneKit.Shot(shots.transform, "N8 Farn", WorldMap.OnGround(wp.x + 3f, wp.y + 2f, 0.7f), WorldMap.OnGround(wp.x + wf.x * 6f, wp.y + wf.y * 6f, 0.5f), 15.5f, 60f);
                }
                {
                    // der Titan aus der Nähe: Hand und aufgestelltes Knie vom Boden aus
                    var tr = Quaternion.Euler(0, 32f, 0);
                    Vector3 hp = titan + tr * new Vector3(-204f, 0f, -34f), kp = titan + tr * new Vector3(96f, 0f, -176f);
                    SceneKit.Shot(shots.transform, "N9 Titan Hand", WorldMap.OnGround(hp.x, hp.z, 1.8f), titan + tr * new Vector3(-166f, 11f, -6f), 16.5f, 62f);
                    SceneKit.Shot(shots.transform, "N11 Titan Markt", titan + tr * new Vector3(17f, 7.7f, -9f), titan + tr * new Vector3(2f, 12f, 8f), 17.2f, 70f);
                    SceneKit.Shot(shots.transform, "N12 Titan Gasse", titan + tr * new Vector3(15.5f, 7.7f, -40f), titan + tr * new Vector3(22f, 8.4f, -14f), 11f, 70f);
                    SceneKit.Shot(shots.transform, "N13 Titan Steg", titan + tr * new Vector3(3f, 20f, -44f), titan + tr * new Vector3(-6f, 17f, 0f), 19.4f, 72f);
                    SceneKit.Shot(shots.transform, "N10 Titan Knie", WorldMap.OnGround(kp.x, kp.z, 1.8f), titan + tr * new Vector3(34f, 50f, -137f), 10.5f, 66f);
                }
                {
                    // Fabrik aus der Nähe: vor dem Tor und im Hof
                    var fa = WorldMap.Factories[0];
                    float fk = fa.major ? 1.45f : 1f;
                    Vector3 fo = new Vector3(fa.pos.x, WorldMap.FactoryGround(0), fa.pos.y);
                    var fq = Quaternion.LookRotation(LandmarkForge.FactoryFront(0), Vector3.up);
                    SceneKit.Shot(shots.transform, "N14 Fabrik Tor", fo + fq * new Vector3(38f * fk, 1.8f, 92f * fk), fo + fq * new Vector3(-2f, 13f * fk, 20f * fk), 16.2f, 66f);
                    Vector3 ar = LandmarkForge.ArenaLocal(fk);
                    SceneKit.Shot(shots.transform, "N26 Arena", fo + fq * (ar + new Vector3(-19f, 2.0f, 15f)), fo + fq * (ar + new Vector3(2f, 6.5f, 0f)), 12f, 76f);
                    SceneKit.Shot(shots.transform, "N27 Arena Saeule", fo + fq * (ar + new Vector3(-12f, 1.8f, 12.5f)), fo + fq * (ar + new Vector3(-22f, 4.4f, 9.4f)), 12f, 70f);
                    SceneKit.Shot(shots.transform, "N19 Fabrikhalle", fo + fq * new Vector3(-30f * fk, 2.4f, 10f * fk), fo + fq * new Vector3(20f * fk, 14f * fk, -44f * fk), 12f, 74f);
                    SceneKit.Shot(shots.transform, "N15 Fabrik Hof", fo + fq * new Vector3(52f * fk, 1.8f, 86f * fk), fo + fq * new Vector3(88f * fk, 9f * fk, 44f * fk), 10.5f, 70f);
                }
                if (LandmarkForge.GlassSites.Count > 0)
                {
                    Vector2 gs = LandmarkForge.GlassSites[0];
                    SceneKit.Shot(shots.transform, "N16 Glaswald", WorldMap.OnGround(gs.x - 34f, gs.y - 26f, 1.8f), WorldMap.OnGround(gs.x, gs.y, 6f), 17.2f, 66f);
                }
                {
                    // Staudamm aus der Nähe: von der Krone und vom Maschinenhaus aus
                    Vector3 dn2 = new Vector3(WorldMap.DamSite.x, 0, WorldMap.DamSite.y);
                    Vector3 du = new Vector3(WorldMap.DamUpstream.x, 0, WorldMap.DamUpstream.y), dacr = Vector3.Cross(Vector3.up, du);
                    float dtop = WorldMap.LakeLevel + 6f;
                    SceneKit.Shot(shots.transform, "N17 Dammkrone", dn2 + dacr * -114f + du * 23.4f + Vector3.up * (dtop + 1.8f), dn2 + dacr * -10f + du * 40f + Vector3.up * (dtop + 5f), 17.4f, 70f);
                    Vector3 foot = dn2 + dacr * 62f + du * -64f;
                    SceneKit.Shot(shots.transform, "N18 Dammfuss", WorldMap.OnGround(foot.x, foot.z, 2f), dn2 + dacr * 0f + du * 16f + Vector3.up * (dtop - 20f), 10.2f, 72f);
                }
                {
                    // entgleister Zug auf der Magnetbahn
                    var ml = LandmarkForge.MaglevLine(out _);
                    int ti = 0; float tacc = 0f;
                    for (int i = 1; i < ml.Count; i++) { tacc += Vector3.Distance(ml[i], ml[i - 1]); if (tacc > 2120f) { ti = i; break; } }
                    int tb = Mathf.Clamp(ti - 6, 1, ml.Count - 2);
                    Vector3 tdir = (ml[tb + 1] - ml[tb - 1]).normalized, tside = Vector3.Cross(Vector3.up, tdir);
                    SceneKit.Shot(shots.transform, "N20 Zug", ml[tb] + tside * 22f + Vector3.up * 5f - tdir * 14f, ml[Mathf.Clamp(ti - 2, 1, ml.Count - 2)] + Vector3.up * 2.5f, 16.8f, 62f);
                }
                SceneKit.Shot(shots.transform, "N6 Strasse", WorldMap.OnGround(-236f, -28f, 1.2f), WorldMap.OnGround(-200f, -24f, 0f), 16.8f, 64f);
            }
            SceneKit.Shot(shots.transform, "34 Kabelbruecken", WorldMap.OnGround(40f, 60f, 2.2f), WorldMap.OnGround(140f, 80f, 70f), 9.5f, 76f);
            Vector2 wc = WorldMap.WoodCenter;
            SceneKit.Shot(shots.transform, "35 Pilzwald Nacht", WorldMap.OnGround(wc.x + 4f, wc.y - 6f, 1.7f), WorldMap.OnGround(wc.x + 40f, wc.y + 30f, 4f), 22f, 74f);
            SceneKit.Shot(shots.transform, "36 Pilzwald Tag", WorldMap.OnGround(wc.x + 4f, wc.y - 6f, 1.7f), WorldMap.OnGround(wc.x + 40f, wc.y + 30f, 4f), 10f, 74f);
            Vector2 hw = Vector2.Lerp(WorldMap.Highways[0][2], WorldMap.Highways[0][3], 0.3f);
            SceneKit.Shot(shots.transform, "37 Highway", WorldMap.OnGround(hw.x + 2f, hw.y + 3f, 2.6f), WorldMap.OnGround(Vector2.Lerp(WorldMap.Highways[0][2], WorldMap.Highways[0][3], 0.75f), 4f), 17.2f, 70f);
            SceneKit.Shot(shots.transform, "38 Horizont", lh + new Vector3(0f, 62f, 0f), lh + new Vector3(-900f, 30f, -300f), 18.9f, 60f);
            SceneKit.Shot(shots.transform, "39 Horizont Hochland", WorldMap.OnGround(WorldMap.HighlandCenter, 60f), WorldMap.OnGround(WorldMap.HighlandCenter + new Vector2(900f, 1200f), 300f), 9f, 60f);
            SceneKit.Shot(shots.transform, "30 Titan oben", titan + new Vector3(0f, 78f, 0f), titan + new Vector3(0f, 60f, 60f), 6.9f, 78f);
            SceneKit.Shot(shots.transform, "20 Ankerturm", WorldMap.OnGround(WorldMap.ElevatorAnchor + new Vector2(-520f, -420f), 30f), WorldMap.OnGround(WorldMap.ElevatorAnchor, 260f), 6.6f, 66f);
        }

        /// <summary>Alles von Grund auf: Grundlagen, Gelände, Welt, Screenshots.</summary>
        public static void BuildEverything()
        {
            Pipeline.Foundation();
            TerrainForge.BuildAll();
            VegetationForge.PopulateAll();
            SectionForge.BuildAll();
            Build();
        }
    }
}
