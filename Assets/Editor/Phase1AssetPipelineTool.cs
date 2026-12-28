#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.U2D;
using HappyShoot.Domain.Events;
using HappyShoot.View.Audio;
using HappyShoot.View.Utils;

namespace HappyShoot.Editor
{
    /// <summary>
    /// One-click & CLI headless asset pipeline for HappyShoot Phase 1:
    /// 1) Normalizes SFX (ADPCM) & BGM (Vorbis Streaming) audio imports
    /// 2) Creates/updates HappyShootMixer.mixer (Master/BGM/SFX/UI + exposed dB params + Normal/Paused snapshots)
    /// 3) Builds AudioPackCatalog.asset (ScriptableObject)
    /// 4) Normalizes 2D sprite TextureImporters (exact PPU, Pivot, BC7/ASTC 6x6 compression)
    /// 5) Builds & packs 4 domain SpriteAtlas v2 assets (Characters, Monsters, SkillsVfx, WorldDrops)
    /// 6) Builds ArtPackCatalog.asset (ScriptableObject)
    /// CLI: -batchmode -nographics -quit -executeMethod HappyShoot.Editor.Phase1AssetPipelineTool.BuildAll
    /// </summary>
    public static class Phase1AssetPipelineTool
    {
        private const string ArtCatalogPath = "Assets/Resources/Art/ArtPackCatalog.asset";
        private const string AtlasFolder = "Assets/Resources/Art/Atlases";

        [MenuItem("HappyShoot/Assets/Build Phase 1 Audio & Art Packs", priority = 40)]
        public static void BuildAll()
        {
            Debug.Log("[Phase1AssetPipeline] === Starting Phase 1 Asset Bake ===");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Phase1AudioPipelineBuilder.NormalizeAudioImporters();
            var mixer = Phase1AudioPipelineBuilder.CreateOrUpdateAudioMixer(EnsureFolder);
            Phase1AudioPipelineBuilder.BuildAudioCatalog(mixer, EnsureFolder);

            NormalizeSpriteImporters();
            var atlases = BuildSpriteAtlases();
            BuildArtCatalog(atlases);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Phase1AssetPipeline] === Phase 1 Asset Bake COMPLETED SUCCESSFULLY ===");
        }

        private static void NormalizeSpriteImporters()
        {
            // 1. DefaultFantasy 23 new art pack sprites
            ConfigureSpritesInFolder("Assets/Art/Packs/DefaultFantasy/Monsters", 256f, new Vector2(0.5f, 0.20f), FilterMode.Bilinear, 512);
            ConfigureSpritesInFolder("Assets/Art/Packs/DefaultFantasy/Vfx", 128f, new Vector2(0.5f, 0.50f), FilterMode.Bilinear, 256);

            // Specific World objects & 24m seamless tiles (256 / 24 = 10.666667 PPU!)
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/tile_stone_classic.png", 256f / 24f, new Vector2(0.5f, 0.5f), FilterMode.Point, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/tile_stone_cracked.png", 256f / 24f, new Vector2(0.5f, 0.5f), FilterMode.Point, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/tile_stone_runic.png", 256f / 24f, new Vector2(0.5f, 0.5f), FilterMode.Point, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/tile_stone_moss.png", 256f / 24f, new Vector2(0.5f, 0.5f), FilterMode.Point, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/arcane_core_crystal.png", 128f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/arcane_core_aura_ring.png", 23.27f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/carriage_chassis.png", 128f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/carriage_wheel.png", 320f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/Vfx/telegraph_cone.png", 110f, new Vector2(12f / 128f, 0.5f), FilterMode.Bilinear, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/Monsters/pursuit_gargoyle.png", 256f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);

            // 2. Existing Resources Heroes (exact PPU & Pivot matching CustomHeroSpriteLoader)
            ConfigureSpritesInFolder("Assets/Resources/Characters/Warrior", 420f, new Vector2(0.5f, 0.30f), FilterMode.Point, 512);
            ConfigureSpritesInFolder("Assets/Resources/Characters/Ranger", 320f, new Vector2(0.5f, 0.30f), FilterMode.Point, 512);
            ConfigureSpritesInFolder("Assets/Resources/Characters/Wizard", 360f, new Vector2(0.5f, 0.30f), FilterMode.Point, 512);

            // 3. Existing Resources Monsters (exact PPU & Pivot matching CustomMonsterSpriteLoader)
            ConfigureSingleSprite("Assets/Resources/Monsters/Slime/slime.png", 1400f, new Vector2(0.5f, 0.20f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/VampireBat/vampirebat.png", 650f, new Vector2(0.5f, 0.50f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/Skeleton/skeleton.png", 750f, new Vector2(0.5f, 0.15f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/FireImp/fireimp.png", 650f, new Vector2(0.5f, 0.20f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/ToxicSpider/toxicspider.png", 650f, new Vector2(0.5f, 0.20f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/DarkKnight/darknight.png", 600f, new Vector2(0.5f, 0.22f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/AncientRockGolem/ancientrockgolem.png", 650f, new Vector2(0.5f, 0.12f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/Boss1/boss1.png", 550f, new Vector2(0.5f, 0.15f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/Boss2/boss2.png", 550f, new Vector2(0.5f, 0.15f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/LichKing/lichking.png", 650f, new Vector2(0.5f, 0.15f), FilterMode.Bilinear, 1024);

            // 4. Existing Resources Drops & Skills (exact PPU & Pivot matching CustomResourceSpriteLoader & CustomSkillSpriteLoader)
            ConfigureSingleSprite("Assets/Resources/Drops/Ruby/ruby.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Drops/Emerald/emerald.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Drops/Amethyst/amethyst.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Drops/Exp1/exp1.png", 650f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Drops/Exp2/exp2.png", 617.5f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Drops/goldcoin/goldcoin.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Drops/Portal/portal.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Drops/Portal/portal_frame.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Drops/Portal/portal_core.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Drops/VacuumOrb/vacuum_orb.png", 580f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);

            ConfigureSingleSprite("Assets/Resources/Skills/FireBall/fireball_comet_ready.png", 350f, new Vector2(0.7556f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Skills/FireBall/fireball_explosion_ready.png", 350f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Skills/FireBall/icon_fireball_ready.png", 100f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Skills/FrostNova/frost_ring_ready.png", 1024f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Skills/FrostNova/ice_shard_ready.png", 1024f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Skills/FrostNova/icon_frost_nova_ready.png", 100f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Skills/ChainLightning/chainlightning_ready.png", 1584f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Skills/ChainLightning/lightning_spark_ready.png", 1000f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Skills/ChainLightning/icon_chain_lightning_ready.png", 100f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Skills/Blizzard/blizzard_icicle_ready.png", 550f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Skills/Blizzard/blizzard_rune_circle_ready.png", 1024f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Skills/Blizzard/blizzard_vortex_ready.png", 1024f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Skills/Blizzard/icon_blizzard_ready.png", 100f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
        }

        private static void ConfigureSpritesInFolder(string folder, float ppu, Vector2 pivot, FilterMode filterMode, int maxSize)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                ConfigureSingleSprite(AssetDatabase.GUIDToAssetPath(guid), ppu, pivot, filterMode, maxSize);
            }
        }

        private static void ConfigureSingleSprite(string assetPath, float ppu, Vector2 pivot, FilterMode filterMode, int maxSize)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = false;
            importer.filterMode = filterMode;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            var androidPlatform = new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = maxSize,
                format = TextureImporterFormat.ASTC_6x6
            };
            importer.SetPlatformTextureSettings(androidPlatform);

            var standalonePlatform = new TextureImporterPlatformSettings
            {
                name = "Standalone",
                overridden = true,
                maxTextureSize = maxSize,
                format = TextureImporterFormat.BC7
            };
            importer.SetPlatformTextureSettings(standalonePlatform);

            importer.SaveAndReimport();
        }

        private static Dictionary<string, SpriteAtlas> BuildSpriteAtlases()
        {
            EnsureFolder(AtlasFolder);
            var results = new Dictionary<string, SpriteAtlas>();

            results["Characters"] = CreateAtlas("Atlas_Characters", new[]
            {
                "Assets/Resources/Characters",
                "Assets/Art/Packs/DefaultFantasy/Heroes",
                "Assets/Art/Packs/DefaultFantasy/Weapons"
            }, FilterMode.Point, maxTextureSize: 4096, generateMipMaps: false, enableTightPacking: false, padding: 4);
            results["Monsters"] = CreateAtlas("Atlas_Monsters", new[] { "Assets/Resources/Monsters", "Assets/Art/Packs/DefaultFantasy/Monsters" }, FilterMode.Bilinear, maxTextureSize: 4096, generateMipMaps: true, enableTightPacking: true, padding: 8);
            results["SkillsVfx"] = CreateAtlas("Atlas_SkillsVfx", new[] { "Assets/Resources/Skills", "Assets/Art/Packs/DefaultFantasy/Vfx" }, FilterMode.Bilinear, maxTextureSize: 4096, generateMipMaps: true, enableTightPacking: true, padding: 8);
            results["WorldDrops"] = CreateAtlas("Atlas_WorldDrops", new[] { "Assets/Resources/Drops", "Assets/Art/Packs/DefaultFantasy/World" }, FilterMode.Bilinear, maxTextureSize: 2048, generateMipMaps: false, enableTightPacking: false, padding: 4);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);
            Debug.Log("[Phase1AssetPipeline] Packed 4 domain SpriteAtlases (v2).");
            return results;
        }

        private static SpriteAtlas CreateAtlas(
            string atlasName,
            string[] folders,
            FilterMode filterMode,
            int maxTextureSize = 2048,
            bool generateMipMaps = false,
            bool enableTightPacking = false,
            int padding = 4)
        {
            string path = $"{AtlasFolder}/{atlasName}.spriteatlasv2";
            var atlasAsset = new SpriteAtlasAsset();

            var packables = new List<UnityEngine.Object>();
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                var folderObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(folder);
                if (folderObj != null) packables.Add(folderObj);
            }
            if (packables.Count > 0)
            {
                atlasAsset.Add(packables.ToArray());
            }

            SpriteAtlasAsset.Save(atlasAsset, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
            if (importer != null)
            {
                importer.includeInBuild = true;
                importer.packingSettings = new SpriteAtlasPackingSettings
                {
                    enableRotation = false,
                    enableTightPacking = enableTightPacking,
                    padding = padding
                };
                importer.textureSettings = new SpriteAtlasTextureSettings
                {
                    readable = false,
                    generateMipMaps = generateMipMaps,
                    sRGB = true,
                    filterMode = filterMode
                };
                importer.SetPlatformSettings(new TextureImporterPlatformSettings
                {
                    name = "DefaultTexturePlatform",
                    maxTextureSize = maxTextureSize,
                    textureCompression = TextureImporterCompression.Compressed
                });
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
        }

        private static void BuildArtCatalog(Dictionary<string, SpriteAtlas> atlases)
        {
            EnsureFolder("Assets/Resources/Art");
            var catalog = AssetDatabase.LoadAssetAtPath<ArtPackCatalogAsset>(ArtCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ArtPackCatalogAsset>();
                AssetDatabase.CreateAsset(catalog, ArtCatalogPath);
            }

            catalog.CharactersAtlas = atlases.TryGetValue("Characters", out var c) ? c : null;
            catalog.MonstersAtlas = atlases.TryGetValue("Monsters", out var m) ? m : null;
            catalog.SkillsVfxAtlas = atlases.TryGetValue("SkillsVfx", out var s) ? s : null;
            catalog.WorldDropsAtlas = atlases.TryGetValue("WorldDrops", out var w) ? w : null;

            catalog.HeroSprites = CollectSpritesFromFolders(new[]
            {
                "Assets/Resources/Characters",
                "Assets/Art/Packs/DefaultFantasy/Heroes",
                "Assets/Art/Packs/DefaultFantasy/Weapons"
            });
            catalog.MonsterSprites = CollectSpritesFromFolders(new[] { "Assets/Resources/Monsters", "Assets/Art/Packs/DefaultFantasy/Monsters" });
            catalog.ResourceSprites = CollectSpritesFromFolders(new[] { "Assets/Resources/Drops" });
            catalog.SkillSprites = CollectSpritesFromFolders(new[] { "Assets/Resources/Skills" });
            catalog.WorldSprites = CollectSpritesFromFolders(new[] { "Assets/Art/Packs/DefaultFantasy/World" });
            catalog.VfxSprites = CollectSpritesFromFolders(new[] { "Assets/Art/Packs/DefaultFantasy/Vfx" });

            EditorUtility.SetDirty(catalog);
            Debug.Log($"[Phase1AssetPipeline] Built ArtPackCatalog: Heroes={catalog.HeroSprites.Length}, Monsters={catalog.MonsterSprites.Length}, Resources={catalog.ResourceSprites.Length}, Skills={catalog.SkillSprites.Length}, World={catalog.WorldSprites.Length}, Vfx={catalog.VfxSprites.Length}");
        }

        private static ArtPackCatalogAsset.SpriteEntry[] CollectSpritesFromFolders(string[] folders)
        {
            var list = new List<ArtPackCatalogAsset.SpriteEntry>();
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sp == null) continue;
                    string key = Path.GetFileNameWithoutExtension(path);
                    list.Add(new ArtPackCatalogAsset.SpriteEntry { Key = key, Sprite = sp });
                }
            }
            return list.ToArray();
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
