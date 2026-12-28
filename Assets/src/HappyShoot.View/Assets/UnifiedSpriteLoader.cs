using System;
using UnityEngine;
using HappyShoot.View.Hub;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Assets
{
    /// <summary>
    /// Immutable specification for a 4-tier sprite load request.
    /// </summary>
    public readonly struct SpriteLoadRequest
    {
        public readonly string AtlasKey;
        public readonly string ResourcePath;
        public readonly Vector2 Pivot;
        public readonly float Ppu;
        public readonly FilterMode FilterMode;
        public readonly int AnisoLevel;
        public readonly TextureWrapMode WrapMode;
        public readonly bool OverrideTextureSettings;

        public SpriteLoadRequest(
            string atlasKey,
            string resourcePath,
            Vector2 pivot,
            float ppu,
            FilterMode filterMode = FilterMode.Bilinear,
            int anisoLevel = 0,
            TextureWrapMode wrapMode = TextureWrapMode.Clamp,
            bool overrideTextureSettings = true)
        {
            AtlasKey = atlasKey;
            ResourcePath = resourcePath;
            Pivot = pivot;
            Ppu = ppu;
            FilterMode = filterMode;
            AnisoLevel = anisoLevel;
            WrapMode = wrapMode;
            OverrideTextureSettings = overrideTextureSettings;
        }
    }

    /// <summary>
    /// Unified 4-tier sprite resolution engine:
    /// 1) SpriteAtlasProvider (ArtPackCatalog, 0-GC batched)
    /// 2) Resources.Load&lt;Texture2D/Sprite&gt; (Unity imported GPU-only asset)
    /// 3) EditorDiskTextureLoader (UNITY_EDITOR-only hot-reload fallback with tracked ownership)
    /// 4) Procedural fallback delegate
    /// Also provides centralized ClearAllCaches() teardown across all registries and loaders.
    /// </summary>
    public static class UnifiedSpriteLoader
    {
        public static Sprite ResolveSprite(in SpriteLoadRequest req, Func<Sprite> proceduralFallback = null)
        {
            // 1. Primary: ScriptableObject ArtPackCatalog / SpriteAtlas
            if (!string.IsNullOrEmpty(req.AtlasKey))
            {
                Sprite atlasSprite = SpriteAtlasProvider.TryGetSprite(req.AtlasKey);
                if (atlasSprite != null) return atlasSprite;
            }

            // 2. Unity Resources (imported GPU-only asset)
            Texture2D tex = TryLoadTextureFromResources(req.ResourcePath);

            // 3. Editor-only disk fallback
#if UNITY_EDITOR
            if (tex == null && !string.IsNullOrEmpty(req.ResourcePath))
            {
                tex = EditorDiskTextureLoader.TryLoadFromResourcesRelativePath(
                    req.ResourcePath,
                    req.FilterMode,
                    req.AnisoLevel,
                    req.WrapMode,
                    req.OverrideTextureSettings);
            }
#endif

            if (tex != null)
            {
                if (req.OverrideTextureSettings)
                {
                    tex.filterMode = req.FilterMode;
                    tex.anisoLevel = req.AnisoLevel;
                    tex.wrapMode = req.WrapMode;
                }
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), req.Pivot, req.Ppu);
            }

            // 4. Procedural fallback
            return proceduralFallback != null ? proceduralFallback() : null;
        }

        public static Sprite ResolveSpriteFromCandidates(
            string atlasKey,
            string[] resourcePaths,
            Vector2 pivot,
            float ppu,
            FilterMode filterMode = FilterMode.Bilinear,
            TextureWrapMode wrapMode = TextureWrapMode.Clamp,
            Func<Sprite> proceduralFallback = null)
        {
            if (!string.IsNullOrEmpty(atlasKey))
            {
                Sprite atlasSprite = SpriteAtlasProvider.TryGetSprite(atlasKey);
                if (atlasSprite != null) return atlasSprite;
            }

            Texture2D tex = null;
            if (resourcePaths != null)
            {
                for (int i = 0; i < resourcePaths.Length; i++)
                {
                    tex = TryLoadTextureFromResources(resourcePaths[i]);
                    if (tex != null) break;
                }

#if UNITY_EDITOR
                if (tex == null)
                {
                    for (int i = 0; i < resourcePaths.Length; i++)
                    {
                        tex = EditorDiskTextureLoader.TryLoadFromResourcesRelativePath(
                            resourcePaths[i], filterMode, anisoLevel: 0, wrapMode: wrapMode, applyTextureSettings: true);
                        if (tex != null) break;
                    }
                }
#endif
            }

            if (tex != null)
            {
                tex.filterMode = filterMode;
                tex.wrapMode = wrapMode;
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
            }

            return proceduralFallback != null ? proceduralFallback() : null;
        }

        /// <summary>
        /// Loads a Concept C PNG from Resources (or Editor disk fallback) without mutating texture settings,
        /// computing PPU = max(width, height) * ppuScale.
        /// </summary>
        public static Sprite ResolveNormalizedSprite(string resourcePath, Vector2 pivot, float ppuScale)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
#if UNITY_EDITOR
            if (tex == null)
            {
                tex = EditorDiskTextureLoader.TryLoadFromResourcesRelativePath(
                    resourcePath, FilterMode.Bilinear, anisoLevel: 0, wrapMode: TextureWrapMode.Clamp, applyTextureSettings: false);
            }
#endif
            if (tex != null)
            {
                float maxDim = Mathf.Max(1, Mathf.Max(tex.width, tex.height));
                float ppu = maxDim * ppuScale;
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
            }

            return Resources.Load<Sprite>(resourcePath);
        }

        /// <summary>
        /// Loads a Concept C PNG from Resources (or Editor disk fallback) without mutating texture settings,
        /// using an explicit fixed PPU.
        /// </summary>
        public static Sprite ResolveFixedPpuSprite(string resourcePath, Vector2 pivot, float ppu)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
#if UNITY_EDITOR
            if (tex == null)
            {
                tex = EditorDiskTextureLoader.TryLoadFromResourcesRelativePath(
                    resourcePath, FilterMode.Bilinear, anisoLevel: 0, wrapMode: TextureWrapMode.Clamp, applyTextureSettings: false);
            }
#endif
            if (tex != null)
            {
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
            }

            return Resources.Load<Sprite>(resourcePath);
        }

        /// <summary>
        /// Loads a seamless world tile PNG from Resources (or Editor disk fallback) without mutating texture settings,
        /// computing PPU = tex.width / worldWidth so the sprite maps exactly to worldWidth meters.
        /// </summary>
        public static Sprite ResolveWorldSizedSprite(string resourcePath, Vector2 pivot, float worldWidth)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
#if UNITY_EDITOR
            if (tex == null)
            {
                tex = EditorDiskTextureLoader.TryLoadFromResourcesRelativePath(
                    resourcePath, FilterMode.Bilinear, anisoLevel: 0, wrapMode: TextureWrapMode.Clamp, applyTextureSettings: false);
            }
#endif
            if (tex != null)
            {
                float ppu = tex.width / Mathf.Max(0.01f, worldWidth);
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
            }

            return Resources.Load<Sprite>(resourcePath);
        }

        public static void ClearAllCaches()
        {
            SpriteAtlasProvider.ClearCache();
            MonsterVisualRegistry.ClearCache();
            BattleVfxArtCatalog.ClearCache();
            BiomeVisualRegistry.ClearCache();
            CustomHeroSpriteLoader.ClearCache();
            CustomResourceSpriteLoader.ClearCache();
            CustomSkillSpriteLoader.ClearCache();
            BlizzardSpriteHelper.ClearCache();
            HubCustomArtLoader.ClearCache();
            EditorDiskTextureLoader.ClearCache();
        }

        private static Texture2D TryLoadTextureFromResources(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null) return tex;

            Sprite sp = Resources.Load<Sprite>(resourcePath);
            return sp != null ? sp.texture : null;
        }
    }
}
