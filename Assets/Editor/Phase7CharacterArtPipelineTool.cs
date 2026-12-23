#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using HappyShoot.View.Utils;

namespace HappyShoot.Editor
{
    /// <summary>
    /// One-click & CLI headless asset pipeline for Phase 7 Stage B:
    /// 1) Generates 19 high-res pixel-art weapons + 42 articulated chibi hero part PNGs
    /// 2) Normalizes TextureImporters (FilterMode.Point, exact PPU/Pivots, PC=BC7 / Android=ASTC_6x6)
    /// 3) Repacks Atlas_Characters.spriteatlasv2 with Characters + Heroes + Weapons (single-atlas batching)
    /// 4) Registers all new sprites inside Assets/Resources/Art/ArtPackCatalog.asset
    /// CLI: -batchmode -nographics -quit -executeMethod HappyShoot.Editor.Phase7CharacterArtPipelineTool.BuildAll
    /// </summary>
    public static class Phase7CharacterArtPipelineTool
    {
        private const string ArtCatalogPath = "Assets/Resources/Art/ArtPackCatalog.asset";
        private const string CharactersAtlasPath = "Assets/Resources/Art/Atlases/Atlas_Characters.spriteatlasv2";

        [MenuItem("HappyShoot/Phase 7/Build Stage B Hero Parts & Weapons", priority = 62)]
        public static void BuildAll()
        {
            Debug.Log("[Phase7StageB] === Starting Stage B Hero Parts & Weapons Art Bake ===");

            int weaponCount = Phase7WeaponArtGenerator.GenerateAll();
            int partCount = Phase7HeroPartsGenerator.GenerateAll();

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            NormalizeStageBSpriteImporters();
            var charactersAtlas = RebuildCharactersAtlas();
            UpdateArtPackCatalog(charactersAtlas);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[Phase7StageB] === Stage B Bake COMPLETED (Weapons={weaponCount}, HeroParts={partCount}) ===");
        }

        private static void NormalizeStageBSpriteImporters()
        {
            // 1. Segmented Hero Head & Torso PNGs (exact PPU & Pivot matching CustomHeroSpriteLoader)
            string[] dirs = { "front", "front_diagonal", "side", "back_diagonal", "back" };
            for (int i = 0; i < dirs.Length; i++)
            {
                ConfigureSprite($"{Phase7HeroPartsGenerator.HeroesPartsFolder}/warrior_{dirs[i]}_head.png", 420f, new Vector2(0.5f, 0.30f), 512);
                ConfigureSprite($"{Phase7HeroPartsGenerator.HeroesPartsFolder}/warrior_{dirs[i]}_torso.png", 420f, new Vector2(0.5f, 0.30f), 512);
                ConfigureSprite($"{Phase7HeroPartsGenerator.HeroesPartsFolder}/wizard_{dirs[i]}_head.png", 360f, new Vector2(0.5f, 0.30f), 512);
                ConfigureSprite($"{Phase7HeroPartsGenerator.HeroesPartsFolder}/wizard_{dirs[i]}_torso.png", 360f, new Vector2(0.5f, 0.30f), 512);
                ConfigureSprite($"{Phase7HeroPartsGenerator.HeroesPartsFolder}/ranger_{dirs[i]}_head.png", 320f, new Vector2(0.5f, 0.30f), 512);
                ConfigureSprite($"{Phase7HeroPartsGenerator.HeroesPartsFolder}/ranger_{dirs[i]}_torso.png", 320f, new Vector2(0.5f, 0.30f), 512);
            }

            // 2. Articulated Limbs & Capes
            string[] prefixes = { "warrior", "wizard", "ranger" };
            for (int i = 0; i < prefixes.Length; i++)
            {
                string p = prefixes[i];
                ConfigureSprite($"{Phase7HeroPartsGenerator.HeroesPartsFolder}/{p}_foot.png", 360f, new Vector2(0.5f, 0.72f), 128);
                ConfigureSprite($"{Phase7HeroPartsGenerator.HeroesPartsFolder}/{p}_hand_front.png", 360f, new Vector2(0.5f, 0.50f), 128);
                ConfigureSprite($"{Phase7HeroPartsGenerator.HeroesPartsFolder}/{p}_hand_back.png", 360f, new Vector2(0.5f, 0.50f), 128);
                ConfigureSprite($"{Phase7HeroPartsGenerator.HeroesPartsFolder}/{p}_cape_tail.png", 300f, new Vector2(0.5f, 0.88f), 256);
            }

            // 3. High-Res Pixel-Art Weapons (exact grip pivots matching legacy orientations)
            ConfigureSprite($"{Phase7WeaponArtGenerator.WeaponsFolder}/sword_t1_steel.png", 220f, new Vector2(0.20f, 0.50f), 256);
            ConfigureSprite($"{Phase7WeaponArtGenerator.WeaponsFolder}/sword_t2_runic_gold.png", 215f, new Vector2(0.20f, 0.50f), 256);
            ConfigureSprite($"{Phase7WeaponArtGenerator.WeaponsFolder}/sword_t3_bloodeater.png", 210f, new Vector2(0.20f, 0.50f), 256);
            ConfigureSprite($"{Phase7WeaponArtGenerator.WeaponsFolder}/sword_smear_gold.png", 190f, new Vector2(0.20f, 0.50f), 256);
            ConfigureSprite($"{Phase7WeaponArtGenerator.WeaponsFolder}/sword_smear_blood.png", 190f, new Vector2(0.20f, 0.50f), 256);

            string[] staves = { "staff_t1_wood", "staff_t2_arcane_gold", "staff_t3_inferno", "staff_t3_glacial", "staff_t3_gigastorm" };
            for (int i = 0; i < staves.Length; i++)
            {
                ConfigureSprite($"{Phase7WeaponArtGenerator.WeaponsFolder}/{staves[i]}.png", 210f, new Vector2(0.50f, 0.44f), 256);
            }

            string[] bowTiers = { "bow_t1_hunter", "bow_t2_elven", "bow_t3_stormbow" };
            string[] bowStates = { "rest", "half", "full" };
            for (int t = 0; t < bowTiers.Length; t++)
            {
                for (int s = 0; s < bowStates.Length; s++)
                {
                    ConfigureSprite($"{Phase7WeaponArtGenerator.WeaponsFolder}/{bowTiers[t]}_{bowStates[s]}.png", 220f, new Vector2(0.52f, 0.50f), 256);
                }
            }
        }

        private static void ConfigureSprite(string assetPath, float ppu, Vector2 pivot, int maxSize)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = maxSize,
                format = TextureImporterFormat.ASTC_6x6
            });
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Standalone",
                overridden = true,
                maxTextureSize = maxSize,
                format = TextureImporterFormat.BC7
            });

            importer.SaveAndReimport();
        }

        private static SpriteAtlas RebuildCharactersAtlas()
        {
            string[] folders =
            {
                "Assets/Resources/Characters",
                Phase7HeroPartsGenerator.HeroesPartsFolder,
                Phase7WeaponArtGenerator.WeaponsFolder
            };

            var atlasAsset = new SpriteAtlasAsset();
            var packables = new List<UnityEngine.Object>();
            for (int i = 0; i < folders.Length; i++)
            {
                if (!AssetDatabase.IsValidFolder(folders[i])) continue;
                var obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(folders[i]);
                if (obj != null) packables.Add(obj);
            }
            if (packables.Count > 0) atlasAsset.Add(packables.ToArray());

            SpriteAtlasAsset.Save(atlasAsset, CharactersAtlasPath);
            AssetDatabase.ImportAsset(CharactersAtlasPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(CharactersAtlasPath) as SpriteAtlasImporter;
            if (importer != null)
            {
                importer.includeInBuild = true;
                importer.packingSettings = new SpriteAtlasPackingSettings
                {
                    enableRotation = false,
                    enableTightPacking = false,
                    padding = 4
                };
                importer.textureSettings = new SpriteAtlasTextureSettings
                {
                    readable = false,
                    generateMipMaps = false,
                    sRGB = true,
                    filterMode = FilterMode.Point
                };
                importer.SetPlatformSettings(new TextureImporterPlatformSettings
                {
                    name = "DefaultTexturePlatform",
                    maxTextureSize = 4096,
                    textureCompression = TextureImporterCompression.Compressed
                });
                importer.SetPlatformSettings(new TextureImporterPlatformSettings
                {
                    name = "Android",
                    overridden = true,
                    maxTextureSize = 2048,
                    format = TextureImporterFormat.ASTC_6x6
                });
                importer.SaveAndReimport();
            }

            AssetDatabase.SaveAssets();
            SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);
            return AssetDatabase.LoadAssetAtPath<SpriteAtlas>(CharactersAtlasPath);
        }

        private static void UpdateArtPackCatalog(SpriteAtlas charactersAtlas)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ArtPackCatalogAsset>(ArtCatalogPath);
            if (catalog == null)
            {
                Debug.LogWarning($"[Phase7StageB] ArtPackCatalog not found at {ArtCatalogPath}.");
                return;
            }

            if (charactersAtlas != null) catalog.CharactersAtlas = charactersAtlas;

            string[] heroFolders =
            {
                "Assets/Resources/Characters",
                Phase7HeroPartsGenerator.HeroesPartsFolder,
                Phase7WeaponArtGenerator.WeaponsFolder
            };

            var list = new List<ArtPackCatalogAsset.SpriteEntry>(96);
            for (int i = 0; i < heroFolders.Length; i++)
            {
                if (!AssetDatabase.IsValidFolder(heroFolders[i])) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { heroFolders[i] }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sp == null) continue;
                    list.Add(new ArtPackCatalogAsset.SpriteEntry
                    {
                        Key = Path.GetFileNameWithoutExtension(path),
                        Sprite = sp
                    });
                }
            }

            catalog.HeroSprites = list.ToArray();
            catalog.RebuildLookup();
            EditorUtility.SetDirty(catalog);
            Debug.Log($"[Phase7StageB] Updated ArtPackCatalog.HeroSprites count = {catalog.HeroSprites.Length}");
        }
    }
}
#endif
