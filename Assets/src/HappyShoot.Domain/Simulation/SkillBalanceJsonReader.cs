using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Triggers;

namespace HappyShoot.Domain.Simulation
{
    /// <summary>
    /// Zero-dependency Pure C# JSON reader for Assets/Resources/Config/skill_configs.json.
    /// Mirrors Unity JsonUtility.FromJson&lt;SkillConfigData&gt; field semantics so headless simulations
    /// and live runtime gameplay always evaluate the exact same SSOT balance data.
    /// </summary>
    public static class SkillBalanceJsonReader
    {
        public static string TryResolveResourcesConfigPath(string startDir = null)
        {
            string[] roots = string.IsNullOrEmpty(startDir)
                ? new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory }
                : new[] { startDir, Directory.GetCurrentDirectory(), AppContext.BaseDirectory };

            for (int r = 0; r < roots.Length; r++)
            {
                string dir = roots[r];
                for (int depth = 0; depth <= 8 && !string.IsNullOrEmpty(dir); depth++)
                {
                    string candidate = Path.Combine(dir, "Assets", "Resources", "Config", "skill_configs.json");
                    if (File.Exists(candidate)) return candidate;
                    dir = Directory.GetParent(dir)?.FullName;
                }
            }
            return null;
        }

        public static SkillConfigData LoadFromResourcesOrDefault(string startDir = null)
        {
            string path = TryResolveResourcesConfigPath(startDir);
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                return Parse(File.ReadAllText(path, Encoding.UTF8));
            }
            return new SkillConfigData();
        }

        public static SkillConfigData Parse(string json)
        {
            var result = new SkillConfigData();
            if (string.IsNullOrWhiteSpace(json)) return result;

            int index = 0;
            object root = ParseValue(json, ref index);
            if (root is Dictionary<string, object> dict)
            {
                PopulateObject(result, dict);
            }
            return result;
        }

        public static void ApplyLevelTuning(ISkill iskill, int level, SkillConfigData config)
        {
            if (iskill is not CompositeSkill skill || config?.LevelTunings == null) return;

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

            if (match.Cooldown >= 0f && skill.Trigger is CooldownTrigger cd) cd.Cooldown = match.Cooldown;

            switch (skill.Id)
            {
                case SkillIds.Slash:
                    if (skill.Effect is GreatswordSlashEffect slash)
                    {
                        if (match.Damage >= 0f) slash.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) slash.Radius = match.Radius;
                        if (match.ExtraParam1 >= 0f) slash.ArcAngleDegrees = match.ExtraParam1;
                    }
                    break;
                case SkillIds.GroundStomp:
                    if (skill.Effect is GroundStompEffect stomp)
                    {
                        if (match.Damage >= 0f) stomp.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) stomp.StepRadius = match.Radius;
                        if (match.ExtraParam1 >= 0f) stomp.Length = match.ExtraParam1;
                        if (match.Count >= 1) stomp.LineCount = match.Count;
                    }
                    break;
                case SkillIds.Whirlwind:
                    if (skill.Effect is WhirlwindEffect ww)
                    {
                        if (match.Damage >= 0f) ww.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) ww.Radius = match.Radius;
                    }
                    break;
                case SkillIds.Bow:
                    if (skill.Effect is PiercingArrowEffect bow)
                    {
                        if (match.Damage >= 0f) bow.BaseDamage = match.Damage;
                        if (match.Speed >= 0f) bow.Speed = match.Speed;
                        if (match.Count >= 0) bow.ArrowCount = match.Count;
                        if (match.ExtraParam1 >= 0f) bow.SpreadAngleDeg = match.ExtraParam1;
                    }
                    break;
                case SkillIds.Glaive:
                    if (skill.Effect is WindGlaiveEffect glaive)
                    {
                        if (match.Damage >= 0f) glaive.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) glaive.MaxDistance = match.Radius;
                        if (match.Speed >= 0f) glaive.Speed = match.Speed;
                        if (match.Count >= 0) glaive.GlaiveCount = match.Count;
                    }
                    break;
                case SkillIds.ArrowRain:
                    if (skill.Effect is ArrowRainEffect ar)
                    {
                        if (match.Damage >= 0f) ar.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) ar.Radius = match.Radius;
                        if (match.Duration >= 0f) ar.Duration = match.Duration;
                        if (match.Count >= 0) ar.ArrowCount = match.Count;
                    }
                    break;
                case SkillIds.Fireball:
                    if (skill.Effect is FireballEffect fb)
                    {
                        if (match.Damage >= 0f) fb.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) fb.Radius = match.Radius;
                        if (match.Speed >= 0f) fb.Speed = match.Speed;
                        if (match.Count >= 0) fb.FireballCount = match.Count;
                    }
                    break;
                case SkillIds.FrostNova:
                    if (skill.Effect is FrostNovaEffect fn)
                    {
                        if (match.Damage >= 0f) fn.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) fn.Radius = match.Radius;
                        if (match.Duration >= 0f) fn.ChillDuration = match.Duration;
                    }
                    break;
                case SkillIds.Blizzard:
                    if (skill.Effect is BlizzardEffect bz)
                    {
                        if (match.Damage >= 0f) bz.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) bz.Radius = match.Radius;
                        if (match.Duration >= 0f) bz.Duration = match.Duration;
                        if (match.ExtraParam1 >= 0f) bz.TickInterval = match.ExtraParam1;
                        if (match.ExtraParam2 >= 0f) bz.SlowFactor = match.ExtraParam2;
                    }
                    break;
                case SkillIds.ChainLightning:
                    if (skill.Effect is ChainLightningEffect cl)
                    {
                        if (match.Damage >= 0f) cl.BaseDamage = match.Damage;
                        if (match.Count >= 0) cl.ChainCount = match.Count;
                        if (match.Radius >= 0f) cl.JumpRadius = match.Radius;
                    }
                    break;
                case SkillIds.Orbital:
                    if (skill.Effect is OrbitingBladesEffect orb)
                    {
                        if (match.Damage >= 0f) orb.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) orb.OrbitRadius = match.Radius;
                        if (match.Speed >= 0f) orb.RotationSpeed = match.Speed;
                        if (match.Count >= 0) orb.BladeCount = match.Count;
                    }
                    break;
                case SkillIds.BloodEater:
                    if (skill.Effect is BloodEaterEffect be)
                    {
                        if (match.Damage >= 0f) be.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) be.Radius = match.Radius;
                        if (match.ExtraParam1 >= 0f) be.HealAmount = match.ExtraParam1;
                    }
                    break;
                case SkillIds.StormBow:
                    if (skill.Effect is StormArrowEffect sb)
                    {
                        if (match.Damage >= 0f) sb.ArrowDamage = match.Damage;
                        if (match.ExtraParam1 >= 0f) sb.ExplosionDamage = match.ExtraParam1;
                        if (match.Radius >= 0f) sb.ExplosionRadius = match.Radius;
                        if (match.Speed >= 0f) sb.Speed = match.Speed;
                        if (match.Count >= 0) sb.BaseArrowCount = match.Count;
                    }
                    break;
                case SkillIds.MeteorStrike:
                    if (skill.Effect is MeteorStrikeEffect ms)
                    {
                        if (match.Damage >= 0f) ms.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) ms.ExplosionRadius = match.Radius;
                        if (match.Count >= 0) ms.FireballCount = match.Count;
                        if (match.ExtraParam1 >= 0f) ms.PierceCount = (int)match.ExtraParam1;
                        if (match.Speed >= 0f) ms.Speed = match.Speed;
                    }
                    break;
                case SkillIds.TempestWhirlwind:
                    if (skill.Effect is TempestWhirlwindEffect tw)
                    {
                        if (match.Damage >= 0f) tw.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) tw.Radius = match.Radius;
                        if (match.Count >= 0) tw.SlashWaveCount = match.Count;
                    }
                    break;
                case SkillIds.Earthshaker:
                    if (skill.Effect is EarthshakerEffect es)
                    {
                        if (match.Damage >= 0f) es.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) es.Radius = match.Radius;
                        if (match.Count >= 0) es.FissureCount = match.Count;
                    }
                    break;
                case SkillIds.PhantomGlaive:
                    if (skill.Effect is PhantomGlaiveEffect pg)
                    {
                        if (match.Damage >= 0f) pg.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) pg.MaxDistance = match.Radius;
                        if (match.Speed >= 0f) pg.Speed = match.Speed;
                        if (match.Count >= 0) pg.PhantomCount = match.Count;
                        if (match.ExtraParam1 > 0f) pg.BladeScale = match.ExtraParam1;
                    }
                    break;
                case SkillIds.StellarRain:
                    if (skill.Effect is StellarRainEffect sr)
                    {
                        if (match.Damage >= 0f) sr.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) sr.Radius = match.Radius;
                        if (match.Count >= 0) sr.ArrowCount = match.Count;
                        if (match.Duration >= 0f) sr.Duration = match.Duration;
                    }
                    break;
                case SkillIds.GigastormLightning:
                    if (skill.Effect is GigastormLightningEffect gl)
                    {
                        if (match.Damage >= 0f) gl.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) gl.ChainRange = match.Radius;
                        if (match.Count >= 0) gl.ChainCount = match.Count;
                    }
                    break;
                case SkillIds.BlizzardNova:
                    if (skill.Effect is BlizzardNovaEffect bn)
                    {
                        if (match.Damage >= 0f) bn.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) bn.Radius = match.Radius;
                        if (match.Count >= 0) bn.ShardCount = match.Count;
                    }
                    break;
                case SkillIds.GlacialCataclysm:
                    if (skill.Effect is GlacialCataclysmEffect gc)
                    {
                        if (match.Damage >= 0f) gc.BaseDamage = match.Damage;
                        if (match.Radius >= 0f) gc.Radius = match.Radius;
                        if (match.Duration >= 0f) gc.Duration = match.Duration;
                        if (match.ExtraParam1 >= 0f) gc.TickInterval = match.ExtraParam1;
                    }
                    break;
            }
        }

        private static void PopulateObject(object target, Dictionary<string, object> dict)
        {
            if (target == null || dict == null) return;
            var fields = target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance);
            for (int i = 0; i < fields.Length; i++)
            {
                var f = fields[i];
                if (!dict.TryGetValue(f.Name, out object raw) || raw == null) continue;
                AssignField(target, f, raw);
            }
        }

        private static void AssignField(object target, FieldInfo field, object raw)
        {
            Type ft = field.FieldType;
            if (ft == typeof(float)) { field.SetValue(target, Convert.ToSingle(raw, CultureInfo.InvariantCulture)); return; }
            if (ft == typeof(int)) { field.SetValue(target, Convert.ToInt32(raw, CultureInfo.InvariantCulture)); return; }
            if (ft == typeof(bool)) { field.SetValue(target, Convert.ToBoolean(raw, CultureInfo.InvariantCulture)); return; }
            if (ft == typeof(string)) { field.SetValue(target, Convert.ToString(raw, CultureInfo.InvariantCulture)); return; }
            if (ft.IsEnum)
            {
                if (raw is string s && Enum.TryParse(ft, s, ignoreCase: true, out object parsed)) field.SetValue(target, parsed);
                else field.SetValue(target, Enum.ToObject(ft, Convert.ToInt32(raw, CultureInfo.InvariantCulture)));
                return;
            }
            if (ft.IsGenericType && ft.GetGenericTypeDefinition() == typeof(List<>) && raw is List<object> rawList)
            {
                Type elemType = ft.GetGenericArguments()[0];
                var list = (IList)Activator.CreateInstance(ft);
                for (int i = 0; i < rawList.Count; i++)
                {
                    if (rawList[i] is Dictionary<string, object> itemDict)
                    {
                        object elem = Activator.CreateInstance(elemType);
                        PopulateObject(elem, itemDict);
                        list.Add(elem);
                    }
                }
                field.SetValue(target, list);
                return;
            }
            if (raw is Dictionary<string, object> nestedDict && !ft.IsPrimitive)
            {
                object current = field.GetValue(target) ?? Activator.CreateInstance(ft);
                PopulateObject(current, nestedDict);
                field.SetValue(target, current);
            }
        }

        private static object ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i);
            if (c == '[') return ParseArray(s, ref i);
            if (c == '"') return ParseString(s, ref i);
            if (c == 't' && i + 4 <= s.Length && s.Substring(i, 4) == "true") { i += 4; return true; }
            if (c == 'f' && i + 5 <= s.Length && s.Substring(i, 5) == "false") { i += 5; return false; }
            if (c == 'n' && i + 4 <= s.Length && s.Substring(i, 4) == "null") { i += 4; return null; }
            return ParseNumber(s, ref i);
        }

        private static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var dict = new Dictionary<string, object>(StringComparer.Ordinal);
            i++; // '{'
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return dict; }
            while (i < s.Length)
            {
                SkipWs(s, ref i);
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ':') i++;
                dict[key] = ParseValue(s, ref i);
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == '}') { i++; break; }
                break;
            }
            return dict;
        }

        private static List<object> ParseArray(string s, ref int i)
        {
            var list = new List<object>();
            i++; // '['
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return list; }
            while (i < s.Length)
            {
                list.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == ']') { i++; break; }
                break;
            }
            return list;
        }

        private static string ParseString(string s, ref int i)
        {
            if (i >= s.Length || s[i] != '"') return string.Empty;
            i++;
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') break;
                if (c == '\\' && i < s.Length)
                {
                    char esc = s[i++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u' when i + 4 <= s.Length:
                            sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16));
                            i += 4;
                            break;
                        default: sb.Append(esc); break;
                    }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static double ParseNumber(string s, ref int i)
        {
            int start = i;
            if (i < s.Length && s[i] == '-') i++;
            while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' || s[i] == 'e' || s[i] == 'E' || s[i] == '+' || s[i] == '-'))
            {
                if ((s[i] == '+' || s[i] == '-') && i > start && s[i - 1] != 'e' && s[i - 1] != 'E') break;
                i++;
            }
            string slice = s.Substring(start, i - start);
            return double.TryParse(slice, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : 0.0;
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }
    }
}
