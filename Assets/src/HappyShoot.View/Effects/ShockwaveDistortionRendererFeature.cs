using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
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
            private readonly Vector4[] _waveDataSnapshot = new Vector4[4];
            private readonly Vector4[] _waveStyleSnapshot = new Vector4[4];

            private sealed class PassData
            {
                public TextureHandle Source;
                public Material Material;
                public int WaveCount;
                public Vector4[] WaveData;
                public Vector4[] WaveStyle;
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
                if (!resourcesData.cameraColor.IsValid() || resourcesData.isActiveTargetBackBuffer) return;

                TextureHandle source = resourcesData.cameraColor;
                TextureDesc desc = renderGraph.GetTextureDesc(source);
                desc.name = "_ShockwaveDistortedColor";
                desc.clearBuffer = false;
                desc.depthBufferBits = 0;

                // 1-Pass Distortion Blit + RenderGraph cameraColor swap (50% less fullscreen bandwidth vs 2-pass copy)
                TextureHandle destination = renderGraph.CreateTexture(desc);

                int clampedCount = Mathf.Min(count, 4);
                var srcData = ShockwaveDistortionState.WaveData;
                var srcStyle = ShockwaveDistortionState.WaveStyle;
                for (int i = 0; i < clampedCount; i++)
                {
                    _waveDataSnapshot[i] = srcData[i];
                    _waveStyleSnapshot[i] = srcStyle[i];
                }

                using (var builder = renderGraph.AddRasterRenderPass<PassData>(passName, out var passData, profilingSampler))
                {
                    passData.Source = source;
                    passData.Material = _passMaterial;
                    passData.WaveCount = clampedCount;
                    passData.WaveData = _waveDataSnapshot;
                    passData.WaveStyle = _waveStyleSnapshot;

                    builder.UseTexture(source, AccessFlags.Read);
                    builder.SetRenderAttachment(destination, 0, AccessFlags.Write);

                    builder.SetRenderFunc(static (PassData data, RasterGraphContext rgContext) =>
                    {
                        data.Material.SetInt(ActiveWaveCountId, data.WaveCount);
                        data.Material.SetVectorArray(WaveDataId, data.WaveData);
                        data.Material.SetVectorArray(WaveStyleId, data.WaveStyle);
                        Blitter.BlitTexture(rgContext.cmd, data.Source, new Vector4(1f, 1f, 0f, 0f), data.Material, 0);
                    });
                }

                resourcesData.cameraColor = destination;
            }
        }
    }
}
