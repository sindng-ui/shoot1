using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Settings;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Zero-overhead URP 17.7 RenderGraph ScriptableRendererFeature for 1-tap UV Shockwave Distortion.
    /// Completely skips pass enqueuing when no shockwaves are active (0.00ms idle overhead, Zero Blur).
    /// </summary>
    public sealed class ShockwaveDistortionRendererFeature : ScriptableRendererFeature
    {
        private const string ShaderName = "HappyShoot/ScreenShockwaveDistortion";

        private Material _material;
        private ShockwaveRenderPass _pass;

        public override void Create()
        {
            _pass = new ShockwaveRenderPass("ShockwaveDistortionPass");
            EnsureMaterial();
        }

        private bool EnsureMaterial()
        {
            if (_material != null) return true;
            var shader = Shader.Find(ShaderName);
            if (shader == null) return false;
            _material = CoreUtils.CreateEngineMaterial(shader);
            return _material != null;
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType != CameraType.Game) return;
            if (!GameSettings.ShockwaveEnabled || !GameJuiceRuntime.ActiveConfig.EnableShockwave) return;
            if (ShockwaveDistortionState.ActiveCount <= 0) return;
            if (!EnsureMaterial()) return;

            _pass.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            _pass.requiresIntermediateTexture = true;
            _pass.Setup(_material);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_material);
            _material = null;
        }

        private sealed class ShockwaveRenderPass : ScriptableRenderPass
        {
            private static readonly int ActiveWaveCountId = Shader.PropertyToID("_ActiveWaveCount");
            private static readonly int WaveDataId = Shader.PropertyToID("_WaveData");
            private static readonly int WaveStyleId = Shader.PropertyToID("_WaveStyle");

            private Material _passMaterial;

            private sealed class PassData
            {
                public TextureHandle Source;
                public Material Material;
                public int WaveCount;
            }

            public ShockwaveRenderPass(string passName)
            {
                profilingSampler = new ProfilingSampler(passName);
            }

            public void Setup(Material material)
            {
                _passMaterial = material;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                if (_passMaterial == null) return;
                int count = ShockwaveDistortionState.ActiveCount;
                if (count <= 0) return;

                UniversalResourceData resourcesData = frameData.Get<UniversalResourceData>();
                if (!resourcesData.cameraColor.IsValid()) return;

                TextureHandle source = resourcesData.cameraColor;
                TextureDesc desc = renderGraph.GetTextureDesc(source);
                desc.name = "_ShockwaveSourceCopy";
                desc.clearBuffer = false;

                TextureHandle copyTex = renderGraph.CreateTexture(desc);
                renderGraph.AddBlitPass(source, copyTex, Vector2.one, Vector2.zero, passName: "CopyColorForShockwave");

                TextureHandle destination = resourcesData.activeColorTexture;

                using (var builder = renderGraph.AddRasterRenderPass<PassData>(passName, out var passData, profilingSampler))
                {
                    passData.Source = copyTex;
                    passData.Material = _passMaterial;
                    passData.WaveCount = count;

                    builder.UseTexture(copyTex, AccessFlags.Read);
                    builder.SetRenderAttachment(destination, 0, AccessFlags.Write);

                    builder.SetRenderFunc(static (PassData data, RasterGraphContext rgContext) =>
                    {
                        data.Material.SetInt(ActiveWaveCountId, data.WaveCount);
                        data.Material.SetVectorArray(WaveDataId, ShockwaveDistortionState.WaveData);
                        data.Material.SetVectorArray(WaveStyleId, ShockwaveDistortionState.WaveStyle);
                        Blitter.BlitTexture(rgContext.cmd, data.Source, new Vector4(1f, 1f, 0f, 0f), data.Material, 0);
                    });
                }
            }
        }
    }
}
