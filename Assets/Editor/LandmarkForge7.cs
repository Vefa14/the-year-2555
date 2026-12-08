using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Kulisse jenseits der Karte: Felsinseln im Meer, ferne Ruinenstädte, Gebirgszüge am Horizont.</summary>
    public static partial class LandmarkForge
    {
        /// <summary>Insel als verformter Kegel: Ringe von außen (unter Wasser) nach innen zum Gipfel.</summary>
        static void Island(MeshBuilder mb, Vector3 center, float radius, float height, ref Rng rng)
        {
            const int seg = 16, rings = 6;
            float ox = rng.Range(0f, 90f), oz = rng.Range(0f, 90f);
            int first = mb.positions.Count;
            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;                         // 0 außen, 1 Gipfel
                for (int i = 0; i <= seg; i++)
                {
                    float a = (float)i / seg * Mathf.PI * 2f;
                    float n = Mathf.PerlinNoise(Mathf.Cos(a) * 1.3f + ox, Mathf.Sin(a) * 1.3f + oz);
                    float n2 = Mathf.PerlinNoise(Mathf.Cos(a) * 3.1f + oz, Mathf.Sin(a) * 3.1f + ox + t * 2f);
                    float rr = radius * (1f - t) * (0.62f + n * 0.7f);
                    // steile Flanken, flacher Fuß
                    float y = -18f + (height + 18f) * Mathf.Pow(t, 1.5f) * (0.7f + n2 * 0.6f);
                    Vector3 p = center + new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr);
                    Vector3 nrm = new Vector3(Mathf.Cos(a), 0.55f, Mathf.Sin(a)).normalized;
                    mb.Vert(p, nrm, new Vector2(a, t));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int i = 0; i < seg; i++)
                {
                    int a = first + r * (seg + 1) + i, b = a + seg + 1;
                    mb.Tri(a, b, b + 1);
                    mb.Tri(a, b + 1, a + 1);
                }
        }

        static void BuildBackdrop(Transform parent)
        {
            var root = Forge.Child(parent, "Kulisse");
            var rng = new Rng(6100);
            var rock = new MeshBuilder(); rock.color = new Color(0.1f, 1f, 0.6f, 0.5f);
            var ridge = new MeshBuilder(); ridge.color = new Color(0.1f, 1f, 0.6f, 0.2f);
            var towers = new MeshBuilder(); towers.color = new Color(0.3f, 1f, 0.5f, 0.6f);

            // Inselring
            int islands = 0;
            for (int i = 0; i < 22; i++)
            {
                float a = (i + rng.Range(-0.35f, 0.35f)) / 22f * Mathf.PI * 2f;
                float d = rng.Range(3000f, 4500f);
                Vector3 c = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                float radius = rng.Range(140f, 460f), height = rng.Range(40f, 300f);
                IslandRock(rock, c, radius, height, ref rng);
                islands++;
                // Nebeninseln und Felsnadeln
                int extra = rng.Range(0, 4);
                for (int k = 0; k < extra; k++)
                {
                    Vector2 o = rng.InCircle * radius * 1.8f;
                    IslandRock(rock, c + new Vector3(o.x, 0, o.y), rng.Range(30f, 120f), rng.Range(30f, 190f), ref rng);
                }
                // auf jeder vierten Insel stehen die Reste einer anderen Stadt
                if (i % 4 == 1)
                {
                    int n = rng.Range(5, 11);
                    for (int k = 0; k < n; k++)
                    {
                        Vector2 o = rng.InCircle * radius * 0.5f;
                        float w = rng.Range(34f, 70f), h = rng.Range(140f, 420f);
                        towers.Push(); towers.Translate(c + new Vector3(o.x, height * 0.2f, o.y)); towers.Rotate(rng.Range(-9f, 9f), rng.Range(0f, 360f), rng.Range(-9f, 9f));
                        FacadeBox(towers, w, w * rng.Range(0.7f, 1.2f), h, rng.Value);
                        towers.Quad(new Vector3(-w / 2f, h, -w / 2f), new Vector3(-w / 2f, h, w / 2f), new Vector3(w / 2f, h, w / 2f), new Vector3(w / 2f, h, -w / 2f));
                        towers.Pop();
                    }
                }
            }

            // Gebirgszüge am Horizont: zwei Bögen, hinter dem Hochland und hinter der Wüste
            (float from, float to, float dist, float height)[] arcs = { (10f, 100f, 6600f, 900f), (-80f, -15f, 7000f, 600f), (130f, 200f, 7200f, 520f) };
            var snow = new MeshBuilder();
            foreach (var arc in arcs) RidgeField(ridge, snow, arc.from, arc.to, arc.dist, arc.height, ref rng);

            int far = LayerMask.NameToLayer("Fernsicht");
            void Emit(string name, MeshBuilder mb, string mat)
            {
                if (mb.VertexCount == 0) return;
                var go = Forge.Child(root.transform, name);
                var mesh = Forge.SaveMesh(mb.ToMesh(name), WorldMeshes, name.Replace(' ', '_'));
                var mr = Forge.Render(go, mesh, Forge.LoadMat(mat));
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.layer = far;
            }
            Emit("Kulisse Inseln", rock, "FelsKueste");
            Emit("Kulisse Gebirge", ridge, "FelsDunkel");
            Emit("Kulisse Schnee", snow, "Schnee");
            Emit("Kulisse Ruinen", towers, "FassadeDunkel");
            Forge.Log($"Kulisse: {islands} Inseln, {arcs.Length} Gebirgszüge");
        }
    }
}
