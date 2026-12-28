using System;
using UnityEngine;
using HappyShoot.Domain.Entities;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Configures monster and boss tuning slider rows for SkillTuningRowConfigurator.
    /// Supports both legacy Act 1 typed configs (indices 0..10) and data-driven Overrides for all 29 MonsterType species.
    /// </summary>
    public static class SkillTuningMonsterRowConfigurator
    {
        public static void ConfigureMonsterRows(
            int monsterIdx,
            Transform container,
            MonsterTuningConfigData mConfig,
            Action<GameObject> onRowCreated)
        {
            if (container == null || mConfig == null) return;
            float yOffset = 0f;

            void AddRow(string title, float curVal, float min, float max, float step, Action<float> onChanged, bool isInt = false)
            {
                var row = SkillTuningSliderFactory.CreateSliderRow(container, title, curVal, min, max, step, onChanged, ref yOffset, isInt);
                onRowCreated?.Invoke(row);
            }

            switch (monsterIdx)
            {
                case 0: AddCommonMonsterRows("슬라임", mConfig.Slime, AddRow); break;
                case 1: AddCommonMonsterRows("박쥐", mConfig.Bat, AddRow); break;
                case 2:
                    AddCommonMonsterRows("해골 궁수", mConfig.Skeleton, AddRow);
                    AddRow("뼈다귀 투사체 속도 (Speed)", mConfig.Skeleton.ProjectileSpeed, 1.0f, 10.0f, 0.25f, v => mConfig.Skeleton.ProjectileSpeed = v);
                    AddRow("뼈다귀 투사체 대미지 (Damage)", mConfig.Skeleton.ProjectileDamage, 2.0f, 60.0f, 1f, v => mConfig.Skeleton.ProjectileDamage = v);
                    break;
                case 3: AddCommonMonsterRows("골렘", mConfig.Golem, AddRow); break;
                case 4: AddCommonMonsterRows("화염 임프", mConfig.FireImp, AddRow); break;
                case 5: AddCommonMonsterRows("독 거미", mConfig.ToxicSpider, AddRow); break;
                case 6:
                    AddCommonMonsterRows("흑기사", mConfig.DarkKnight, AddRow);
                    AddRow("암흑 검기 속도 (Speed)", mConfig.DarkKnight.ProjectileSpeed, 1.0f, 10.0f, 0.25f, v => mConfig.DarkKnight.ProjectileSpeed = v);
                    AddRow("암흑 검기 피해량 (Damage)", mConfig.DarkKnight.ProjectileDamage, 5.0f, 100.0f, 1f, v => mConfig.DarkKnight.ProjectileDamage = v);
                    break;
                case 7:
                    AddBossRows("고블린 킹 (보스 1)", mConfig.Boss, AddRow, 20000f);
                    break;
                case 8:
                    AddBossRows("드래곤 핀드 (보스 2)", mConfig.Boss2, AddRow, 50000f);
                    break;
                case 9:
                    AddBossRows("아크리치 (보스 3)", mConfig.Boss3, AddRow, 200000f);
                    break;
                case 10:
                    if (mConfig.VoidCore != null)
                    {
                        AddRow("차원의 핵 최대 체력 (HP)", mConfig.VoidCore.MaxHealth, 100f, 20000f, 50f, v => mConfig.VoidCore.MaxHealth = v, false);
                        AddRow("차원의 핵 접촉 피해 (Damage)", mConfig.VoidCore.ContactDamage, 1f, 150f, 1f, v => mConfig.VoidCore.ContactDamage = v, false);
                        AddRow("차원의 핵 처치 경험치 (Exp)", mConfig.VoidCore.ExpValue, 1f, 500f, 5f, v => mConfig.VoidCore.ExpValue = (int)v, true);
                        AddRow("차원의 핵 처치 골드 (Gold)", mConfig.VoidCore.GoldValue, 1f, 2000f, 10f, v => mConfig.VoidCore.GoldValue = (int)v, true);
                        AddRow("차원의 핵 크기 배율 (Visual Scale)", mConfig.VoidCore.VisualScale, 0.5f, 3.0f, 0.05f, v => mConfig.VoidCore.VisualScale = v, false);
                    }
                    break;
            }
        }

        /// <summary>
        /// Configures live tuning sliders for ANY Act 1 P3 / Act 2 / Act 3 / Act 4 monster or boss via MonsterTuningConfigData.Overrides.
        /// </summary>
        public static void ConfigureOverrideMonsterRows(
            MonsterType type,
            string displayLabel,
            Transform container,
            MonsterTuningConfigData mConfig,
            Action<GameObject> onRowCreated)
        {
            if (container == null || mConfig == null) return;
            float yOffset = 0f;

            void AddRow(string title, float curVal, float min, float max, float step, Action<float> onChanged, bool isInt = false)
            {
                var row = SkillTuningSliderFactory.CreateSliderRow(container, title, curVal, min, max, step, onChanged, ref yOffset, isInt);
                onRowCreated?.Invoke(row);
            }

            ref readonly MonsterArchetypeSpec spec = ref MonsterArchetypeCatalog.Get(type);
            var ov = mConfig.GetOrCreateOverride(type);
            string prefix = string.IsNullOrEmpty(displayLabel) ? spec.DefaultName : displayLabel;

            float maxHpCap = spec.IsBoss ? 300000f : 15000f;
            float hpStep = spec.IsBoss ? 500f : 25f;
            float minDmg = spec.IsSuicideBomber ? 0f : 1f;
            float maxDmg = spec.IsBoss ? 300f : 200f;
            float maxExp = spec.IsBoss ? 6000f : 300f;
            float maxGold = spec.IsBoss ? 25000f : 500f;

            AddRow($"{prefix} 최대 체력 (HP)", ov.MaxHealth, 20f, maxHpCap, hpStep, v => ov.MaxHealth = v, false);
            AddRow($"{prefix} 이동 속도 (Speed)", ov.MoveSpeed, 0.4f, 10.0f, 0.1f, v => ov.MoveSpeed = v, false);
            AddRow($"{prefix} 접촉 공격력 (Damage)", ov.ContactDamage, minDmg, maxDmg, 1f, v => ov.ContactDamage = v, false);
            AddRow($"{prefix} 처치 경험치 (Exp)", ov.ExpValue, 1f, maxExp, spec.IsBoss ? 25f : 1f, v => ov.ExpValue = (int)v, true);
            AddRow($"{prefix} 처치 골드 (Gold)", ov.GoldValue, 1f, maxGold, spec.IsBoss ? 50f : 1f, v => ov.GoldValue = (int)v, true);
            AddRow($"{prefix} 크기 배율 (Visual Scale)", ov.VisualScale, 0.3f, 3.5f, 0.05f, v => ov.VisualScale = v, false);

            if (spec.IsRanged)
            {
                float curSpd = ov.ProjectileSpeed > 0f ? ov.ProjectileSpeed : (spec.RangedProfile.ProjectileSpeed > 0f ? spec.RangedProfile.ProjectileSpeed : 3.2f);
                float curDmg = ov.ProjectileDamage > 0f ? ov.ProjectileDamage : Math.Max(10f, ov.ContactDamage);
                AddRow($"{prefix} 투사체 속도 (Proj Speed)", curSpd, 1.0f, 12.0f, 0.25f, v => ov.ProjectileSpeed = v, false);
                AddRow($"{prefix} 투사체 피해량 (Proj Damage)", curDmg, 5.0f, 200.0f, 1f, v => ov.ProjectileDamage = v, false);
            }
        }

        private static void AddBossRows(
            string prefix,
            BossStatConfig boss,
            Action<string, float, float, float, float, Action<float>, bool> addRow,
            float maxHpLimit = 50000f)
        {
            if (boss == null) return;
            addRow($"{prefix} 최대 체력 (HP)", boss.MaxHealth, 50f, maxHpLimit, 50f, v => boss.MaxHealth = v, false);
            addRow($"{prefix} 이동 속도 (Speed)", boss.MoveSpeed, 0.5f, 10.0f, 0.1f, v => boss.MoveSpeed = v, false);
            addRow($"{prefix} 접촉 공격력 (Damage)", boss.ContactDamage, 1f, 300f, 1f, v => boss.ContactDamage = v, false);
            addRow($"{prefix} 처치 경험치 (Exp)", boss.ExpValue, 1f, 3000f, 5f, v => boss.ExpValue = (int)v, true);
            addRow($"{prefix} 처치 골드 (Gold)", boss.GoldValue, 1f, 15000f, 10f, v => boss.GoldValue = (int)v, true);
            addRow($"{prefix} 크기 배율 (Visual Scale)", boss.VisualScale, 0.2f, 3.5f, 0.05f, v => boss.VisualScale = v, false);
            addRow($"{prefix} 광선 주기 (Laser Interval)", boss.LaserInterval, 2.0f, 20.0f, 0.5f, v => boss.LaserInterval = v, false);
            addRow($"{prefix} 광선 초당 피해 (Laser DPS)", boss.LaserDamage, 5.0f, 250.0f, 5f, v => boss.LaserDamage = v, false);
            addRow($"{prefix} 장판 주기 (Hazard Interval)", boss.HazardInterval, 2.0f, 20.0f, 0.5f, v => boss.HazardInterval = v, false);
            addRow($"{prefix} 장판 초당 피해 (Hazard DPS)", boss.HazardDamage, 5.0f, 200.0f, 1f, v => boss.HazardDamage = v, false);
            addRow($"{prefix} 장판 반경 (Hazard Radius)", boss.HazardRadius, 1.5f, 8.0f, 0.1f, v => boss.HazardRadius = v, false);
        }

        private static void AddCommonMonsterRows(
            string prefix,
            MonsterStatConfig stat,
            Action<string, float, float, float, float, Action<float>, bool> addRow)
        {
            if (stat == null) return;
            addRow($"{prefix} 최대 체력 (HP)", stat.MaxHealth, 5f, 2000f, 5f, v => stat.MaxHealth = v, false);
            addRow($"{prefix} 이동 속도 (Speed)", stat.MoveSpeed, 0.5f, 10.0f, 0.1f, v => stat.MoveSpeed = v, false);
            addRow($"{prefix} 접촉 공격력 (Damage)", stat.ContactDamage, 1f, 150f, 1f, v => stat.ContactDamage = v, false);
            addRow($"{prefix} 처치 경험치 (Exp)", stat.ExpValue, 1f, 100f, 1f, v => stat.ExpValue = (int)v, true);
            addRow($"{prefix} 처치 골드 (Gold)", stat.GoldValue, 1f, 200f, 1f, v => stat.GoldValue = (int)v, true);
            addRow($"{prefix} 크기 배율 (Visual Scale)", stat.VisualScale, 0.2f, 3.0f, 0.05f, v => stat.VisualScale = v, false);
        }
    }
}
