using System;
using System.IO;
using UnityEngine;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.View.Forge;
using HappyShoot.View.Shop;
using HappyShoot.View.SkillTree;

namespace HappyShoot.View.Save
{
    /// <summary>
    /// Crash-safe file-based storage for UnifiedSaveData in Application.persistentDataPath.
    /// Writes atomically via .tmp -> .bak backup -> replace, automatically recovers from .bak on corruption,
    /// and migrates legacy v1 PlayerPrefs saves seamlessly on first launch.
    /// </summary>
    public class FileUnifiedSaveStorage : IUnifiedSaveStorage
    {
        private readonly string _primaryPath;
        private readonly string _backupPath;
        private readonly string _tempPath;

        public string SaveFilePath => _primaryPath;

        public FileUnifiedSaveStorage(string customFilePath = null)
        {
            _primaryPath = string.IsNullOrEmpty(customFilePath)
                ? Path.Combine(Application.persistentDataPath, "happyshoot_save.json")
                : customFilePath;
            _backupPath = _primaryPath + ".bak";
            _tempPath = _primaryPath + ".tmp";
        }

        public bool HasSave() => File.Exists(_primaryPath) || File.Exists(_backupPath);

        public UnifiedSaveData Load()
        {
            var data = TryReadFile(_primaryPath);
            if (data != null) return data;

            // Automatic recovery from backup if primary is missing or corrupted
            data = TryReadFile(_backupPath);
            if (data != null)
            {
                Debug.LogWarning("[FileUnifiedSaveStorage] Primary save corrupt or missing; recovered from .bak backup.");
                return data;
            }

            return null;
        }

        public void Save(UnifiedSaveData data)
        {
            if (data == null) return;
            try
            {
                string dir = Path.GetDirectoryName(_primaryPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(_tempPath, json);

                if (File.Exists(_primaryPath))
                {
                    File.Copy(_primaryPath, _backupPath, overwrite: true);
                }

                File.Copy(_tempPath, _primaryPath, overwrite: true);
                if (File.Exists(_tempPath))
                {
                    File.Delete(_tempPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FileUnifiedSaveStorage] Failed to write unified save file: {ex.Message}");
            }
        }

        public void Delete()
        {
            try
            {
                if (File.Exists(_primaryPath)) File.Delete(_primaryPath);
                if (File.Exists(_backupPath)) File.Delete(_backupPath);
                if (File.Exists(_tempPath)) File.Delete(_tempPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FileUnifiedSaveStorage] Delete warning: {ex.Message}");
            }
        }

        /// <summary>
        /// Checks legacy PlayerPrefs keys on first launch and imports them into UnifiedSaveManager.
        /// </summary>
        public static void MigrateLegacyPlayerPrefsIfNeeded(UnifiedSaveManager manager)
        {
            if (manager == null || manager.HasExistingSave) return;

            bool hasLegacyTree = PlayerPrefs.HasKey("HappyShoot_SkillTreeSave_v1");
            bool hasLegacyForge = PlayerPrefs.HasKey("HappyShoot_ForgeSave_v1");
            bool hasLegacyMeta = PlayerPrefs.HasKey("HappyShoot_MetaSave");
            bool hasLegacyStartSkill = PlayerPrefs.HasKey("HappyShoot_StartSkill");

            if (!hasLegacyTree && !hasLegacyForge && !hasLegacyMeta && !hasLegacyStartSkill)
            {
                return;
            }

            SkillTreeSaveData legacyTree = hasLegacyTree ? new JsonSkillTreeStorage().Load() : null;
            ForgeSaveData legacyForge = hasLegacyForge ? new JsonForgeStorage().Load() : null;
            MetaUpgradeSaveData legacyMeta = hasLegacyMeta ? new JsonPlayerPrefsStorage().Load() : null;
            string legacyStartSkill = hasLegacyStartSkill ? PlayerPrefs.GetString("HappyShoot_StartSkill", "fireball") : null;

            manager.MigrateFromLegacy(legacyTree, legacyForge, legacyMeta, legacyStartSkill);
            Debug.Log("[FileUnifiedSaveStorage] Migrated legacy PlayerPrefs save data into happyshoot_save.json (Schema v2).");
        }

        private static UnifiedSaveData TryReadFile(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<UnifiedSaveData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FileUnifiedSaveStorage] Failed to parse '{path}': {ex.Message}");
                return null;
            }
        }
    }
}
