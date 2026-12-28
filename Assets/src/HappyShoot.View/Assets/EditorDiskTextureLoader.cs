using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HappyShoot.View.Assets
{
    /// <summary>
    /// Centralized Editor-only PNG disk hot-reload loader with strict Texture2D ownership tracking.
    /// Eliminates duplicated File.ReadAllBytes + LoadImage blocks across sprite loaders and seals
    /// native Texture2D memory leaks by destroying every owned disk texture on ClearCache().
    /// </summary>
    public static class EditorDiskTextureLoader
    {
#if UNITY_EDITOR
        private static readonly Dictionary<string, Texture2D> _cache =
            new Dictionary<string, Texture2D>(64, StringComparer.OrdinalIgnoreCase);

        private static readonly List<Texture2D> _ownedTextures = new List<Texture2D>(32);

        public static int OwnedTextureCount => _ownedTextures.Count;

        public static Texture2D TryLoadFromResourcesRelativePath(
            string resourcePath,
            FilterMode filterMode = FilterMode.Bilinear,
            int anisoLevel = 0,
            TextureWrapMode wrapMode = TextureWrapMode.Clamp,
            bool applyTextureSettings = true)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            if (_cache.TryGetValue(resourcePath, out var cached) && cached != null)
            {
                return cached;
            }

            string normalized = resourcePath.Replace('/', Path.DirectorySeparatorChar);
            string diskPath = Path.Combine(Application.dataPath, "Resources", normalized + ".png");
            if (!File.Exists(diskPath)) return null;

            Texture2D diskTex = null;
            try
            {
                byte[] fileData = File.ReadAllBytes(diskPath);
                diskTex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
                if (diskTex.LoadImage(fileData, markNonReadable: true))
                {
                    if (applyTextureSettings)
                    {
                        diskTex.filterMode = filterMode;
                        diskTex.anisoLevel = anisoLevel;
                        diskTex.wrapMode = wrapMode;
                    }
                    _ownedTextures.Add(diskTex);
                    _cache[resourcePath] = diskTex;
                    Texture2D result = diskTex;
                    diskTex = null;
                    return result;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[EditorDiskTextureLoader] Failed loading '{diskPath}': {ex.Message}");
            }
            finally
            {
                if (diskTex != null)
                {
                    DestroyTextureSafe(diskTex);
                }
            }

            return null;
        }

        public static void ClearCache()
        {
            _cache.Clear();
            for (int i = 0; i < _ownedTextures.Count; i++)
            {
                var tex = _ownedTextures[i];
                if (tex != null)
                {
                    DestroyTextureSafe(tex);
                }
            }
            _ownedTextures.Clear();
        }

        private static void DestroyTextureSafe(Texture2D tex)
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(tex);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
#else
        public static int OwnedTextureCount => 0;

        public static Texture2D TryLoadFromResourcesRelativePath(
            string resourcePath,
            FilterMode filterMode = FilterMode.Bilinear,
            int anisoLevel = 0,
            TextureWrapMode wrapMode = TextureWrapMode.Clamp,
            bool applyTextureSettings = true)
        {
            return null;
        }

        public static void ClearCache()
        {
        }
#endif
    }
}
