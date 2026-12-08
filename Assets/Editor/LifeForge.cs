using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.Robots;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Bevölkert die Abschnitte. Niemand steht allein herum:
    /// Arbeiter ziehen in Trupps von zwei bis vier an eine gemeinsame Baustelle, Lastträger pendeln feste Wege,
    /// Wachstreifen laufen im Grenzgebiet ihre Runden, und um Fabriken und Vorposten stehen Lager der Außer-Kontrolle-Geratenen –
    /// mit Wachturm, Streifen, Schwärmen und Jägerrudeln, die weite Schleifen durchs Umland ziehen.
    /// </summary>
    public static class LifeForge
    {
        static readonly string[] CityWorkers = { "Gaertner A", "Gaertner B", "Kehrer A", "Kehrer B", "Kehrer C", "Sammler A", "Sammler B", "Flicker A", "Traeger C", "Kehrer D", "Laterne A", "Laterne B", "Bote", "Flicker D", "Gaertner D", "Laterne A" };
        static readonly string[] WoodWorkers = { "Gaertner C", "Sammler C", "Flicker C", "Sammler B", "Gaertner A", "Gaertner D", "Sammler D", "Laterne B", "Traeger A", "Gaertner B" };
        static readonly string[] HighWorkers = { "Traeger A", "Traeger B", "Flicker B", "Sammler A", "Traeger D", "Bote", "Flicker D" };
        static readonly string[] DuneWorkers = { "Sammler A", "Sammler C", "Traeger B", "Flicker A", "Sammler D", "Traeger D" };
        static readonly string[] CoastWorkers = { "Sammler B", "Kehrer B", "Sammler C", "Flicker C", "Sammler D", "Kehrer D", "Laterne A" };
        static readonly string[] Watchers = { "Posten A", "Posten B" };
        static readonly string[] Sentinels = { "Sentinel A", "Sentinel B" };
        static readonly string[] Hunters = { "Jaeger A", "Jaeger B" };
        static readonly string[] Wasps = { "Wasp A", "Wasp B" };

        static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{RobotKit.PrefabFolder}/{name}.prefab");

        static bool ValidGround(Vector2 p, CityPlan plan, out Vector3 pos)
        {
            pos = WorldMap.OnGround(p);
            if (pos.y < 1.2f) return false;
            if (WorldMap.Normal(p.x, p.y).y < 0.86f) return false;
            if (Vector2.Distance(p, WorldMap.PodSite) < 75f) return false;
            if (WorldMap.HomeOval(p.x, p.y) < 1.6f) return false;
            if (WorldMap.DistanceToPolyline(p, WorldMap.CablePath, out _, out _) < LandmarkForge.CableRadius + 5f) return false;
            float rd = WorldMap.RiverDistance(p.x, p.y, out float bed);
            if (rd < 16f && pos.y < bed + 3f) return false;
            var reg = WorldMap.Regions(p.x, p.y);
            if (reg.overgrowth + reg.neon > 0.5f && plan.LotAt(p.x, p.y, 3.5f) != null) return false;
            return true;
        }

        static RobotBrain Place(SectionContext ctx, Transform group, string prefabName, Vector2 p, int groupId, CityPlan plan, ref Rng rng)
        {
            var prefab = Load(prefabName);
            if (prefab == null) { Forge.Fail("Roboter-Prefab fehlt: " + prefabName); return null; }
            if (!ValidGround(p, plan, out Vector3 pos)) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, rng.Range(0f, 360f), 0);
            var robot = go.GetComponent<Robot>();
            robot.groupId = groupId;
            return go.GetComponent<RobotBrain>();
        }

        /// <summary>Rundweg um einen Punkt: nur Wegpunkte auf begehbarem Boden; weniger als drei gültige ergeben keinen Weg.</summary>
        static Vector3[] Loop(Vector2 c, float radius, int points, CityPlan plan, ref Rng rng, float jitter = 0.3f)
        {
            var list = new List<Vector3>();
            float start = rng.Range(0f, 360f);
            float turn = rng.Chance(0.5f) ? 1f : -1f;
            for (int i = 0; i < points; i++)
            {
                float a = (start + turn * i * 360f / points) * Mathf.Deg2Rad;
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    float r = radius * (1f - attempt * 0.2f) * rng.Range(1f - jitter, 1f + jitter);
                    Vector2 p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!ValidGround(p, plan, out Vector3 pos)) continue;
                    if (WorldMap.Hostility(p.x, p.y) < 0.05f && WorldMap.Hostility(c.x, c.y) > 0.3f) continue;   // Feinde ziehen nicht durch Zufluchten
                    list.Add(pos);
                    break;
                }
            }
            return list.Count >= 3 ? list.ToArray() : null;
        }

        /// <summary>Hin-und-her-Weg eines Lastträgers: zwei bis drei Ziele in einiger Entfernung.</summary>
        static Vector3[] Haul(Vector2 from, CityPlan plan, ref Rng rng)
        {
            var list = new List<Vector3>();
            if (!ValidGround(from, plan, out Vector3 home)) return null;
            list.Add(home);
            float a = rng.Range(0f, Mathf.PI * 2f);
            int stops = rng.Range(1, 3);
            for (int i = 0; i < stops; i++)
            {
                for (int attempt = 0; attempt < 5; attempt++)
                {
                    float d = rng.Range(38f, 95f);
                    Vector2 p = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    a += rng.Range(1.6f, 2.6f);
                    if (!ValidGround(p, plan, out Vector3 pos)) continue;
                    if (WorldMap.Hostility(p.x, p.y) > 0.4f) continue;
                    list.Add(pos);
                    break;
                }
            }
            return list.Count >= 2 ? list.ToArray() : null;
        }

        /// <summary>Stellt einen Trupp auf, der in Formation hinter seinem Anführer herzieht. Liefert die Zahl der gesetzten Maschinen.</summary>
        static int Squad(SectionContext ctx, Transform group, string[] kinds, int n, Vector2 c, float spread, int gid, Vector3[] route, CityPlan plan, ref Rng rng, string lead = null)
        {
            int placed = 0;
            for (int i = 0; i < n; i++)
            {
                string kind = i == 0 && lead != null ? lead : rng.Pick(kinds);
                Vector2 p = i == 0 ? c : c + rng.InCircle.normalized * rng.Range(spread * 0.45f, spread);
                var brain = Place(ctx, group, kind, p, gid, plan, ref rng);
                if (brain == null) continue;
                brain.squad = true;
                if (route != null) { brain.route = route; brain.routine = Routine.Patrol; }
                placed++;
            }
            return placed;
        }

        static void Prop(SectionContext ctx, Transform group, string name, Vector2 p, float yaw, float scale, float sink = 0.02f)
        {
            var prefab = PropForge.Load(name);
            if (prefab == null) return;
            if (WorldMap.Normal(p.x, p.y).y < 0.8f) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            go.transform.localScale = Vector3.one * scale;
            Vector3 n = WorldMap.Normal(p.x, p.y);
            go.transform.SetPositionAndRotation(WorldMap.OnGround(p, -sink), Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0, yaw, 0));
            Forge.SetLayerRecursive(go, ctx.worldLayer);
        }

        /// <summary>
        /// Vorposten: ein Wachturm in einem Ring aus Betonsperren, Treibstoff, Kisten und einem Aggregat; rotes Warnlicht.
        /// Darum eine Ringstreife, ein Schwarm, ein Jägerrudel auf weiter Schleife – am großen Vorposten zusätzlich ein Crusher.
        /// </summary>
        static int Camp(SectionContext ctx, int index, CityPlan plan, ref int hostile)
        {
            var o = WorldMap.Outposts[index];
            if (!ctx.Contains(o.pos)) return 0;
            var rng = new Rng(9100 + index * 131);
            var life = ctx.Group("Leben");
            var camp = Forge.Child(ctx.root, "Vorposten " + index).transform;
            int gid = 31000 + index * 10;
            int count = 0;

            // Sperrenring mit zwei Durchlässen
            const float ring = 11.5f;
            float gateA = rng.Range(0f, 360f), gateB = gateA + rng.Range(140f, 220f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, gateA)) < 24f || Mathf.Abs(Mathf.DeltaAngle(a, gateB)) < 24f) continue;
                Vector2 d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                Prop(ctx, camp, rng.Chance(0.5f) ? "Betonsperre A" : "Betonsperre B", o.pos + d * (ring + rng.Range(-0.5f, 0.5f)), 90f - a + rng.Range(-7f, 7f), rng.Range(1.15f, 1.4f), 0.05f);
            }
            // Vorräte
            Vector2 depot = o.pos + rng.InCircle.normalized * 6.5f;
            Prop(ctx, camp, "Generator", depot, rng.Range(0f, 360f), 1.3f);
            for (int i = 0; i < 5; i++) Prop(ctx, camp, rng.Chance(0.5f) ? "Fass A" : "Fass B", depot + rng.InCircle * 2.6f, rng.Range(0f, 360f), rng.Range(1f, 1.2f));
            for (int i = 0; i < 4; i++) Prop(ctx, camp, rng.Chance(0.6f) ? "Holzkiste" : "Plastikkiste", o.pos + rng.InCircle.normalized * rng.Range(5f, 9f), rng.Range(0f, 360f), rng.Range(1f, 1.5f));
            for (int i = 0; i < 3; i++) Prop(ctx, camp, "Kanister", depot + rng.InCircle * 3.2f, rng.Range(0f, 360f), 1.1f);
            Prop(ctx, camp, "Schaltkasten A", o.pos + rng.InCircle.normalized * 4.2f, rng.Range(0f, 360f), 1.2f);
            Prop(ctx, camp, "Wagen unter Plane", o.pos + rng.InCircle.normalized * (ring + 5f), rng.Range(0f, 360f), 1f);

            // rotes Warnlicht über dem Lager
            var lg = Forge.Child(camp, "Lichter");
            var l = Forge.Child(lg.transform, "Warnlicht", WorldMap.OnGround(o.pos, 7.5f)).AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.16f, 0.08f); l.intensity = 5.5f; l.range = 26f; l.shadows = LightShadows.None;

            // Besatzung
            var tower = Place(ctx, life, "Watchtower", o.pos, gid, plan, ref rng);
            if (tower != null) count++;
            var round = Loop(o.pos, 27f, 6, plan, ref rng, 0.12f);
            count += Squad(ctx, life, Sentinels, 3, o.pos + rng.InCircle.normalized * 24f, 5f, gid + 1, round, plan, ref rng);
            for (int i = 0; i < 3; i++) if (Place(ctx, life, rng.Pick(Wasps), o.pos + rng.InCircle * 16f, gid + 2, plan, ref rng) != null) count++;
            var sweep = Loop(o.pos, o.hostileRadius * 0.72f, 7, plan, ref rng, 0.25f);
            count += Squad(ctx, life, Hunters, 3, o.pos + rng.InCircle.normalized * 40f, 6f, gid + 3, sweep, plan, ref rng);
            if (o.major)
            {
                var slow = Loop(o.pos, 46f, 5, plan, ref rng, 0.15f);
                count += Squad(ctx, life, Sentinels, 3, o.pos + rng.InCircle.normalized * 44f, 9f, gid + 4, slow, plan, ref rng, "Crusher");
                // zweiter Wachturm am großen Vorposten
                if (Place(ctx, life, "Watchtower", o.pos + rng.InCircle.normalized * 19f, gid, plan, ref rng) != null) count++;
            }
            hostile += count;
            return count;
        }

        public static void BuildTile(SectionContext ctx)
        {
            var plan = CityPlan.Get();
            Transform group = null;
            const float cell = 92f;
            int count = 0, hostile = 0, crews = 0, patrols = 0;
            for (float z = ctx.rect.yMin + cell * 0.5f; z < ctx.rect.yMax; z += cell)
            for (float x = ctx.rect.xMin + cell * 0.5f; x < ctx.rect.xMax; x += cell)
            {
                int ix = Mathf.RoundToInt(x), iz = Mathf.RoundToInt(z);
                var rng = new Rng(ix * 92821 + iz * 68917 + 77);
                Vector2 c = new Vector2(x + rng.Range(-30f, 30f), z + rng.Range(-30f, 30f));
                if (!ctx.Contains(c)) continue;
                float host = WorldMap.Hostility(c.x, c.y);
                var reg = WorldMap.Regions(c.x, c.y);
                int gid = 20000 + (ix + 3000) * 97 + (iz + 3000) * 13;
                if (group == null) group = ctx.Group("Leben");

                // das Lager eines Vorpostens wird eigens gebaut
                bool inCamp = false;
                for (int i = 0; i < WorldMap.Outposts.Length; i++) if (Vector2.Distance(c, WorldMap.Outposts[i].pos) < 48f) inCamp = true;
                if (inCamp) continue;

                if (host > 0.72f)
                {
                    if (!rng.Chance(0.5f)) continue;
                    float roll = rng.Value;
                    int placed = 0;
                    if (roll < 0.34f)
                    {
                        // Streife in Formation
                        placed += Squad(ctx, group, Sentinels, rng.Range(3, 5), c, 7f, gid, Loop(c, rng.Range(24f, 40f), 5, plan, ref rng), plan, ref rng);
                    }
                    else if (roll < 0.54f)
                    {
                        int n = rng.Range(4, 7);
                        for (int i = 0; i < n; i++) if (Place(ctx, group, rng.Pick(Wasps), c + rng.InCircle * 12f, gid, plan, ref rng) != null) placed++;
                    }
                    else if (roll < 0.72f)
                    {
                        // Jägerrudel: schnell, weite Schleife
                        placed += Squad(ctx, group, Hunters, rng.Range(3, 5), c, 7f, gid, Loop(c, rng.Range(48f, 80f), 6, plan, ref rng), plan, ref rng);
                    }
                    else if (roll < 0.86f)
                    {
                        // Crusher mit Geleit
                        placed += Squad(ctx, group, Sentinels, rng.Range(3, 4), c, 11f, gid, Loop(c, rng.Range(30f, 46f), 4, plan, ref rng), plan, ref rng, "Crusher");
                    }
                    else
                    {
                        if (Place(ctx, group, "Watchtower", c, gid, plan, ref rng) != null) placed++;
                        for (int i = 0; i < 2; i++) if (Place(ctx, group, "Sentinel B", c + rng.InCircle.normalized * rng.Range(6f, 10f), gid, plan, ref rng) != null) placed++;
                    }
                    count += placed; hostile += placed;
                    if (placed > 0) patrols++;
                }
                else if (host > 0.34f)
                {
                    // Grenzgebiet: Wachstreifen alter Ordnung – und Späher der Außer-Kontrolle-Geratenen, je näher am Kern, desto öfter
                    if (!rng.Chance(0.5f)) continue;
                    float feralShare = Mathf.InverseLerp(0.34f, 0.72f, host) * 0.4f;
                    if (rng.Chance(feralShare))
                    {
                        int placed = Squad(ctx, group, Hunters, 2, c, 6f, gid, Loop(c, rng.Range(40f, 70f), 5, plan, ref rng), plan, ref rng);
                        count += placed; hostile += placed;
                        if (placed > 0) patrols++;
                    }
                    else if (rng.Chance(0.75f))
                    {
                        int placed = Squad(ctx, group, Watchers, rng.Range(2, 4), c, 5f, gid, Loop(c, rng.Range(22f, 38f), 5, plan, ref rng), plan, ref rng);
                        count += placed;
                        if (placed > 0) patrols++;
                    }
                    else
                    {
                        int n = rng.Range(1, 3);
                        for (int i = 0; i < n; i++) if (Place(ctx, group, rng.Pick(DuneWorkers), c + rng.InCircle * 6f, gid, plan, ref rng) != null) count++;
                    }
                }
                else
                {
                    float density = reg.neon > 0.4f ? 0.84f : (reg.overgrowth > 0.5f ? 0.56f : (reg.dominant == Region.Whisperwood ? 0.6f : 0.48f));
                    if (!rng.Chance(density)) continue;
                    string[] pool = reg.dominant == Region.Whisperwood ? WoodWorkers : reg.dominant == Region.Highlands ? HighWorkers : reg.dominant == Region.RustDunes ? DuneWorkers : reg.dominant == Region.DrownedCoast ? CoastWorkers : CityWorkers;
                    // ein Trupp an einer gemeinsamen Baustelle
                    int n = reg.neon > 0.4f || reg.dominant == Region.Whisperwood ? rng.Range(2, 5) : rng.Range(1, 4);
                    int placed = 0;
                    for (int i = 0; i < n; i++)
                    {
                        string kind = rng.Pick(pool);
                        Vector2 p = c + rng.InCircle * (5f + n * 1.6f);
                        var brain = Place(ctx, group, kind, p, gid, plan, ref rng);
                        if (brain == null) continue;
                        placed++;
                        // Lastträger und Boten pendeln feste Wege
                        if (kind.StartsWith("Traeger") || kind == "Bote")
                        {
                            var haul = Haul(p, plan, ref rng);
                            if (haul != null) brain.route = haul;
                        }
                    }
                    count += placed;
                    if (placed > 1) crews++;
                }
            }

            for (int i = 0; i < WorldMap.Outposts.Length; i++) count += Camp(ctx, i, plan, ref hostile);

            // Fabrikwächter an den Toren: lassen niemanden durch, der ihnen nicht geheuer ist
            for (int i = 0; i < WorldMap.Factories.Length; i++)
            {
                var f = WorldMap.Factories[i];
                float k = f.major ? 1.45f : 1f;
                Vector3 origin = new Vector3(f.pos.x, WorldMap.FactoryGround(i), f.pos.y);
                Quaternion rot = Quaternion.LookRotation(LandmarkForge.FactoryFront(i), Vector3.up);
                float yard = 150f * k;
                int guards = f.major ? 4 : 2;
                var prefab = Load("Fabrikwaechter");
                for (int g = 0; g < guards && prefab != null; g++)
                {
                    float side = g % 2 == 0 ? -1f : 1f;
                    Vector3 w = origin + rot * new Vector3(side * (11f + (g / 2) * 10f) * k, 0, yard + 9f + (g / 2) * 9f);
                    if (!ctx.Contains(new Vector2(w.x, w.z))) continue;
                    if (group == null) group = ctx.Group("Leben");
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                    go.transform.position = WorldMap.OnGround(new Vector2(w.x, w.z));
                    go.transform.rotation = rot * Quaternion.Euler(0, side * -12f, 0);
                    go.GetComponent<Robot>().groupId = 30000 + i;
                    count++;
                }
            }
            if (count > 0) Forge.Log($"Abschnitt {ctx.tx},{ctx.tz}: {count} Roboter, davon {hostile} außer Kontrolle; {crews} Arbeitstrupps, {patrols} Streifen");
        }
    }
}
