using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Y2555.Core
{
    /// <summary>
    /// Baukasten für prozedurale Meshes: abgefaste Körper, Rohre, Drehkörper, Platten.
    /// Vertexfarbe: R = Kantenabrieb, G = Verdeckung, B = Schmutzneigung, A = Bewuchs.
    /// UV2: x = Leuchtmaske, y = Zufallswert des Teils.
    /// </summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> positions = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<Color> colors = new List<Color>();
        public readonly List<Vector2> uv0 = new List<Vector2>();
        public readonly List<Vector2> uv2 = new List<Vector2>();
        readonly List<List<int>> submeshes = new List<List<int>> { new List<int>() };

        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        public Matrix4x4 matrix = Matrix4x4.identity;
        Matrix4x4 normalSource = Matrix4x4.identity, normalMatrix = Matrix4x4.identity;

        public Color color = new Color(0f, 1f, 0f, 0f);
        /// <summary>Fasenbreite, bis zu der Kanten als blank gescheuert gelten (0 = alle Fasen).</summary>
        public float fineBevel;
        public Vector2 extra = new Vector2(0f, 0f);
        public int submesh;

        public int VertexCount => positions.Count;

        // ------------------------------------------------------------------ Zustand

        public void Push() => stack.Push(matrix);
        public void Pop() => matrix = stack.Pop();
        public void Translate(Vector3 t) => matrix *= Matrix4x4.Translate(t);
        public void Translate(float x, float y, float z) => matrix *= Matrix4x4.Translate(new Vector3(x, y, z));
        public void Rotate(Quaternion q) => matrix *= Matrix4x4.Rotate(q);
        public void Rotate(float x, float y, float z) => matrix *= Matrix4x4.Rotate(Quaternion.Euler(x, y, z));
        public void Scale(Vector3 s) => matrix *= Matrix4x4.Scale(s);
        public void Scale(float s) => matrix *= Matrix4x4.Scale(new Vector3(s, s, s));
        public void SetTRS(Vector3 t, Quaternion r, Vector3 s) => matrix = Matrix4x4.TRS(t, r, s);

        public MeshBuilder Wear(float v) { color.r = v; return this; }
        public MeshBuilder Ao(float v) { color.g = v; return this; }
        public MeshBuilder Grime(float v) { color.b = v; return this; }
        public MeshBuilder Growth(float v) { color.a = v; return this; }
        public MeshBuilder Emit(float v) { extra.x = v; return this; }
        public MeshBuilder Seed(float v) { extra.y = v; return this; }
        public MeshBuilder Sub(int index)
        {
            while (submeshes.Count <= index) submeshes.Add(new List<int>());
            submesh = index;
            return this;
        }

        // ------------------------------------------------------------------ Grundlagen

        public int Vert(Vector3 p, Vector3 n, Vector2 uv) => Vert(p, n, uv, color);

        public int Vert(Vector3 p, Vector3 n, Vector2 uv, Color c)
        {
            positions.Add(matrix.MultiplyPoint3x4(p));
            // Normalen mit der inversen Transponierten, damit sie auch bei ungleichmäßiger Streckung stimmen
            if (matrix != normalSource) { normalSource = matrix; normalMatrix = matrix.inverse.transpose; }
            normals.Add(normalMatrix.MultiplyVector(n).normalized);
            colors.Add(c);
            uv0.Add(uv);
            uv2.Add(extra);
            return positions.Count - 1;
        }

        public void Tri(int a, int b, int c)
        {
            var list = submeshes[submesh];
            list.Add(a); list.Add(b); list.Add(c);
        }

        /// <summary>Viereck a-b-c-d im Uhrzeigersinn von vorn gesehen (a unten links, b oben links, c oben rechts, d unten rechts).</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = Vector3.Cross(b - a, d - a).normalized;
            Quad(a, b, c, d, n, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i0 = Vert(a, n, ua), i1 = Vert(b, n, ub), i2 = Vert(c, n, uc), i3 = Vert(d, n, ud);
            Tri(i0, i1, i2);
            Tri(i0, i2, i3);
        }

        public void QuadColored(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color ca, Color cb, Color cc, Color cd)
        {
            int i0 = Vert(a, n, ua, ca), i1 = Vert(b, n, ub, cb), i2 = Vert(c, n, uc, cc), i3 = Vert(d, n, ud, cd);
            Tri(i0, i1, i2);
            Tri(i0, i2, i3);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i0 = Vert(a, n, Vector2.zero), i1 = Vert(b, n, Vector2.up), i2 = Vert(c, n, Vector2.one);
            Tri(i0, i1, i2);
        }

        // ------------------------------------------------------------------ Quader

        /// <summary>Quader mit abgefasten Kanten. bevel = 0 ergibt einen scharfen Quader.</summary>
        public void Box(Vector3 center, Vector3 size, float bevel = 0f)
        {
            Vector3 h = size * 0.5f;
            bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
            if (bevel <= 1e-5f)
            {
                SharpBox(center, h);
                return;
            }
            float savedWear = color.r;
            // Eckpunkte jeder Fläche sind um die Fase eingerückt
            for (int axis = 0; axis < 3; axis++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 n = Vector3.zero; n[axis] = sign;
                    int u = (axis + 1) % 3, v = (axis + 2) % 3;
                    Vector3 du = Vector3.zero, dv = Vector3.zero;
                    du[u] = 1; dv[v] = 1;
                    if (sign < 0) { var t = du; du = dv; dv = t; int ti = u; u = v; v = ti; }
                    Vector3 c = center + n * h[axis];
                    float hu = h[u] - bevel, hv = h[v] - bevel;
                    Vector3 a = c - du * hu - dv * hv;
                    Vector3 b = c - du * hu + dv * hv;
                    Vector3 cc = c + du * hu + dv * hv;
                    Vector3 d = c + du * hu - dv * hv;
                    Quad(a, d, cc, b, n, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
                }
            }
            // Kantenfasen
            // schmale Fasen sind blank gescheuert; breite Fasen sind Gestaltungsflächen und nur stärker verschrammt
            color.r = fineBevel > 0f ? Mathf.Lerp(1f, Mathf.Max(savedWear, 0.52f), Mathf.InverseLerp(fineBevel, fineBevel * 3f, bevel)) : Mathf.Max(savedWear, 1f);
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                for (int su = -1; su <= 1; su += 2)
                for (int sv = -1; sv <= 1; sv += 2)
                {
                    Vector3 p0 = center, p1 = center;
                    Vector3 offU = Vector3.zero, offV = Vector3.zero, along = Vector3.zero;
                    offU[u] = su; offV[v] = sv; along[axis] = 1;
                    float len = h[axis] - bevel;
                    Vector3 eU = center + offU * h[u] + offV * (h[v] - bevel);
                    Vector3 eV = center + offU * (h[u] - bevel) + offV * h[v];
                    Vector3 n = (offU + offV).normalized;
                    Vector3 a = eU - along * len, b = eU + along * len, c2 = eV + along * len, d = eV - along * len;
                    if (Vector3.Dot(Vector3.Cross(b - a, d - a), n) < 0f) Quad(a, d, c2, b, n, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    else Quad(a, b, c2, d, n, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }
            }
            // Eckdreiecke
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 s = new Vector3(sx, sy, sz);
                Vector3 a = center + new Vector3(sx * h.x, sy * (h.y - bevel), sz * (h.z - bevel));
                Vector3 b = center + new Vector3(sx * (h.x - bevel), sy * h.y, sz * (h.z - bevel));
                Vector3 c = center + new Vector3(sx * (h.x - bevel), sy * (h.y - bevel), sz * h.z);
                Vector3 n = s.normalized;
                int i0 = Vert(a, n, Vector2.zero), i1 = Vert(b, n, Vector2.up), i2 = Vert(c, n, Vector2.one);
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0f) Tri(i0, i2, i1); else Tri(i0, i1, i2);
            }
            color.r = savedWear;
        }

        void SharpBox(Vector3 c, Vector3 h)
        {
            Vector3 p000 = c + new Vector3(-h.x, -h.y, -h.z), p001 = c + new Vector3(-h.x, -h.y, h.z);
            Vector3 p010 = c + new Vector3(-h.x, h.y, -h.z), p011 = c + new Vector3(-h.x, h.y, h.z);
            Vector3 p100 = c + new Vector3(h.x, -h.y, -h.z), p101 = c + new Vector3(h.x, -h.y, h.z);
            Vector3 p110 = c + new Vector3(h.x, h.y, -h.z), p111 = c + new Vector3(h.x, h.y, h.z);
            Quad(p000, p010, p110, p100); // -z
            Quad(p101, p111, p011, p001); // +z
            Quad(p001, p011, p010, p000); // -x
            Quad(p100, p110, p111, p101); // +x
            Quad(p010, p011, p111, p110); // +y
            Quad(p001, p000, p100, p101); // -y
        }

        // ------------------------------------------------------------------ Drehkörper

        /// <summary>Zylinder/Kegelstumpf entlang +Y, Fuß bei base.</summary>
        public void Cylinder(Vector3 basePos, float radiusBottom, float radiusTop, float height, int segments = 16, bool capBottom = true, bool capTop = true, float uvScaleV = 1f)
        {
            float slope = (radiusBottom - radiusTop) / Mathf.Max(height, 1e-4f);
            int start = positions.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float a = t * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 n = new Vector3(dir.x, slope, dir.z).normalized;
                Vert(basePos + dir * radiusBottom, n, new Vector2(t * Mathf.PI * 2f * radiusBottom, 0f));
                Vert(basePos + dir * radiusTop + Vector3.up * height, n, new Vector2(t * Mathf.PI * 2f * radiusBottom, height * uvScaleV));
            }
            for (int i = 0; i < segments; i++)
            {
                int a = start + i * 2, b = a + 1, c = a + 3, d = a + 2;
                Tri(a, b, c);
                Tri(a, c, d);
            }
            if (capTop && radiusTop > 1e-4f) Disc(basePos + Vector3.up * height, radiusTop, segments, true);
            if (capBottom && radiusBottom > 1e-4f) Disc(basePos, radiusBottom, segments, false);
        }

        public void Disc(Vector3 center, float radius, int segments, bool up)
        {
            Vector3 n = up ? Vector3.up : Vector3.down;
            int c = Vert(center, n, new Vector2(0.5f, 0.5f));
            int start = positions.Count;
            for (int i = 0; i <= segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vert(center + dir * radius, n, new Vector2(dir.x * 0.5f + 0.5f, dir.z * 0.5f + 0.5f));
            }
            for (int i = 0; i < segments; i++)
            {
                if (up) Tri(c, start + i + 1, start + i);
                else Tri(c, start + i, start + i + 1);
            }
        }

        /// <summary>Drehkörper um die Y-Achse aus einem Profil (x = Radius, y = Höhe), von unten nach oben.</summary>
        public void Lathe(IList<Vector2> profile, int segments = 20, bool smooth = true)
        {
            int rings = profile.Count;
            if (smooth)
            {
                int start = positions.Count;
                for (int r = 0; r < rings; r++)
                {
                    Vector2 prev = profile[Mathf.Max(r - 1, 0)], next = profile[Mathf.Min(r + 1, rings - 1)];
                    Vector2 tan = (next - prev).normalized;
                    Vector2 n2 = new Vector2(tan.y, -tan.x);
                    for (int i = 0; i <= segments; i++)
                    {
                        float t = (float)i / segments, a = t * Mathf.PI * 2f;
                        Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Vert(dir * profile[r].x + Vector3.up * profile[r].y, (dir * n2.x + Vector3.up * n2.y).normalized, new Vector2(t, profile[r].y));
                    }
                }
                for (int r = 0; r < rings - 1; r++)
                for (int i = 0; i < segments; i++)
                {
                    int a = start + r * (segments + 1) + i, b = a + segments + 1;
                    Tri(a, b, b + 1);
                    Tri(a, b + 1, a + 1);
                }
            }
            else
            {
                for (int r = 0; r < rings - 1; r++)
                {
                    Vector2 p0 = profile[r], p1 = profile[r + 1];
                    Vector2 tan = (p1 - p0).normalized;
                    Vector2 n2 = new Vector2(tan.y, -tan.x);
                    int start = positions.Count;
                    for (int i = 0; i <= segments; i++)
                    {
                        float t = (float)i / segments, a = t * Mathf.PI * 2f;
                        Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Vector3 n = (dir * n2.x + Vector3.up * n2.y).normalized;
                        Vert(dir * p0.x + Vector3.up * p0.y, n, new Vector2(t, p0.y));
                        Vert(dir * p1.x + Vector3.up * p1.y, n, new Vector2(t, p1.y));
                    }
                    for (int i = 0; i < segments; i++)
                    {
                        int a = start + i * 2, b = a + 1, c = a + 3, d = a + 2;
                        Tri(a, b, c);
                        Tri(a, c, d);
                    }
                }
            }
        }

        /// <summary>Kugel (UV-Kugel), optional gestaucht.</summary>
        public void Sphere(Vector3 center, Vector3 radii, int segments = 16, int rings = 10)
        {
            int start = positions.Count;
            for (int r = 0; r <= rings; r++)
            {
                float v = (float)r / rings;
                float phi = (v - 0.5f) * Mathf.PI;
                for (int i = 0; i <= segments; i++)
                {
                    float u = (float)i / segments, th = u * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Cos(phi) * Mathf.Cos(th), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(th));
                    Vector3 n = new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z).normalized;
                    Vert(center + Vector3.Scale(d, radii), n, new Vector2(u, v));
                }
            }
            for (int r = 0; r < rings; r++)
            for (int i = 0; i < segments; i++)
            {
                int a = start + r * (segments + 1) + i, b = a + segments + 1;
                Tri(a, b, b + 1);
                Tri(a, b + 1, a + 1);
            }
        }

        /// <summary>Rohr entlang eines Pfades. radius kann pro Punkt variieren.</summary>
        public void Tube(IList<Vector3> path, float radius, int segments = 8, System.Func<float, float> radiusAt = null, bool caps = true)
        {
            int count = path.Count;
            if (count < 2) return;
            int start = positions.Count;
            Vector3 up = Vector3.up;
            Vector3 prevSide = Vector3.zero;
            float length = 0f;
            for (int p = 0; p < count; p++)
            {
                Vector3 tan = (path[Mathf.Min(p + 1, count - 1)] - path[Mathf.Max(p - 1, 0)]).normalized;
                if (p > 0) length += Vector3.Distance(path[p], path[p - 1]);
                Vector3 side = Vector3.Cross(up, tan);
                if (side.sqrMagnitude < 1e-4f) side = prevSide.sqrMagnitude > 0f ? prevSide : Vector3.Cross(Vector3.forward, tan);
                side.Normalize();
                if (prevSide.sqrMagnitude > 0f && Vector3.Dot(side, prevSide) < 0f) side = -side;
                prevSide = side;
                Vector3 bin = Vector3.Cross(tan, side).normalized;
                float t = (float)p / (count - 1);
                float r = radiusAt != null ? radius * radiusAt(t) : radius;
                for (int i = 0; i <= segments; i++)
                {
                    float a = (float)i / segments * Mathf.PI * 2f;
                    Vector3 n = side * Mathf.Cos(a) + bin * Mathf.Sin(a);
                    Vert(path[p] + n * r, n, new Vector2((float)i / segments, length));
                }
            }
            for (int p = 0; p < count - 1; p++)
            for (int i = 0; i < segments; i++)
            {
                int a = start + p * (segments + 1) + i, b = a + segments + 1;
                Tri(a, b + 1, b);
                Tri(a, a + 1, b + 1);
            }
            if (caps)
            {
                CapRing(start, segments, path[0], (path[0] - path[1]).normalized, true);
                CapRing(start + (count - 1) * (segments + 1), segments, path[count - 1], (path[count - 1] - path[count - 2]).normalized, false);
            }
        }

        void CapRing(int ringStart, int segments, Vector3 center, Vector3 normal, bool flip)
        {
            // Zentrum liegt bereits im Weltraum der Matrix: Positionen direkt übernehmen
            int c = positions.Count;
            positions.Add(matrix.MultiplyPoint3x4(center));
            normals.Add(matrix.MultiplyVector(normal).normalized);
            colors.Add(color); uv0.Add(Vector2.zero); uv2.Add(extra);
            int first = positions.Count;
            for (int i = 0; i <= segments; i++)
            {
                positions.Add(positions[ringStart + i]);
                normals.Add(normals[c]);
                colors.Add(color); uv0.Add(Vector2.zero); uv2.Add(extra);
            }
            for (int i = 0; i < segments; i++)
            {
                if (flip) Tri(c, first + i, first + i + 1);
                else Tri(c, first + i + 1, first + i);
            }
        }

        /// <summary>Prisma: Vieleck in XZ (gegen den Uhrzeigersinn von oben), von y0 bis y1 extrudiert.</summary>
        public void Prism(IList<Vector2> poly, float y0, float y1, bool capTop = true, bool capBottom = false)
        {
            int n = poly.Count;
            float perimeter = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % n];
                float len = Vector2.Distance(a, b);
                Vector3 a0 = new Vector3(a.x, y0, a.y), a1 = new Vector3(a.x, y1, a.y);
                Vector3 b0 = new Vector3(b.x, y0, b.y), b1 = new Vector3(b.x, y1, b.y);
                Vector3 nrm = Vector3.Cross(a1 - a0, b0 - a0).normalized;
                Quad(a0, a1, b1, b0, nrm, new Vector2(perimeter, y0), new Vector2(perimeter, y1), new Vector2(perimeter + len, y1), new Vector2(perimeter + len, y0));
                perimeter += len;
            }
            if (capTop) Fan(poly, y1, true);
            if (capBottom) Fan(poly, y0, false);
        }

        public void Fan(IList<Vector2> poly, float y, bool up)
        {
            Vector2 c2 = Vector2.zero;
            for (int i = 0; i < poly.Count; i++) c2 += poly[i];
            c2 /= poly.Count;
            Vector3 nrm = up ? Vector3.up : Vector3.down;
            int c = Vert(new Vector3(c2.x, y, c2.y), nrm, c2);
            int start = positions.Count;
            for (int i = 0; i < poly.Count; i++) Vert(new Vector3(poly[i].x, y, poly[i].y), nrm, poly[i]);
            for (int i = 0; i < poly.Count; i++)
            {
                int a = start + i, b = start + (i + 1) % poly.Count;
                if (up) Tri(c, b, a); else Tri(c, a, b);
            }
        }

        // ------------------------------------------------------------------ Kombinieren / Ausgabe

        public int TriangleCount(int sub) => sub < submeshes.Count ? submeshes[sub].Count / 3 : 0;

        /// <summary>Hängt ein anderes Mesh an und ordnet dessen Submeshes über slotMap neu zu.</summary>
        public void Append(MeshBuilder other, int[] slotMap)
        {
            int offset = positions.Count;
            for (int i = 0; i < other.positions.Count; i++)
            {
                positions.Add(matrix.MultiplyPoint3x4(other.positions[i]));
                normals.Add(matrix.MultiplyVector(other.normals[i]).normalized);
                colors.Add(other.colors[i]);
                uv0.Add(other.uv0[i]);
                uv2.Add(other.uv2[i]);
            }
            for (int s = 0; s < other.submeshes.Count; s++)
            {
                int target = s < slotMap.Length ? slotMap[s] : s;
                while (submeshes.Count <= target) submeshes.Add(new List<int>());
                var src = other.submeshes[s];
                var dst = submeshes[target];
                for (int i = 0; i < src.Count; i++) dst.Add(src[i] + offset);
            }
        }

        /// <summary>Wie ToMesh, lässt aber leere Submeshes weg. used erhält die zugehörigen Einträge aus all.</summary>
        public Mesh ToMeshCompact<T>(string name, T[] all, out T[] used)
        {
            var keep = new List<int>();
            for (int s = 0; s < submeshes.Count; s++) if (submeshes[s].Count > 0) keep.Add(s);
            var mesh = new Mesh { name = name };
            if (positions.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv2);
            mesh.subMeshCount = Mathf.Max(keep.Count, 1);
            used = new T[Mathf.Max(keep.Count, 1)];
            for (int k = 0; k < keep.Count; k++)
            {
                mesh.SetTriangles(submeshes[keep[k]], k, false);
                used[k] = keep[k] < all.Length ? all[keep[k]] : default;
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Append(MeshBuilder other)
        {
            int offset = positions.Count;
            for (int i = 0; i < other.positions.Count; i++)
            {
                positions.Add(matrix.MultiplyPoint3x4(other.positions[i]));
                normals.Add(matrix.MultiplyVector(other.normals[i]).normalized);
                colors.Add(other.colors[i]);
                uv0.Add(other.uv0[i]);
                uv2.Add(other.uv2[i]);
            }
            for (int s = 0; s < other.submeshes.Count; s++)
            {
                while (submeshes.Count <= s) submeshes.Add(new List<int>());
                var src = other.submeshes[s];
                var dst = submeshes[s];
                for (int i = 0; i < src.Count; i++) dst.Add(src[i] + offset);
            }
        }

        /// <summary>Verdunkelt Vertices nahe am Boden und in Bodennähe (billige Kontaktverdeckung).</summary>
        public void BakeGroundAo(float groundY, float range, float strength = 0.6f, int fromVertex = 0)
        {
            for (int i = fromVertex; i < positions.Count; i++)
            {
                float t = Mathf.Clamp01((positions[i].y - groundY) / range);
                Color c = colors[i];
                c.g *= Mathf.Lerp(1f - strength, 1f, t);
                colors[i] = c;
            }
        }

        public void Clear()
        {
            positions.Clear(); normals.Clear(); colors.Clear(); uv0.Clear(); uv2.Clear();
            submeshes.Clear(); submeshes.Add(new List<int>());
            submesh = 0; matrix = Matrix4x4.identity; stack.Clear();
        }

        public int SubmeshCount => submeshes.Count;

        public Mesh ToMesh(string name, bool tangents = false)
        {
            var mesh = new Mesh { name = name };
            if (positions.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv2);
            mesh.subMeshCount = submeshes.Count;
            for (int s = 0; s < submeshes.Count; s++) mesh.SetTriangles(submeshes[s], s, false);
            mesh.RecalculateBounds();
            if (tangents) mesh.RecalculateTangents();
            return mesh;
        }
    }
}
