using UnityEngine;

namespace Y2555.World
{
    public enum Region { Overgrowth, Neon, Whisperwood, Highlands, RustDunes, DrownedCoast }

    public enum ZoneKind { Peaceful, Border, Hostile }

    public struct RegionSample
    {
        public float overgrowth, neon, whisperwood, highlands, dunes, coast;
        public Region dominant;
        public float this[Region r]
        {
            get
            {
                switch (r)
                {
                    case Region.Overgrowth: return overgrowth;
                    case Region.Neon: return neon;
                    case Region.Whisperwood: return whisperwood;
                    case Region.Highlands: return highlands;
                    case Region.RustDunes: return dunes;
                    default: return coast;
                }
            }
        }
    }

    /// <summary>
    /// Die Weltkarte als reine Funktion: Höhe, Regionen, Zonen, Wahrzeichen.
    /// Editor-Generatoren und Laufzeitsysteme (Minimap, Musik, Roboterverhalten) fragen dieselbe Quelle.
    /// Koordinaten in Metern, x = Ost, z = Nord, Welt reicht von -Half bis +Half.
    /// </summary>
    public static class WorldMap
    {
        public const float Size = 4096f;
        public const float Half = 2048f;
        public const int TilesPerSide = 4;
        public const float TileSize = 1024f;
        public const float SeaLevel = 0f;
        public const float TerrainBaseY = -80f;
        public const float TerrainHeight = 720f;

        // ---------------------------------------------------------------- Orte

        public static readonly Vector2 StartSite = new Vector2(-905f, -260f);
        /// <summary>Einschlagstelle der Landekapsel, kurz vor der Abbruchkante mit Blick auf die Stadt.</summary>
        public static readonly Vector2 PodSite = new Vector2(-812f, -238f);
        public static readonly Vector2 CityCenter = new Vector2(120f, 0f);
        public const float CityRadius = 820f;
        public static readonly Vector2 NeonCenter = new Vector2(330f, -60f);
        public const float NeonRadius = 270f;
        public static readonly Vector2 WoodCenter = new Vector2(-640f, 1180f);
        public static readonly Vector2 HighlandCenter = new Vector2(1180f, 1260f);
        public static readonly Vector2 DunesCenter = new Vector2(1180f, -1180f);
        public static readonly Vector2 TitanSite = new Vector2(250f, -1240f);
        public static readonly Vector2 LighthouseSite = new Vector2(-1560f, 420f);
        public static readonly Vector2 RadioSite = new Vector2(560f, 1560f);
        public static readonly Vector2 ClearingSite = new Vector2(-820f, 1250f);
        public static readonly Vector2 DamSite = new Vector2(1010f, 1010f);
        /// <summary>Richtung flussaufwärts (zum Stausee) an der Staumauer.</summary>
        public static readonly Vector2 DamUpstream = new Vector2(0.76f, 0.65f);
        public static readonly Vector2 LakeCenter = new Vector2(1118f, 1104f);
        public const float LakeLevel = 126f;
        public static readonly Vector2 ElevatorAnchor = new Vector2(1500f, 1640f);
        public static readonly Vector2 FreighterSite = new Vector2(1500f, -700f);
        public static readonly Vector2 SolarFieldSite = new Vector2(760f, -1560f);
        public static readonly Vector2 AtlasSite = new Vector2(1010f, -860f);
        public const float SolarGround = 54f;

        /// <summary>Das Zuhause des Spielers: ovale Lichtung tief im Flüsterwald, von einem Spiegelring umschlossen.</summary>
        public static readonly Vector2 HomeSite = new Vector2(-310f, 1105f);
        /// <summary>Richtung der langen Achse der Lichtung (Grad, von +x zur +z-Achse gedreht).</summary>
        public const float HomeAxisDeg = 24f;
        /// <summary>Halbachsen der baumfreien Lichtung und des Spiegelrings darin.</summary>
        public const float HomeA = 47f, HomeB = 33f, HomeRingA = 41f, HomeRingB = 27.5f;
        public const float HomeGround = 53f;
        /// <summary>Nur für die Vermessung im Editor: Gelände ohne die Einebnung des Zuhauses.</summary>
        public static bool NaturalOnly;

        /// <summary>Lage im Koordinatensystem der Lichtung: x entlang der langen Achse, y quer dazu.</summary>
        public static Vector2 HomeLocal(float x, float z)
        {
            float dx = x - HomeSite.x, dz = z - HomeSite.y;
            float c = Mathf.Cos(HomeAxisDeg * Mathf.Deg2Rad), s = Mathf.Sin(HomeAxisDeg * Mathf.Deg2Rad);
            return new Vector2(dx * c + dz * s, -dx * s + dz * c);
        }

        /// <summary>Weltpunkt (xz) zu einer Lage im Koordinatensystem der Lichtung.</summary>
        public static Vector2 HomeWorld(float u, float v)
        {
            float c = Mathf.Cos(HomeAxisDeg * Mathf.Deg2Rad), s = Mathf.Sin(HomeAxisDeg * Mathf.Deg2Rad);
            return new Vector2(HomeSite.x + u * c - v * s, HomeSite.y + u * s + v * c);
        }

        /// <summary>Ovalmaß der Lichtung: 1 auf ihrem Rand, kleiner innen, größer außen.</summary>
        public static float HomeOval(float x, float z)
        {
            Vector2 l = HomeLocal(x, z);
            return Mathf.Sqrt(l.x * l.x / (HomeA * HomeA) + l.y * l.y / (HomeB * HomeB));
        }

        /// <summary>Ovalmaß des Spiegelrings: 1 auf dem Ring, kleiner auf dem Grundstück.</summary>
        public static float HomeRingOval(float x, float z)
        {
            Vector2 l = HomeLocal(x, z);
            return Mathf.Sqrt(l.x * l.x / (HomeRingA * HomeRingA) + l.y * l.y / (HomeRingB * HomeRingB));
        }

        public struct Factory { public string name; public Vector2 pos; public float hostileRadius; public float borderRadius; public bool major; }

        public static readonly Factory[] Factories =
        {
            new Factory { name = "SCHMELZE-IX", pos = new Vector2(1420f, -1380f), hostileRadius = 430f, borderRadius = 640f, major = true },
            new Factory { name = "WERK NORDGRAT", pos = new Vector2(1500f, 560f), hostileRadius = 330f, borderRadius = 520f },
            new Factory { name = "DOCK 7", pos = new Vector2(-690f, -1500f), hostileRadius = 320f, borderRadius = 500f },
        };

        /// <summary>Feindlicher Vorposten: ein befestigtes Lager außer Kontrolle geratener Maschinen, mit Wachturm und Besatzung.</summary>
        public struct Outpost { public Vector2 pos; public float hostileRadius; public float borderRadius; public bool major; }

        /// <summary>
        /// Vorposten über die ganze Welt verteilt – auch rund um den Flüsterwald, in dem das Zuhause liegt (500–750 m entfernt):
        /// Wer sein Grundstück verlässt, hat es nicht weit bis zum Feind. Die Plätze sind festes, ebenes Land fern der Zufluchten.
        /// </summary>
        public static readonly Outpost[] Outposts =
        {
            new Outpost { pos = new Vector2(10f, 1630f), hostileRadius = 150f, borderRadius = 260f },
            new Outpost { pos = new Vector2(-590f, 670f), hostileRadius = 140f, borderRadius = 245f },
            new Outpost { pos = new Vector2(-530f, 1810f), hostileRadius = 150f, borderRadius = 260f },
            new Outpost { pos = new Vector2(-1010f, 430f), hostileRadius = 170f, borderRadius = 300f, major = true },
            new Outpost { pos = new Vector2(-1070f, 1810f), hostileRadius = 150f, borderRadius = 260f },
            new Outpost { pos = new Vector2(-1610f, 970f), hostileRadius = 150f, borderRadius = 260f },
            new Outpost { pos = new Vector2(-1610f, 1570f), hostileRadius = 140f, borderRadius = 250f },
            new Outpost { pos = new Vector2(-1610f, -410f), hostileRadius = 170f, borderRadius = 300f, major = true },
            new Outpost { pos = new Vector2(970f, -410f), hostileRadius = 170f, borderRadius = 300f, major = true },
            new Outpost { pos = new Vector2(1750f, -410f), hostileRadius = 150f, borderRadius = 260f },
            new Outpost { pos = new Vector2(1690f, 1510f), hostileRadius = 170f, borderRadius = 300f, major = true },
            new Outpost { pos = new Vector2(430f, -1850f), hostileRadius = 150f, borderRadius = 260f },
        };

        public struct Haven { public string name; public Vector2 pos; public float radius; }

        /// <summary>Friedliche Zonen mit Respawn-Punkt.</summary>
        public static readonly Haven[] Havens =
        {
            new Haven { name = "Landeplatz", pos = StartSite, radius = 330f },
            new Haven { name = "Titan", pos = TitanSite, radius = 260f },
            new Haven { name = "Lichtung", pos = ClearingSite, radius = 280f },
            new Haven { name = "Leuchtturm", pos = LighthouseSite, radius = 240f },
            new Haven { name = "Funkstation", pos = RadioSite, radius = 230f },
            new Haven { name = "Altmarkt", pos = new Vector2(60f, 120f), radius = 190f },
            new Haven { name = "Zuhause", pos = HomeSite, radius = 210f },
        };

        /// <summary>Verlauf des abgestürzten Weltraumlift-Kabels (Stützpunkte, xz).</summary>
        public static readonly Vector2[] CablePath =
        {
            new Vector2(1500f, 1640f), new Vector2(1440f, 1330f), new Vector2(1310f, 1010f), new Vector2(1190f, 700f),
            new Vector2(1130f, 380f), new Vector2(1010f, 90f), new Vector2(980f, -240f), new Vector2(900f, -560f),
            new Vector2(720f, -830f), new Vector2(640f, -1130f), new Vector2(520f, -1420f), new Vector2(480f, -1760f), new Vector2(380f, -2040f)
        };

        /// <summary>Flusslauf vom Stausee im Hochland zur Küste. w = Sohlenhöhe.</summary>
        public static readonly Vector3[] RiverPath =
        {
            new Vector3(1010f, 96f, 1010f), new Vector3(880f, 60f, 900f), new Vector3(700f, 44f, 800f), new Vector3(480f, 33f, 690f),
            new Vector3(250f, 25f, 560f), new Vector3(40f, 18f, 430f), new Vector3(-190f, 13f, 330f), new Vector3(-420f, 9.5f, 250f),
            new Vector3(-640f, 7f, 120f), new Vector3(-900f, 4.5f, 60f), new Vector3(-1150f, 2.2f, 150f), new Vector3(-1380f, 0.2f, 120f),
            new Vector3(-1650f, -3f, 60f)
        };

        /// <summary>Alter Highway: Ring um die Stadt mit Ästen in die Regionen.</summary>
        public static readonly Vector2[][] Highways =
        {
            new[] { new Vector2(-1250f, -330f), new Vector2(-980f, -470f), new Vector2(-700f, -560f), new Vector2(-380f, -700f), new Vector2(-60f, -820f), new Vector2(260f, -880f), new Vector2(560f, -820f), new Vector2(830f, -620f), new Vector2(960f, -330f), new Vector2(1000f, 0f), new Vector2(920f, 330f), new Vector2(740f, 590f) },
            new[] { new Vector2(260f, -880f), new Vector2(330f, -1080f), new Vector2(520f, -1250f), new Vector2(820f, -1330f), new Vector2(1120f, -1320f), new Vector2(1330f, -1370f) },
            new[] { new Vector2(-700f, -560f), new Vector2(-740f, -820f), new Vector2(-720f, -1120f), new Vector2(-690f, -1400f) },
            new[] { new Vector2(740f, 590f), new Vector2(940f, 640f), new Vector2(1190f, 560f), new Vector2(1420f, 560f) },
            new[] { new Vector2(-1250f, -330f), new Vector2(-1420f, -120f), new Vector2(-1490f, 180f), new Vector2(-1540f, 400f) },
        };

        /// <summary>Magnetbahntrasse: aufgeständert, quer durch die Karte.</summary>
        public static readonly Vector2[] MaglevPath =
        {
            new Vector2(-1500f, -980f), new Vector2(-1180f, -760f), new Vector2(-860f, -520f), new Vector2(-560f, -300f), new Vector2(-300f, -150f),
            new Vector2(-40f, -60f), new Vector2(240f, 40f), new Vector2(500f, 190f), new Vector2(700f, 420f), new Vector2(780f, 720f),
            new Vector2(700f, 1040f), new Vector2(600f, 1340f), new Vector2(560f, 1500f)
        };

        // ---------------------------------------------------------------- Rauschen

        static float N(float x, float z) => Mathf.PerlinNoise(x + 9731.3f, z + 4177.9f);

        static float Fbm(float x, float z, int octaves, float lacunarity = 2.02f, float gain = 0.5f)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * N(x, z);
                norm += amp;
                x = x * lacunarity + 31.7f; z = z * lacunarity + 17.3f;
                amp *= gain;
            }
            return sum / norm;
        }

        static float Ridged(float x, float z, int octaves)
        {
            float sum = 0f, amp = 0.5f, norm = 0f, prev = 1f;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1f - Mathf.Abs(N(x, z) * 2f - 1f);
                n *= n;
                sum += amp * n * prev;
                norm += amp;
                prev = Mathf.Clamp01(n * 1.4f);
                x = x * 2.07f + 13.1f; z = z * 2.07f + 71.9f;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        static float Smooth(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

        // ---------------------------------------------------------------- Küste

        /// <summary>Küstenfeld: > 0 Land, < 0 Meer (ungefähr in Metern Abstand zur Uferlinie).</summary>
        public static float ShoreDistance(float x, float z)
        {
            float wob = (Fbm(x * 0.0016f, z * 0.0016f, 3) - 0.5f) * 520f + (Fbm(x * 0.006f, z * 0.006f, 2) - 0.5f) * 90f;
            // Westküste mit Bucht im Südwesten, Südrand läuft ins Meer aus
            float west = x + 1620f + wob;
            float bay = Vector2.Distance(new Vector2(x, z), new Vector2(-1500f, -1450f)) - 620f + wob * 0.6f;
            float south = z + 1990f + wob * 0.4f + Mathf.Max(0f, -x - 300f) * 0.12f;
            float d = Mathf.Min(west, Mathf.Min(bay, south));
            return d;
        }

        // ---------------------------------------------------------------- Regionen

        public static RegionSample Regions(float x, float z)
        {
            float wx = x + (Fbm(x * 0.0021f + 5f, z * 0.0021f, 3) - 0.5f) * 420f;
            float wz = z + (Fbm(x * 0.0021f, z * 0.0021f + 9f, 3) - 0.5f) * 420f;
            var p = new Vector2(wx, wz);

            float city = Mathf.Exp(-Mathf.Pow(Vector2.Distance(p, CityCenter) / (CityRadius * 0.92f), 4f) * 1.1f);
            float wood = Mathf.Exp(-Mathf.Pow(Vector2.Distance(p, WoodCenter) / 1050f, 2f) * 1.6f);
            float high = Mathf.Exp(-Mathf.Pow(Vector2.Distance(p, HighlandCenter) / 1100f, 2f) * 1.5f);
            float dune = Mathf.Exp(-Mathf.Pow(Vector2.Distance(p, DunesCenter) / 1120f, 2f) * 1.5f);
            float shore = ShoreDistance(x, z);
            float coast = Mathf.Clamp01(1f - shore / 330f);
            coast *= coast;
            // Übergangsland zwischen den Regionen: Grasland, gehört zu Wald/Hochland je nach Nähe
            float sum = city * 2.4f + wood + high + dune + coast * 2.2f + 0.0001f;
            var s = new RegionSample
            {
                overgrowth = city * 2.4f / sum,
                whisperwood = wood / sum,
                highlands = high / sum,
                dunes = dune / sum,
                coast = coast * 2.2f / sum,
            };
            float neon = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, z), NeonCenter) / NeonRadius);
            s.neon = Mathf.SmoothStep(0f, 1f, neon * 3f) * s.overgrowth;
            s.overgrowth -= s.neon * 0.85f;

            float best = s.overgrowth; s.dominant = Region.Overgrowth;
            if (s.neon > best) { best = s.neon; s.dominant = Region.Neon; }
            if (s.whisperwood > best) { best = s.whisperwood; s.dominant = Region.Whisperwood; }
            if (s.highlands > best) { best = s.highlands; s.dominant = Region.Highlands; }
            if (s.dunes > best) { best = s.dunes; s.dominant = Region.RustDunes; }
            if (s.coast > best) { s.dominant = Region.DrownedCoast; }
            return s;
        }

        // ---------------------------------------------------------------- Zonen

        /// <summary>0 = friedlich, 0.5 = Grenzgebiet, 1 = feindlich. Stetig, damit Licht und Musik weich kippen.</summary>
        public static float Hostility(float x, float z)
        {
            var p = new Vector2(x, z);
            float h = 0.22f;
            for (int i = 0; i < Factories.Length; i++)
            {
                float d = Vector2.Distance(p, Factories[i].pos);
                float f = d < Factories[i].hostileRadius ? 1f : Mathf.Lerp(1f, 0.22f, Smooth(Factories[i].hostileRadius, Factories[i].borderRadius * 1.25f, d));
                h = Mathf.Max(h, f);
            }
            for (int i = 0; i < Outposts.Length; i++)
            {
                float d = Vector2.Distance(p, Outposts[i].pos);
                if (d > Outposts[i].borderRadius * 1.25f) continue;
                float f = d < Outposts[i].hostileRadius ? 1f : Mathf.Lerp(1f, 0.22f, Smooth(Outposts[i].hostileRadius, Outposts[i].borderRadius * 1.25f, d));
                h = Mathf.Max(h, f);
            }
            // Wilde Landstriche weit weg von allem sind Grenzgebiet
            float calm = 0f;
            for (int i = 0; i < Havens.Length; i++)
            {
                float d = Vector2.Distance(p, Havens[i].pos);
                calm = Mathf.Max(calm, 1f - Smooth(Havens[i].radius * 0.75f, Havens[i].radius * 1.5f, d));
            }
            h = Mathf.Lerp(h, 0f, calm * (h > 0.75f ? 0.25f : 1f));
            return Mathf.Clamp01(h);
        }

        public static ZoneKind Zone(float x, float z)
        {
            float h = Hostility(x, z);
            return h > 0.72f ? ZoneKind.Hostile : (h > 0.34f ? ZoneKind.Border : ZoneKind.Peaceful);
        }

        public static int NearestHaven(Vector3 pos)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < Havens.Length; i++)
            {
                float d = Vector2.SqrMagnitude(new Vector2(pos.x, pos.z) - Havens[i].pos);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        // ---------------------------------------------------------------- Linien

        public static float DistanceToPolyline(Vector2 p, Vector2[] line, out float t, out int segment)
        {
            float best = float.MaxValue; t = 0f; segment = 0;
            for (int i = 0; i < line.Length - 1; i++)
            {
                Vector2 a = line[i], b = line[i + 1], ab = b - a;
                float u = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = Vector2.SqrMagnitude(a + ab * u - p);
                if (d < best) { best = d; t = u; segment = i; }
            }
            return Mathf.Sqrt(best);
        }

        static Vector2[] riverXZ;

        /// <summary>Abstand zum Fluss und Sohlenhöhe an der nächsten Stelle.</summary>
        public static float RiverDistance(float x, float z, out float bedHeight)
        {
            if (riverXZ == null)
            {
                riverXZ = new Vector2[RiverPath.Length];
                for (int i = 0; i < RiverPath.Length; i++) riverXZ[i] = new Vector2(RiverPath[i].x, RiverPath[i].z);
            }
            // Mäander
            float mx = x + Mathf.Sin(z * 0.011f) * 26f + Mathf.Sin(x * 0.007f + 1.3f) * 18f;
            float mz = z + Mathf.Sin(x * 0.012f + 2.1f) * 26f;
            float d = DistanceToPolyline(new Vector2(mx, mz), riverXZ, out float t, out int seg);
            bedHeight = Mathf.Lerp(RiverPath[seg].y, RiverPath[seg + 1].y, t);
            return d;
        }

        public static float HighwayDistance(float x, float z)
        {
            float best = float.MaxValue;
            var p = new Vector2(x, z);
            for (int i = 0; i < Highways.Length; i++)
                best = Mathf.Min(best, DistanceToPolyline(p, Highways[i], out _, out _));
            return best;
        }

        // ---------------------------------------------------------------- Höhe

        /// <summary>Stadtboden: flache Platten auf leicht unterschiedlichen Ebenen.</summary>
        public static float CityFloor(float x, float z)
        {
            float broad = Fbm(x * 0.0012f + 40f, z * 0.0012f, 2);
            float v = broad * 5f;
            float fl = Mathf.Floor(v);
            float terrace = fl + Smooth(0.3f, 0.7f, v - fl);
            return 12f + terrace * 2.5f;
        }

        public static float Height(float x, float z)
        {
            RegionSample r = Regions(x, z);

            // Naturhöhen je Region
            float rolling = Fbm(x * 0.0023f, z * 0.0023f, 5);
            float detail = Fbm(x * 0.011f, z * 0.011f, 4) - 0.5f;
            float micro = Fbm(x * 0.06f, z * 0.06f, 2) - 0.5f;

            float woodH = 26f + rolling * 62f + detail * 9f + micro * 1.2f;

            float massifShape = Fbm(x * 0.0011f + 11f, z * 0.0011f + 3f, 4);
            float ridge = Ridged(x * 0.0017f + 3.3f, z * 0.0017f + 7.1f, 5);
            float massif = Smooth(0.2f, 0.95f, r.highlands);
            float mountain = Mathf.Pow(Mathf.Clamp01(massifShape * 1.25f), 1.7f) * (0.5f + 0.8f * ridge);
            float highH = 46f + rolling * 52f + mountain * 640f * massif + detail * 14f * (0.4f + mountain) + micro * 2f;

            // Dünen: gerichtete Kämme, vom Wind von Westen aufgeschoben
            float dwarp = Fbm(x * 0.003f, z * 0.003f, 3) * 6.283f;
            float dx = x * 0.016f + Mathf.Sin(z * 0.004f + dwarp) * 2.4f;
            float crest = Mathf.Abs(Mathf.Sin(dx)) ;
            crest = 1f - Mathf.Pow(1f - crest, 1.7f);
            float duneBig = Fbm(x * 0.0019f + 77f, z * 0.0019f, 3);
            float duneH = 20f + duneBig * 46f + crest * (7f + 16f * duneBig) + Fbm(x * 0.04f, z * 0.05f, 2) * 1.6f;

            float cityH = CityFloor(x, z);

            float plainH = 16f + rolling * 30f + detail * 6f + micro * 0.8f;

            float land = r.overgrowth + r.neon;
            float natural = woodH * r.whisperwood + highH * r.highlands + duneH * r.dunes + plainH * r.coast;
            float naturalW = r.whisperwood + r.highlands + r.dunes + r.coast;
            float h = naturalW > 1e-4f ? natural / naturalW : plainH;
            // Stadtplatte greift hart durch, damit Straßen eben bleiben
            float cityBlend = Smooth(0.30f, 0.62f, land);
            h = Mathf.Lerp(h, cityH, cityBlend);

            // Landeplatz: Hochfläche, deren Abbruchkante wenige Schritte vor der Kapsel zur Stadt hin abfällt
            {
                float sx = x - StartSite.x, sz = z - StartSite.y;
                float d = Mathf.Sqrt(sx * sx + sz * sz * 0.55f);
                float plateau = 1f - Smooth(150f, 420f, d);
                float top = 74f + (Fbm(x * 0.008f, z * 0.008f, 3) - 0.5f) * 6f;
                float ex = x - PodSite.x + (Fbm(z * 0.012f, 3.3f, 2) - 0.5f) * 26f;
                float edge = Smooth(30f, 84f, ex);
                float target = Mathf.Lerp(top, h, edge * 0.94f);
                h = Mathf.Lerp(h, target, plateau);
            }

            // Einschlag der Landekapsel: von Westen eine Schleifspur, zur Stadt hin offen
            {
                float px = x - PodSite.x, pz = z - PodSite.y;
                float d = Mathf.Sqrt(px * px + pz * pz);
                if (d < 40f)
                {
                    float bowl = 1f - Smooth(0f, 7.5f, d);
                    float west = Mathf.Clamp01(-px / Mathf.Max(d, 0.01f));           // 1 = westlich der Kapsel
                    float rim = Mathf.Exp(-Mathf.Pow((d - 8.5f) / 2.4f, 2f)) * west;
                    // Furche, die die Kapsel beim Aufsetzen gezogen hat
                    float trench = px < 0f ? Mathf.Exp(-Mathf.Pow(pz / 3.2f, 2f)) * (1f - Smooth(8f, 38f, -px)) : 0f;
                    h += -0.9f * bowl + 0.8f * rim - 0.7f * trench;
                    // nach Osten fällt der Boden sanft zur Kante ab, damit der Blick frei ist
                    if (px > 0f) h -= Smooth(2f, 30f, px) * 1.6f * (1f - Smooth(26f, 40f, d));
                }
            }

            // Titan-Senke: der Koloss liegt in einer flachen Mulde
            {
                float d = Vector2.Distance(new Vector2(x, z), TitanSite);
                float bowl = 1f - Smooth(140f, 420f, d);
                h = Mathf.Lerp(h, 22f + micro * 1.5f, bowl * 0.85f);
            }

            // Fabrikgelände eben
            for (int i = 0; i < Factories.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(x, z), Factories[i].pos);
                float flat = 1f - Smooth(170f, 430f, d);
                if (flat > 0f)
                {
                    float baseH = FactoryGround(i);
                    h = Mathf.Lerp(h, baseH, flat);
                }
            }

            // Zuhause: die Lichtung liegt eben, der Wald drumherum läuft weich in das alte Gelände aus
            {
                float hx = x - HomeSite.x, hz = z - HomeSite.y;
                if (!NaturalOnly && hx * hx + hz * hz < 130f * 130f)
                {
                    float o = HomeOval(x, z);
                    float flat = 1f - Smooth(1.1f, 2.5f, o);
                    h = Mathf.Lerp(h, HomeGround, flat);
                }
            }

            // Sonnenkraftwerk: Turm, Tanks und Maschinenhaus stehen auf einer ebenen Platte zwischen den Dünen
            {
                float sx = x - SolarFieldSite.x, sz = z - SolarFieldSite.y;
                float d2 = sx * sx + sz * sz;
                if (d2 < 120f * 120f)
                {
                    float flat = 1f - Smooth(44f, 120f, Mathf.Sqrt(d2));
                    h = Mathf.Lerp(h, SolarGround, flat);
                }
            }

            // Highway-Trasse einebnen (nur außerhalb der Stadtplatte)
            {
                float hd = HighwayDistance(x, z);
                if (hd < 46f && cityBlend < 0.5f)
                {
                    float smooth = Fbm(x * 0.0019f, z * 0.0019f, 2);
                    float roadBlend = 1f - Smooth(11f, 46f, hd);
                    float eased = h - detail * 9f * 0.9f - micro;
                    h = Mathf.Lerp(h, eased, roadBlend * 0.9f);
                    _ = smooth;
                }
            }

            // Fluss
            {
                float rd = RiverDistance(x, z, out float bed);
                float valleyWidth = 150f + Mathf.Max(0f, h - bed) * 1.7f;
                if (rd < valleyWidth)
                {
                    float bank = Smooth(13f, valleyWidth, rd);
                    float valley = Mathf.Lerp(bed + 1.4f, Mathf.Max(h, bed + 2.5f), bank);
                    float channel = Smooth(0f, 13f, rd);
                    float carved = Mathf.Lerp(bed - 2.4f, valley, channel);
                    h = Mathf.Min(h, carved) * 1f;
                    if (h > carved) h = carved;
                }
            }

            // Stausee im Hochland: oberhalb der Staumauer liegt das Tal unter Wasser
            {
                float d = Vector2.Distance(new Vector2(x, z), LakeCenter);
                float lake = 1f - Smooth(70f, 240f, d);
                // nur flussaufwärts der Mauer
                float side = Vector2.Dot(new Vector2(x, z) - DamSite, DamUpstream);
                lake *= Smooth(-6f, 22f, side);
                // nur das Tal wird geflutet: Hänge, die über dem Spiegel liegen, bleiben stehen (sonst schneidet das Becken eine gerade Kante in die Berge)
                lake *= 1f - Smooth(LakeLevel + 3f, LakeLevel + 34f, h);
                if (lake > 0f) h = Mathf.Lerp(h, Mathf.Min(h, LakeLevel - 20f + (1f - lake) * 26f), lake);
            }

            // Küste: Land taucht ins Meer
            float shore = ShoreDistance(x, z);
            if (shore < 260f)
            {
                float beach = Smooth(-40f, 260f, shore);
                float under = Mathf.Lerp(-34f, 1.5f, Smooth(-420f, 30f, shore)) + micro * 0.8f + detail * 2.5f * Smooth(0f, -200f, shore);
                h = Mathf.Lerp(under, h, beach * beach);
            }

            return h;
        }

        public static float FactoryGround(int index)
        {
            // feste Geländehöhen der Fabrikhöfe
            switch (index)
            {
                case 0: return 34f;
                case 1: return 118f;
                default: return 9f;
            }
        }

        public static Vector3 OnGround(Vector2 p, float lift = 0f) => new Vector3(p.x, Height(p.x, p.y) + lift, p.y);
        public static Vector3 OnGround(float x, float z, float lift = 0f) => new Vector3(x, Height(x, z) + lift, z);

        public static Vector3 Normal(float x, float z)
        {
            float e = 2f;
            float hx = Height(x + e, z) - Height(x - e, z);
            float hz = Height(x, z + e) - Height(x, z - e);
            return new Vector3(-hx, 2f * e, -hz).normalized;
        }

        public static bool InWorld(float x, float z, float margin = 0f) =>
            x > -Half + margin && x < Half - margin && z > -Half + margin && z < Half - margin;

        public static Vector2Int TileOf(float x, float z)
        {
            int tx = Mathf.Clamp(Mathf.FloorToInt((x + Half) / TileSize), 0, TilesPerSide - 1);
            int tz = Mathf.Clamp(Mathf.FloorToInt((z + Half) / TileSize), 0, TilesPerSide - 1);
            return new Vector2Int(tx, tz);
        }

        public static Vector3 TileOrigin(int tx, int tz) => new Vector3(-Half + tx * TileSize, TerrainBaseY, -Half + tz * TileSize);

        public static string RegionName(Region r)
        {
            switch (r)
            {
                case Region.Overgrowth: return "THE OVERGROWTH";
                case Region.Neon: return "NEON DISTRICT";
                case Region.Whisperwood: return "WHISPERWOOD";
                case Region.Highlands: return "THE HIGHLANDS";
                case Region.RustDunes: return "THE RUST DUNES";
                default: return "THE DROWNED COAST";
            }
        }
    }
}
