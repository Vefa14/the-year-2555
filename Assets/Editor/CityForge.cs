using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Setzt die Gebäude des Stadtplans in einen Abschnitt.</summary>
    public static class CityForge
    {
        static readonly System.Collections.Generic.Dictionary<string, GameObject> propCache = new System.Collections.Generic.Dictionary<string, GameObject>();

        static string Name(Lot lot)
        {
            switch (lot.kind)
            {
                case LotKind.Ruin: return "Ruine " + lot.id;
                case LotKind.Rubble: return "Truemmerfeld " + lot.id;
                case LotKind.Mega: return "Megastruktur " + lot.id;
                case LotKind.Twin: return "Zwillingsturm " + lot.id;
                case LotKind.Slab: return "Scheibe " + lot.id;
                case LotKind.Round: return "Rundturm " + lot.id;
                default: return "Turm " + lot.id;
            }
        }

        public static void BuildTile(SectionContext ctx)
        {
            var plan = CityPlan.Get();
            Transform group = null;
            int count = 0, verts = 0, props = 0;
            foreach (var lot in plan.lots)
            {
                if (!ctx.Contains(lot.Center)) continue;
                if (lot.kind == LotKind.Park || lot.kind == LotKind.Plaza) continue;
                if (group == null) group = ctx.Group("Stadt");

                var hi = new MeshBuilder();
                var lo = new MeshBuilder();
                BuildingForge.Build(lot, hi, lo);
                var hm = ctx.Keep(hi.ToMeshCompact($"Bau{lot.id}_0", BuildingForge.HiMaterials(lot), out var hmats));
                var lm = ctx.Keep(lo.ToMeshCompact($"Bau{lot.id}_1", BuildingForge.LoMaterials(lot), out var lmats));
                verts += hm.vertexCount;

                var go = new GameObject(Name(lot));
                go.transform.SetParent(group, false);
                var pos = new Vector3(lot.Center.x, lot.ground, lot.Center.y);
                go.transform.position = pos;
                go.layer = ctx.worldLayer;

                var g0 = Forge.Child(go.transform, "Nah");
                var r0 = Forge.Render(g0, hm, hmats);
                g0.layer = ctx.worldLayer;
                var g1 = Forge.Child(go.transform, "Fern");
                var r1 = Forge.Render(g1, lm, lmats);
                g1.layer = ctx.worldLayer;

                var lod = go.AddComponent<LODGroup>();
                float size = Mathf.Max(hm.bounds.size.x, Mathf.Max(hm.bounds.size.y, hm.bounds.size.z));
                float t0 = Mathf.Clamp(size * QualitySettings.lodBias / (1.1547f * 300f), 0.05f, 0.9f);
                lod.SetLODs(new[] { new LOD(t0, new Renderer[] { r0 }), new LOD(0f, new Renderer[] { r1 }) });
                lod.fadeMode = LODFadeMode.None;
                lod.RecalculateBounds();

                var col = go.AddComponent<MeshCollider>();
                col.sharedMesh = lm;

                // gescannte Requisiten am Sockel und auf dem Gehweg
                foreach (var spot in BuildingForge.Props)
                {
                    if (!propCache.TryGetValue(spot.prefab, out var prefab)) { prefab = PropForge.Load(spot.prefab); propCache[spot.prefab] = prefab; }
                    if (prefab == null) continue;
                    var pgo = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, go.transform);
                    pgo.transform.localPosition = spot.pos;
                    pgo.transform.localRotation = spot.rot;
                    pgo.transform.localScale = Vector3.one * spot.scale;
                    props++;
                }

                ctx.proxy.matrix = Matrix4x4.Translate(pos);
                ctx.proxy.Append(lo, new[] { lot.facade, SectionForge.PRoof, SectionForge.PConcrete, SectionForge.PLeaf });
                ctx.proxy.matrix = Matrix4x4.identity;
                count++;
            }
            if (count > 0) Forge.Log($"Abschnitt {ctx.tx},{ctx.tz}: {count} Bauten, {verts / 1000}k Vertices, {props} Requisiten");
        }
    }
}
