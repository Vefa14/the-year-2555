using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Küste und Horizont: Felsinseln mit Steilküsten und grünen Hochflächen, Gebirgszüge mit Graten und Schnee, versunkene Hochhäuser.</summary>
    public static partial class LandmarkForge
    {
        static float Fbm(float x, float z, int octaves)
        {
            float a = 0.5f, f = 1f, s = 0f;
            for (int i = 0; i < octaves; i++) { s += a * Mathf.PerlinNoise(x * f + 17.3f, z * f + 9.1f); a *= 0.5f; f *= 2.03f; }
            return s;
        }

        static float Ridged(float x, float z, int octaves)
        {
            float a = 0.5f, f = 1f, s = 0f;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1f - Mathf.Abs(Mathf.PerlinNoise(x * f + 3.7f, z * f + 41.9f) * 2f - 1f);
                s += a * n * n; a *= 0.5f; f *= 2.1f;
            }
            return s;
        }

        /// <summary>Felsinsel: unregelmäßiger Umriss, Steilküste, zerfurchte Flanken; Hochflächen bewachsen.</summary>
        static void IslandRock(MeshBuilder mb, Vector3 center, float radius, float height, ref Rng rng)
        {
            const int seg = 44, rings = 16;
            float ox = rng.Range(0f, 90f), oz = rng.Range(0f, 90f);
            float mesa = rng.Value < 0.45f ? rng.Range(0.6f, 1f) : rng.Range(0f, 0.35f);
            float k = 2.6f / Mathf.Max(radius, 1f);
            var pos = new Vector3[(rings + 1) * (seg + 1)];
            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;                              // 0 Fuß unter Wasser, 1 Mitte
                for (int i = 0; i <= seg; i++)
                {
                    float a = (float)(i % seg) / seg * Mathf.PI * 2f;
                    float outline = 0.62f + 0.7f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.3f + ox, Mathf.Sin(a) * 1.3f + oz);
                    float rr = radius * (1f - t) * outline;
                    float x = Mathf.Cos(a) * rr, z = Mathf.Sin(a) * rr;
                    float cliff = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.36f, t)) * (0.82f + 0.18f * t);
                    float peak = Mathf.Pow(t, 1.35f);
                    float profile = Mathf.Lerp(peak, cliff, mesa);
                    float rough = 0.7f + 0.6f * Fbm(x * k + ox, z * k + oz, 4);
                    float crag = Ridged(x * k * 2.3f + oz, z * k * 2.3f + ox, 3) * 0.16f * profile;
                    float y = -18f + (height + 18f) * (profile * rough + crag);
                    pos[r * (seg + 1) + i] = center + new Vector3(x, y, z);
                }
            }
            int first = mb.positions.Count;
            var saved = mb.color;
            for (int r = 0; r <= rings; r++)
                for (int i = 0; i <= seg; i++)
                {
                    int ia = Mathf.Max(r - 1, 0) * (seg + 1) + i, ib = Mathf.Min(r + 1, rings) * (seg + 1) + i;
                    int ic = r * (seg + 1) + (i + seg - 1) % seg, id = r * (seg + 1) + (i + 1) % seg;
                    Vector3 n = Vector3.Cross(pos[id] - pos[ic], pos[ib] - pos[ia]).normalized;
                    if (n.y < 0f) n = -n;
                    Vector3 p = pos[r * (seg + 1) + i];
                    float green = Mathf.Clamp01((n.y - 0.7f) * 4f) * Mathf.Clamp01((p.y - center.y - 6f) / 10f);
                    mb.color = new Color(saved.r, Mathf.Lerp(0.6f, 1f, Mathf.Clamp01((p.y - center.y + 10f) / 40f)), saved.b, green);
                    mb.Vert(p, n, new Vector2((float)i / seg * 8f, (float)r / rings * 4f));
                }
            mb.color = saved;
            for (int r = 0; r < rings; r++)
                for (int i = 0; i < seg; i++)
                {
                    int a = first + r * (seg + 1) + i, b = a + seg + 1;
                    mb.Tri(a, b, b + 1);
                    mb.Tri(a, b + 1, a + 1);
                }
        }

        /// <summary>Gebirgszug am Horizont als Höhenfeld: Vorberge, zerklüftete Grate, Schnee auf den höchsten Lagen.</summary>
        static void RidgeField(MeshBuilder rock, MeshBuilder snow, float fromDeg, float toDeg, float dist, float height, ref Rng rng)
        {
            const int cols = 150, rows = 14;
            const float depth = 1900f;
            float ox = rng.Range(0f, 50f);
            var pos = new Vector3[(rows + 1) * (cols + 1)];
            var hgt = new float[(rows + 1) * (cols + 1)];
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= cols; c++)
                {
                    float u = (float)c / cols, v = (float)r / rows;
                    float a = Mathf.Lerp(fromDeg, toDeg, u) * Mathf.Deg2Rad;
                    float edge = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.6f);
                    float profile = Mathf.Pow(Mathf.Sin(Mathf.Pow(v, 0.72f) * Mathf.PI), 1.2f);
                    float chain = 0.3f + 0.7f * Mathf.PerlinNoise(u * 8f + ox, 0.3f);
                    float h = height * edge * profile * chain * (0.35f + 1.05f * Ridged(u * 13f + ox, v * 2.4f + ox * 0.3f, 5));
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    pos[r * (cols + 1) + c] = dir * (dist + v * depth) + Vector3.up * (h - 20f);
                    hgt[r * (cols + 1) + c] = h;
                }
            int first = rock.positions.Count;
            var normals = new Vector3[pos.Length];
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= cols; c++)
                {
                    int ia = Mathf.Max(r - 1, 0) * (cols + 1) + c, ib = Mathf.Min(r + 1, rows) * (cols + 1) + c;
                    int ic = r * (cols + 1) + Mathf.Max(c - 1, 0), id = r * (cols + 1) + Mathf.Min(c + 1, cols);
                    Vector3 n = Vector3.Cross(pos[ib] - pos[ia], pos[id] - pos[ic]).normalized;
                    if (n.y < 0f) n = -n;
                    normals[r * (cols + 1) + c] = n;
                    rock.Vert(pos[r * (cols + 1) + c], n, new Vector2((float)c / cols * 40f, (float)r / rows * 6f));
                }
            float snowLine = height * 0.5f;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int i0 = r * (cols + 1) + c, i1 = i0 + cols + 1;
                    // Dreiecke so drehen, dass sie nach oben zeigen
                    Vector3 fn = Vector3.Cross(pos[i1] - pos[i0], pos[i0 + 1] - pos[i0]);
                    if (fn.y >= 0f) { rock.Tri(first + i0, first + i1, first + i1 + 1); rock.Tri(first + i0, first + i1 + 1, first + i0 + 1); }
                    else { rock.Tri(first + i0, first + i1 + 1, first + i1); rock.Tri(first + i0, first + i0 + 1, first + i1 + 1); }
                    float hMin = Mathf.Min(Mathf.Min(hgt[i0], hgt[i0 + 1]), Mathf.Min(hgt[i1], hgt[i1 + 1]));
                    float line = snowLine * (0.85f + 0.3f * Mathf.PerlinNoise(c * 0.31f + ox, r * 0.7f));
                    if (hMin < line) continue;
                    // Schnee liegt nur auf flacheren Stellen
                    if (normals[i0].y < 0.5f) continue;
                    Vector3 a = pos[i0] + normals[i0] * 3f, b = pos[i1] + normals[i1] * 3f, cc = pos[i1 + 1] + normals[i1 + 1] * 3f, d = pos[i0 + 1] + normals[i0 + 1] * 3f;
                    Vector3 sn = (normals[i0] + normals[i1 + 1]).normalized;
                    if (fn.y >= 0f) snow.Quad(a, b, cc, d, sn, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    else snow.Quad(a, d, cc, b, sn, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
        }

        /// <summary>
        /// Versunkenes Hochhaus: geneigter Schaft, Rücksprünge, abgebrochene Krone aus Stützen und Deckenresten,
        /// Algengürtel in der Brandungszone, Ranken, Dachaufbauten.
        /// </summary>
        static void SunkenTower(MeshBuilder facade, MeshBuilder roof, MeshBuilder algae, MeshBuilder steel, MeshBuilder vines, Vector3 basePos, Quaternion tilt, float w, float d, float h, ref Rng rng)
        {
            void At(MeshBuilder mb) { mb.Push(); mb.Translate(basePos); mb.Rotate(tilt); }
            At(facade);
            FacadeBox(facade, w, d, h, rng.Value);
            facade.Pop();
            // Rücksprung oder abgebrochene Krone
            bool broken = rng.Chance(0.6f);
            float topY = h;
            if (!broken)
            {
                float h2 = h * rng.Range(0.15f, 0.3f);
                At(facade); FacadeBox(facade, w * 0.7f, d * 0.7f, h2, rng.Value, h); facade.Pop();
                At(roof);
                roof.Box(new Vector3(0, h + 0.4f, 0), new Vector3(w + 0.6f, 0.8f, d + 0.6f), 0.15f);
                roof.Box(new Vector3(0, h + h2 + 0.4f, 0), new Vector3(w * 0.7f + 0.6f, 0.8f, d * 0.7f + 0.6f), 0.15f);
                // Wassertank und Mast
                roof.Cylinder(new Vector3(w * 0.2f, h + h2 + 0.8f, d * 0.12f), 2.4f, 2.4f, 4.5f, 12);
                roof.Pop();
                At(steel);
                steel.Cylinder(new Vector3(-w * 0.18f, h + h2 + 0.8f, -d * 0.1f), 0.35f, 0.12f, rng.Range(14f, 30f), 6);
                steel.Pop();
                topY = h + h2;
            }
            else
            {
                // Stützenraster ragt aus dem Bruch, dazwischen hängende Deckenreste
                int nx = Mathf.Max(3, Mathf.RoundToInt(w / 8f)), nz = Mathf.Max(3, Mathf.RoundToInt(d / 8f));
                float slope = rng.Range(-0.6f, 0.6f), slope2 = rng.Range(-0.6f, 0.6f);
                At(roof);
                roof.Box(new Vector3(0, h - 0.3f, 0), new Vector3(w, 0.6f, d));
                for (int ix = 0; ix < nx; ix++)
                    for (int iz = 0; iz < nz; iz++)
                    {
                        float x = -w * 0.5f + (ix + 0.5f) * w / nx, z = -d * 0.5f + (iz + 0.5f) * d / nz;
                        float ch = Mathf.Max(0f, 9f + (x / w) * 30f * slope + (z / d) * 30f * slope2 + rng.Range(-5f, 9f));
                        if (ch < 1.5f) continue;
                        roof.Box(new Vector3(x, h + ch * 0.5f, z), new Vector3(1.1f, ch, 1.1f), 0.1f);
                        // Deckenreste auf jedem Geschoss, soweit die Stütze reicht
                        for (float fy = 4.2f; fy < ch; fy += 4.2f)
                            if (rng.Chance(0.55f))
                            {
                                roof.Push(); roof.Translate(x + rng.Range(-1f, 1f), h + fy, z + rng.Range(-1f, 1f)); roof.Rotate(rng.Range(-7f, 7f), 0, rng.Range(-7f, 7f));
                                roof.Box(Vector3.zero, new Vector3(w / nx * rng.Range(0.8f, 1.5f), 0.4f, d / nz * rng.Range(0.8f, 1.5f)));
                                roof.Pop();
                            }
                        topY = Mathf.Max(topY, h + ch);
                    }
                roof.Pop();
                // Bewehrungsstäbe am Bruch
                At(steel);
                for (int i = 0; i < 26; i++)
                {
                    Vector3 p = new Vector3(rng.Range(-w * 0.5f, w * 0.5f), h + rng.Range(0f, 6f), rng.Range(-d * 0.5f, d * 0.5f));
                    Vector3 dir = new Vector3(rng.Range(-0.5f, 0.5f), 1f, rng.Range(-0.5f, 0.5f)).normalized;
                    steel.Tube(new List<Vector3> { p, p + dir * rng.Range(1.5f, 4f), p + dir * rng.Range(4f, 6f) + new Vector3(rng.Range(-1.5f, 1.5f), -rng.Range(0f, 2f), rng.Range(-1.5f, 1.5f)) }, 0.07f, 4, null, false);
                }
                steel.Pop();
            }
            // Algengürtel: vom Meeresgrund bis über die Brandungszone, oben ausgefranst
            float sea = WorldMap.SeaLevel - basePos.y;
            At(algae);
            const int strips = 14;
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side % 2 == 0;
                float len = alongX ? w : d, off = (side < 2 ? 1f : -1f) * (alongX ? d : w) * 0.5f + (side < 2 ? 0.25f : -0.25f);
                for (int i = 0; i < strips; i++)
                {
                    float a0 = -len * 0.5f + i * len / strips, a1 = a0 + len / strips;
                    float top = sea + 2.5f + rng.Range(0f, 7f) + 5f * Mathf.PerlinNoise(i * 0.6f + side * 9f, basePos.x * 0.01f);
                    Vector3 size = alongX ? new Vector3(a1 - a0 + 0.05f, top, 0.5f) : new Vector3(0.5f, top, a1 - a0 + 0.05f);
                    Vector3 c = alongX ? new Vector3((a0 + a1) * 0.5f, top * 0.5f, off) : new Vector3(off, top * 0.5f, (a0 + a1) * 0.5f);
                    algae.Box(c, size);
                }
            }
            algae.Pop();
            // Ranken von Dach und Rücksprung
            if (vines != null)
            {
                vines.Sub(0);
                for (int i = 0; i < 5; i++)
                {
                    int side = rng.Range(0, 4);
                    Vector3 n = side == 0 ? Vector3.forward : side == 1 ? Vector3.right : side == 2 ? Vector3.back : Vector3.left;
                    Vector3 along = Vector3.Cross(Vector3.up, n);
                    float half = (side % 2 == 0 ? d : w) * 0.5f, span = (side % 2 == 0 ? w : d) * 0.5f;
                    Vector3 local = n * (half + 0.3f) + along * rng.Range(-span * 0.8f, span * 0.8f) + Vector3.up * h;
                    BuildingForge.VineStrip(vines, basePos + tilt * local, tilt * along, tilt * n, rng.Range(5f, 10f), rng.Range(14f, 40f), ref rng, 0);
                }
            }
        }
    }
}
