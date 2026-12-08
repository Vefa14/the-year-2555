using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Y2555.Rendering
{
    /// <summary>
    /// Vollbild-Pass für Höhennebel und Lichtschächte, direkt vor den Transparenten.
    /// </summary>
    public class AtmosphereFeature : ScriptableRendererFeature
    {
        public Material material;
        /// <summary>Himmelsverdeckung: wird nach der Umgebungsverdeckung in deren Textur multipliziert.</summary>
        public Material skyOcclusionMaterial;

        /// <summary>Spiegelung auf nassem Boden (Regen, das ewig feuchte Neon-Viertel).</summary>
        public Material wetReflectionMaterial;

        /// <summary>Nachschärfung der feinen Zeichnung, vor der Nachbearbeitung.</summary>
        public Material sharpenMaterial;

        AtmospherePass sharpPass;
        FogPass pass;

        /// <summary>Ab dieser Bildhöhe rechnen Dunst, Lichtschächte und Nässespiegelung in halber Auflösung.</summary>
        public const int HighResolution = 1300;

        /// <summary>Nur für Bildvergleiche: Nachschärfung erzwingen (1) oder unterdrücken (0); -1 = unter 1300 Bildzeilen an, darüber aus.</summary>
        public static int SharpenOverride = -1;
        /// <summary>Nur für Bildvergleiche: Dunst und Nässespiegelung in voller Auflösung rechnen wie vor dem Umbau.</summary>
        public static bool FullResolutionEffects;
        SkyOcclusionPass skyPass;
        WetPass wetPass;

        public override void Create()
        {
            pass = new FogPass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
            skyPass = new SkyOcclusionPass { renderPassEvent = RenderPassEvent.AfterRenderingPrePasses + 2 };
            // nach der Kopie des undurchsichtigen Bildes (die liest der Spiegelstrahl), vor dem Dunst
            wetPass = new WetPass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
            sharpPass = new AtmospherePass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing, passName = "Y2555 Sharpen" };
        }

        static readonly int WeatherId = Shader.PropertyToID("_Y2555_Weather");
        static readonly int DampId = Shader.PropertyToID("_Y2555_Damp");

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material == null) return;
            var type = renderingData.cameraData.cameraType;
            if (type == CameraType.Preview || type == CameraType.Reflection) return;
            // Reihenfolge innerhalb desselben Zeitpunkts = Reihenfolge des Einreihens: erst die Spiegelung, dann der Dunst darüber
            if (wetReflectionMaterial != null && Mathf.Max(Shader.GetGlobalVector(WeatherId).w, Shader.GetGlobalFloat(DampId)) > 0.02f)
            {
                wetPass.material = wetReflectionMaterial;
                wetPass.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal | ScriptableRenderPassInput.Color);
                wetPass.requiresIntermediateTexture = true;
                renderer.EnqueuePass(wetPass);
            }
            pass.material = material;
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            pass.requiresIntermediateTexture = true;
            renderer.EnqueuePass(pass);
            // feine Zeichnung im Nahbereich nachschärfen (läuft zwischen 40 und 180 m aus)
            // In hoher Auflösung entfällt sie: Im 4K-Vergleich ist sie auch in 100-%-Ausschnitten nicht zu erkennen, kostet dort aber bis zu 3 ms.
            bool sharpen = SharpenOverride == 1 || (SharpenOverride != 0 && renderingData.cameraData.cameraTargetDescriptor.height < HighResolution);
            if (sharpenMaterial != null && type == CameraType.Game && sharpen)
            {
                sharpPass.material = sharpenMaterial;
                sharpPass.ConfigureInput(ScriptableRenderPassInput.Depth);
                sharpPass.requiresIntermediateTexture = true;
                renderer.EnqueuePass(sharpPass);
            }
            if (skyOcclusionMaterial != null)
            {
                skyPass.material = skyOcclusionMaterial;
                skyPass.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
                renderer.EnqueuePass(skyPass);
            }
        }

        class SkyOcclusionPass : ScriptableRenderPass
        {
            public Material material;
            static readonly int BlitScaleBias = Shader.PropertyToID("_BlitScaleBias");
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

            class PassData
            {
                public Material material;
                public MaterialPropertyBlock block;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (!resources.ssaoTexture.IsValid()) return;
                using (var builder = renderGraph.AddRasterRenderPass<PassData>("Y2555 Sky Occlusion", out var data))
                {
                    data.material = material;
                    data.block = block;
                    if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture);
                    if (resources.cameraNormalsTexture.IsValid()) builder.UseTexture(resources.cameraNormalsTexture);
                    builder.SetRenderAttachment(resources.ssaoTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                    {
                        d.block.Clear();
                        d.block.SetVector(BlitScaleBias, new Vector4(1, 1, 0, 0));
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, d.material, 0, MeshTopology.Triangles, 3, 1, d.block);
                    });
                }
            }
        }

        /// <summary>Dunst und Lichtschächte: Marsch in kleiner Textur, dann tiefenbewusst ins Bild geblendet.</summary>
        class FogPass : ScriptableRenderPass
        {
            public Material material;
            static readonly int BlitScaleBias = Shader.PropertyToID("_BlitScaleBias");
            static readonly int LowId = Shader.PropertyToID("_Y2555FogLow");
            static readonly int LowDepthId = Shader.PropertyToID("_Y2555FogLowDepth");
            static readonly int LowSizeId = Shader.PropertyToID("_Y2555FogLowSize");
            static readonly int DivId = Shader.PropertyToID("_Y2555FogDiv");
            readonly MaterialPropertyBlock traceBlock = new MaterialPropertyBlock();
            readonly MaterialPropertyBlock compositeBlock = new MaterialPropertyBlock();

            class PassData
            {
                public Material material;
                public MaterialPropertyBlock block;
                public TextureHandle low, lowDepth;
                public Vector4 lowSize;
                public float div;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (!resources.cameraColor.IsValid()) return;
                var desc = renderGraph.GetTextureDesc(resources.cameraColor);
                int div = desc.height >= HighResolution && !FullResolutionEffects ? 2 : 1;
                desc.width = Mathf.Max(1, desc.width / div);
                desc.height = Mathf.Max(1, desc.height / div);
                desc.name = "_Y2555FogLow";
                desc.format = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat;
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.filterMode = FilterMode.Point;
                var low = renderGraph.CreateTexture(desc);
                desc.name = "_Y2555FogLowDepth";
                desc.format = UnityEngine.Experimental.Rendering.GraphicsFormat.R32_SFloat;
                var lowDepth = renderGraph.CreateTexture(desc);
                var lowSize = new Vector4(desc.width, desc.height, 1f / desc.width, 1f / desc.height);

                using (var builder = renderGraph.AddRasterRenderPass<PassData>("Y2555 Fog Trace", out var data))
                {
                    data.material = material;
                    data.block = traceBlock;
                    data.div = div;
                    if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture);
                    if (resources.mainShadowsTexture.IsValid()) builder.UseTexture(resources.mainShadowsTexture);
                    builder.UseAllGlobalTextures(true);
                    builder.SetRenderAttachment(low, 0, AccessFlags.Write);
                    builder.SetRenderAttachment(lowDepth, 1, AccessFlags.Write);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                    {
                        d.block.Clear();
                        d.block.SetVector(BlitScaleBias, new Vector4(1, 1, 0, 0));
                        d.block.SetFloat(DivId, d.div);
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, d.material, 0, MeshTopology.Triangles, 3, 1, d.block);
                    });
                }
                using (var builder = renderGraph.AddRasterRenderPass<PassData>("Y2555 Fog Composite", out var data))
                {
                    data.material = material;
                    data.block = compositeBlock;
                    data.low = low;
                    data.lowDepth = lowDepth;
                    data.lowSize = lowSize;
                    data.div = div;
                    builder.UseTexture(low, AccessFlags.Read);
                    builder.UseTexture(lowDepth, AccessFlags.Read);
                    if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                    {
                        d.block.Clear();
                        d.block.SetVector(BlitScaleBias, new Vector4(1, 1, 0, 0));
                        d.block.SetTexture(LowId, d.low);
                        d.block.SetTexture(LowDepthId, d.lowDepth);
                        d.block.SetVector(LowSizeId, d.lowSize);
                        d.block.SetFloat(DivId, d.div);
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, d.material, 1, MeshTopology.Triangles, 3, 1, d.block);
                    });
                }
            }
        }

        /// <summary>Nässespiegelung: Strahlen in kleiner Textur, Masken in voller Auflösung.</summary>
        class WetPass : ScriptableRenderPass
        {
            public Material material;
            static readonly int BlitScaleBias = Shader.PropertyToID("_BlitScaleBias");
            static readonly int SourceId = Shader.PropertyToID("_Y2555WetSource");
            static readonly int LowId = Shader.PropertyToID("_Y2555WetLow");
            static readonly int LowDepthId = Shader.PropertyToID("_Y2555WetLowDepth");
            static readonly int LowSizeId = Shader.PropertyToID("_Y2555WetLowSize");
            static readonly int FullTexelId = Shader.PropertyToID("_Y2555WetFullTexel");
            static readonly int DivId = Shader.PropertyToID("_Y2555WetDiv");
            readonly MaterialPropertyBlock traceBlock = new MaterialPropertyBlock();
            readonly MaterialPropertyBlock compositeBlock = new MaterialPropertyBlock();

            class PassData
            {
                public Material material;
                public MaterialPropertyBlock block;
                public TextureHandle source, low, lowDepth;
                public Vector4 lowSize, fullTexel;
                public float div;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (!resources.cameraColor.IsValid() || !resources.cameraOpaqueTexture.IsValid()) return;
                var desc = renderGraph.GetTextureDesc(resources.cameraColor);
                var fullTexel = new Vector4(1f / desc.width, 1f / desc.height, 0, 0);
                int div = desc.height >= HighResolution && !FullResolutionEffects ? 2 : 1;
                desc.width = Mathf.Max(1, desc.width / div);
                desc.height = Mathf.Max(1, desc.height / div);
                desc.name = "_Y2555WetLow";
                desc.format = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat;
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.filterMode = FilterMode.Point;
                var low = renderGraph.CreateTexture(desc);
                desc.name = "_Y2555WetLowDepth";
                desc.format = UnityEngine.Experimental.Rendering.GraphicsFormat.R32_SFloat;
                var lowDepth = renderGraph.CreateTexture(desc);
                var lowSize = new Vector4(desc.width, desc.height, 1f / desc.width, 1f / desc.height);

                using (var builder = renderGraph.AddRasterRenderPass<PassData>("Y2555 Wet Trace", out var data))
                {
                    data.material = material;
                    data.block = traceBlock;
                    data.source = resources.cameraOpaqueTexture;
                    data.fullTexel = fullTexel;
                    data.div = div;
                    builder.UseTexture(resources.cameraOpaqueTexture, AccessFlags.Read);
                    if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture);
                    if (resources.cameraNormalsTexture.IsValid()) builder.UseTexture(resources.cameraNormalsTexture);
                    builder.UseAllGlobalTextures(true);
                    builder.SetRenderAttachment(low, 0, AccessFlags.Write);
                    builder.SetRenderAttachment(lowDepth, 1, AccessFlags.Write);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                    {
                        d.block.Clear();
                        d.block.SetVector(BlitScaleBias, new Vector4(1, 1, 0, 0));
                        d.block.SetTexture(SourceId, d.source);
                        d.block.SetVector(FullTexelId, d.fullTexel);
                        d.block.SetFloat(DivId, d.div);
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, d.material, 0, MeshTopology.Triangles, 3, 1, d.block);
                    });
                }
                using (var builder = renderGraph.AddRasterRenderPass<PassData>("Y2555 Wet Composite", out var data))
                {
                    data.material = material;
                    data.block = compositeBlock;
                    data.source = resources.cameraOpaqueTexture;
                    data.low = low;
                    data.lowDepth = lowDepth;
                    data.lowSize = lowSize;
                    data.div = div;
                    builder.UseTexture(resources.cameraOpaqueTexture, AccessFlags.Read);
                    builder.UseTexture(low, AccessFlags.Read);
                    builder.UseTexture(lowDepth, AccessFlags.Read);
                    if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture);
                    if (resources.cameraNormalsTexture.IsValid()) builder.UseTexture(resources.cameraNormalsTexture);
                    builder.UseAllGlobalTextures(true);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                    {
                        d.block.Clear();
                        d.block.SetVector(BlitScaleBias, new Vector4(1, 1, 0, 0));
                        d.block.SetTexture(SourceId, d.source);
                        d.block.SetTexture(LowId, d.low);
                        d.block.SetTexture(LowDepthId, d.lowDepth);
                        d.block.SetVector(LowSizeId, d.lowSize);
                        d.block.SetFloat(DivId, d.div);
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, d.material, 1, MeshTopology.Triangles, 3, 1, d.block);
                    });
                }
            }
        }

        class AtmospherePass : ScriptableRenderPass
        {
            public Material material;
            public string passName = "Y2555 Atmosphere";
            public bool needNormals;
            static readonly int BlitTexture = Shader.PropertyToID("_BlitTexture");
            static readonly int BlitScaleBias = Shader.PropertyToID("_BlitScaleBias");
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

            class PassData
            {
                public Material material;
                public MaterialPropertyBlock block;
                public TextureHandle source;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (!resources.cameraColor.IsValid()) return;

                var desc = renderGraph.GetTextureDesc(resources.cameraColor);
                desc.name = "_Y2555AtmosphereSource";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.depthBufferBits = DepthBits.None;
                var copy = renderGraph.CreateTexture(desc);
                renderGraph.AddBlitPass(resources.cameraColor, copy, Vector2.one, Vector2.zero, passName: passName + " Copy");

                using (var builder = renderGraph.AddRasterRenderPass<PassData>(passName, out var data))
                {
                    if (needNormals && resources.cameraNormalsTexture.IsValid()) builder.UseTexture(resources.cameraNormalsTexture);
                    data.material = material;
                    data.block = block;
                    data.source = copy;
                    builder.UseTexture(copy, AccessFlags.Read);
                    if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture);
                    if (resources.mainShadowsTexture.IsValid()) builder.UseTexture(resources.mainShadowsTexture);
                    builder.UseAllGlobalTextures(true);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                    {
                        d.block.Clear();
                        d.block.SetTexture(BlitTexture, d.source);
                        d.block.SetVector(BlitScaleBias, new Vector4(1, 1, 0, 0));
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, d.material, 0, MeshTopology.Triangles, 3, 1, d.block);
                    });
                }
            }
        }
    }
}
