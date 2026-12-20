using System;
using System.IO;
using UnityEngine;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Triggers;

namespace HappyShoot.View.Config
{
    /// <summary>
    /// Presentation storage repository responsible for loading, saving, and applying real-time tuned skill configurations.
    /// Persists configurations in JSON format to Application.persistentDataPath/skill_configs.json.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class SkillConfigRepository
    {
        private static SkillConfigRepository _instance;
        public static SkillConfigRepository Instance => _instance ?? (_instance = new SkillConfigRepository());

        private SkillConfigData _cachedConfig;
        private const string PrefsKey = "HappyShoot_SkillConfigsJson";

        public bool HasSavedConfigFile()
        {
            try
            {
                string resPath = GetResourcesConfigFilePath();
                if (File.Exists(resPath)) return true;

                string projectPath = GetConfigFilePath();
                if (File.Exists(projectPath)) return true;

                var textAsset = Resources.Load<TextAsset>("Config/skill_configs");
                if (textAsset != null && !string.IsNullOrEmpty(textAsset.text)) return true;

                string persistentPath = GetPersistentConfigFilePath();
                if (File.Exists(persistentPath)) return true;

                return PlayerPrefs.HasKey(PrefsKey);
            }
            catch
            {
                return PlayerPrefs.HasKey(PrefsKey);
            }
        }

        public SkillConfigData GetConfig()
        {
            if (_cachedConfig == null)
            {
                _cachedConfig = Load();
            }
            return _cachedConfig;
        }

        public SkillConfigData Load()
        {
            try
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                // 1. Editor / Development: Direct project filesystem files first for live tuning
                string resPath = GetResourcesConfigFilePath();
                if (File.Exists(resPath))
                {
                    string json = File.ReadAllText(resPath);
                    var loaded = JsonUtility.FromJson<SkillConfigData>(json);
                    if (loaded != null) return loaded;
                }

                string projectPath = GetConfigFilePath();
                if (File.Exists(projectPath))
                {
                    string json = File.ReadAllText(projectPath);
                    var loaded = JsonUtility.FromJson<SkillConfigData>(json);
                    if (loaded != null) return loaded;
                }

                // 2. Development persistent override
                string devPersistentPath = GetPersistentConfigFilePath();
                if (File.Exists(devPersistentPath))
                {
                    string json = File.ReadAllText(devPersistentPath);
                    var loaded = JsonUtility.FromJson<SkillConfigData>(json);
                    if (loaded != null) return loaded;
                }

                // 3. Bundled Resources fallback
                var devTextAsset = TryLoadResourcesConfig();
                if (devTextAsset != null) return devTextAsset;

                // 4. PlayerPrefs fallback
                if (PlayerPrefs.HasKey(PrefsKey))
                {
                    string json = PlayerPrefs.GetString(PrefsKey);
                    var loaded = JsonUtility.FromJson<SkillConfigData>(json);
                    if (loaded != null) return loaded;
                }
#else
                // Release builds: Always prioritize bundled authoritative config over local overrides
                var bundled = TryLoadResourcesConfig();
                if (bundled != null) return bundled;

                string persistentPath = GetPersistentConfigFilePath();
                if (File.Exists(persistentPath))
                {
                    string json = File.ReadAllText(persistentPath);
                    var loaded = JsonUtility.FromJson<SkillConfigData>(json);
                    if (loaded != null) return loaded;
                }

                if (PlayerPrefs.HasKey(PrefsKey))
                {
                    string json = PlayerPrefs.GetString(PrefsKey);
                    var loaded = JsonUtility.FromJson<SkillConfigData>(json);
                    if (loaded != null) return loaded;
                }
#endif
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SkillConfigRepository] Failed to load config: {ex.Message}. Using defaults.");
            }

            return new SkillConfigData();
        }

        private static SkillConfigData TryLoadResourcesConfig()
        {
            try
            {
                var textAsset = Resources.Load<TextAsset>("Config/skill_configs");
                if (textAsset != null && !string.IsNullOrEmpty(textAsset.text))
                {
                    return JsonUtility.FromJson<SkillConfigData>(textAsset.text);
                }
            }
            catch
            {
                // Fallback if Resources.Load is unavailable in non-Unity test runners
            }
            return null;
        }

        public bool Save(SkillConfigData data)
        {
            if (data == null) return false;
            _cachedConfig = data;

            try
            {
                string json = JsonUtility.ToJson(data, true);

                // 1. Save directly to project Assets/Resources/Config & Assets/Config folder for Git synchronization
                string resPath = GetResourcesConfigFilePath();
                bool resSaved = SaveToPath(resPath, json);

                string projectPath = GetConfigFilePath();
                if (!string.Equals(resPath, projectPath, StringComparison.OrdinalIgnoreCase))
                {
                    SaveToPath(projectPath, json);
                }

                // 2. Also save to persistentDataPath and PlayerPrefs as backup
                string persistentPath = GetPersistentConfigFilePath();
                if (!string.Equals(projectPath, persistentPath, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(resPath, persistentPath, StringComparison.OrdinalIgnoreCase))
                {
                    SaveToPath(persistentPath, json);
                }

                PlayerPrefs.SetString(PrefsKey, json);
                PlayerPrefs.Save();

#if UNITY_EDITOR
                try
                {
                    UnityEditor.AssetDatabase.Refresh();
                }
                catch { }
#endif

                if (resSaved)
                {
                    Debug.Log($"[SkillConfigRepository] Saved skill configs successfully to: {resPath}");
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SkillConfigRepository] Error saving configs: {ex.Message}");
                return false;
            }
        }

        private bool SaveToPath(string filePath, string json)
        {
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(filePath, json);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SkillConfigRepository] Unable to write to {filePath}: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Restores configs from saved file if present, otherwise returns pre-defined defaults.
        /// </summary>
        public SkillConfigData ReloadFromFileOrDefaults()
        {
            _cachedConfig = Load();
            return _cachedConfig;
        }

        public SkillConfigData ResetToDefaults()
        {
            var fresh = new SkillConfigData();
            Save(fresh);
            return fresh;
        }

        /// <summary>
        /// Injects loaded level-specific tuned parameters (L1~L5) into the active skill instance.
        /// </summary>
        public void ApplyConfigToSkillLevel(ISkill iskill, int level)
        {
            if (iskill is not CompositeSkill skill) return;
            var config = GetConfig();
            if (config?.LevelTunings == null) return;

            SkillLevelCustomData match = null;
            for (int i = 0; i < config.LevelTunings.Count; i++)
            {
                var t = config.LevelTunings[i];
                if (t != null && t.SkillId == skill.Id && t.Level == level)
                {
                    match = t;
                    break;
                }
            }

            if (match == null) return;

            var cdTrigger = skill.Trigger as CooldownTrigger;
            if (match.Cooldown >= 0f && cdTrigger != null)
            {
                cdTrigger.Cooldown = match.Cooldown;
            }

            switch (skill.Id)
            {
                case "slash":
                    if (skill.Effect is GreatswordSlashEffect slash)
                    {
                        if (match.Damage >= 0f) slash.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) slash.Radius = match.Radius;
                        if (match.ExtraParam1 >= 0f) slash.ArcAngleDegrees = match.ExtraParam1;
                    }
                    break;

                case "ground_stomp":
                    if (skill.Effect is GroundStompEffect stomp)
                    {
                        if (match.Damage >= 0f) stomp.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) stomp.StepRadius = match.Radius;
                        if (match.ExtraParam1 >= 0f) stomp.Length = match.ExtraParam1;
                        if (match.Count >= 1) stomp.LineCount = match.Count;
                    }
                    break;

                case "whirlwind":
                    if (skill.Effect is WhirlwindEffect ww)
                    {
                        if (match.Damage >= 0f) ww.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) ww.Radius = match.Radius;
                    }
                    break;

                case "bow":
                    if (skill.Effect is PiercingArrowEffect bow)
                    {
                        if (match.Damage >= 0f) bow.BaseDamage = match.Damage;
                        if (match.Speed >= 0f) bow.Speed = match.Speed;
                        if (match.Count >= 0) bow.ArrowCount = match.Count;
                        if (match.ExtraParam1 >= 0f) bow.SpreadAngleDeg = match.ExtraParam1;
                    }
                    break;

                case "glaive":
                    if (skill.Effect is WindGlaiveEffect glaive)
                    {
                        if (match.Damage >= 0f) glaive.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) glaive.MaxDistance = match.Radius;
                        if (match.Speed >= 0f) glaive.Speed = match.Speed;
                        if (match.Count >= 0) glaive.GlaiveCount = match.Count;
                    }
                    break;

                case "arrow_rain":
                    if (skill.Effect is ArrowRainEffect ar)
                    {
                        if (match.Damage >= 0f) ar.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) ar.Radius = match.Radius;
                        if (match.Duration >= 0f) ar.Duration = match.Duration;
                        if (match.Count >= 0) ar.ArrowCount = match.Count;
                    }
                    break;

                case "fireball":
                    if (skill.Effect is FireballEffect fb)
                    {
                        if (match.Damage >= 0f) fb.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) fb.Radius = match.Radius;
                        if (match.Speed >= 0f) fb.Speed = match.Speed;
                        if (match.Count >= 0) fb.FireballCount = match.Count;
                    }
                    break;

                case "frost_nova":
                    if (skill.Effect is FrostNovaEffect fn)
                    {
                        if (match.Damage >= 0f) fn.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) fn.Radius = match.Radius;
                        if (match.Duration >= 0f) fn.ChillDuration = match.Duration;
                    }
                    break;

                case "blizzard":
                    if (skill.Effect is BlizzardEffect bz)
                    {
                        if (match.Damage >= 0f) bz.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) bz.Radius = match.Radius;
                        if (match.Duration >= 0f) bz.Duration = match.Duration;
                        if (match.ExtraParam1 >= 0f) bz.TickInterval = match.ExtraParam1;
                        if (match.ExtraParam2 >= 0f) bz.SlowFactor = match.ExtraParam2;
                    }
                    break;

                case "chain_lightning":
                    if (skill.Effect is ChainLightningEffect cl)
                    {
                        if (match.Damage >= 0f) cl.BaseDamage = match.Damage;
                        if (match.Count >= 0) cl.ChainCount = match.Count;
                        if (match.Radius >= 0f) cl.JumpRadius = match.Radius;
                    }
                    break;

                case "orbital":
                    if (skill.Effect is OrbitingBladesEffect orb)
                    {
                        if (match.Damage >= 0f) orb.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) orb.OrbitRadius = match.Radius;
                        if (match.Speed >= 0f) orb.RotationSpeed = match.Speed;
                        if (match.Count >= 0) orb.BladeCount = match.Count;
                    }
                    break;

                case "blood_eater":
                    if (skill.Effect is BloodEaterEffect be)
                    {
                        if (match.Damage >= 0f) be.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) be.Radius = match.Radius;
                        if (match.ExtraParam1 >= 0f) be.HealAmount = match.ExtraParam1;
                    }
                    break;

                case "storm_bow":
                    if (skill.Effect is StormArrowEffect sb)
                    {
                        if (match.Damage >= 0f) sb.ArrowDamage = match.Damage;
                        if (match.ExtraParam1 >= 0f) sb.ExplosionDamage = match.ExtraParam1;
                        if (match.Radius >= 0f) sb.ExplosionRadius = match.Radius;
                        if (match.Speed >= 0f) sb.Speed = match.Speed;
                        if (match.Count >= 0) sb.BaseArrowCount = match.Count;
                    }
                    break;

                case "meteor_strike":
                    if (skill.Effect is MeteorStrikeEffect ms)
                    {
                        if (match.Damage >= 0f) ms.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) ms.ExplosionRadius = match.Radius;
                        if (match.Count >= 0) ms.FireballCount = match.Count;
                        if (match.ExtraParam1 >= 0f) ms.PierceCount = (int)match.ExtraParam1;
                        if (match.Speed >= 0f) ms.Speed = match.Speed;
                    }
                    break;
            }
        }
        private string GetResourcesConfigFilePath()
        {
            try
            {
                if (Application.isEditor && !string.IsNullOrEmpty(Application.dataPath))
                {
                    return Path.Combine(Application.dataPath, "Resources", "Config", "skill_configs.json");
                }
            }
            catch { }

            string currentDir = Directory.GetCurrentDirectory();
            string candidate = Path.Combine(currentDir, "Assets", "Resources", "Config", "skill_configs.json");
            if (File.Exists(candidate) || Directory.Exists(Path.Combine(currentDir, "Assets")))
            {
                return candidate;
            }

            return Path.Combine(currentDir, "Resources", "Config", "skill_configs.json");
        }

        private string GetConfigFilePath()
        {
            try
            {
                if (Application.isEditor && !string.IsNullOrEmpty(Application.dataPath))
                {
                    return Path.Combine(Application.dataPath, "Config", "skill_configs.json");
                }
            }
            catch { }

            string currentDir = Directory.GetCurrentDirectory();
            string candidate = Path.Combine(currentDir, "Assets", "Config", "skill_configs.json");
            if (File.Exists(candidate) || Directory.Exists(Path.Combine(currentDir, "Assets")))
            {
                return candidate;
            }

            return Path.Combine(currentDir, "Config", "skill_configs.json");
        }

        private string GetPersistentConfigFilePath()
        {
            try
            {
                if (!string.IsNullOrEmpty(Application.persistentDataPath))
                {
                    return Path.Combine(Application.persistentDataPath, "skill_configs.json");
                }
            }
            catch
            {
                // Ignore in headless test runner
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "skill_configs.json");
        }
    }
}
