using System;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Skills;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Phase 7 Stage F interactive "🎭 모션 놀이터 (Motion Lab)" sandbox configurator (Zero-Blur).
    /// Mounted under ⚙️ 시스템 -> 🎭 모션 놀이터 inside SkillTuningUiView without exceeding 500 lines.
    /// Provides 3-hero switcher, 8-direction turntable, slow-mo playback (0.1x~1.0x), one-click
    /// showcase triggers, evolution tier instant previews, and live sliders/toggles persisted to JSON.
    /// </summary>
    public static class SkillTuningMotionLabConfigurator
    {
        private static int _expressionToggleIdx;
        private static int _infusionToggleIdx;
        private static bool _isQuickSlowMoPreviewActive;
        private static float _savedPlaybackScale = 1.0f;

        /// <summary>
        /// Restores temporary Motion Lab preview states (quick slow-motion, turntable lock,
        /// evolution tier & low-HP expression overrides) so closing/leaving Motion Lab never leaks into gameplay or JSON saves.
        /// </summary>
        public static void ResetPreviewState(PlayerView playerView, CharacterMotionConfigData motion = null)
        {
            if (_isQuickSlowMoPreviewActive)
            {
                _isQuickSlowMoPreviewActive = false;
                if (motion != null) motion.MotionPlaybackScale = _savedPlaybackScale;
                CharacterMotionRuntime.ActiveConfig.MotionPlaybackScale = _savedPlaybackScale;
            }
            playerView?.ClearMotionLabOverrides();
        }

        public static void ApplyQuickSlowMoPreview(CharacterMotionConfigData motion, float scale)
        {
            if (motion == null) return;
            if (!_isQuickSlowMoPreviewActive)
            {
                _savedPlaybackScale = motion.MotionPlaybackScale;
                _isQuickSlowMoPreviewActive = true;
            }
            motion.MotionPlaybackScale = scale;
            CharacterMotionRuntime.ActiveConfig = motion;
            if (Mathf.Approximately(scale, _savedPlaybackScale))
            {
                _isQuickSlowMoPreviewActive = false;
            }
        }

        public static void ConfigureRows(
            SkillConfigData config,
            Transform container,
            PlayerView playerView,
            Action<GameObject> onRowCreated,
            HeroCharacterRigView rigOverride = null)
        {
            if (config == null || container == null) return;
            if (config.CharacterMotion == null) config.CharacterMotion = new CharacterMotionConfigData();
            var motion = config.CharacterMotion;
            CharacterMotionRuntime.ActiveConfig = motion;

            HeroCharacterRigView GetRig() => rigOverride != null ? rigOverride : (playerView != null ? playerView.RigView : null);
            CharacterClassType GetClass() => playerView != null ? playerView.ClassType : CharacterClassType.Warrior;

            float yOffset = 0f;

            // 1. Hero Class Switcher Row
            CreateButtonBar(container, "Row_MotionLab_Heroes", ref yOffset, onRowCreated, new (string, Color, Action)[]
            {
                ("⚔️ 전사", new Color(0.62f, 0.24f, 0.22f, 1f), () => SwitchHero(playerView, rigOverride, CharacterClassType.Warrior)),
                ("🧙 마법사", new Color(0.38f, 0.22f, 0.65f, 1f), () => SwitchHero(playerView, rigOverride, CharacterClassType.Wizard)),
                ("🏹 궁수", new Color(0.18f, 0.52f, 0.34f, 1f), () => SwitchHero(playerView, rigOverride, CharacterClassType.Ranger))
            });

            // 2. 8-Direction Turntable Row
            CreateButtonBar(container, "Row_MotionLab_Turntable", ref yOffset, onRowCreated, new (string, Color, Action)[]
            {
                ("남", new Color(0.16f, 0.26f, 0.38f, 1f), () => SetTurntable(playerView, rigOverride, HeroSpriteHelper.ViewDirection.Front, false)),
                ("남동", new Color(0.16f, 0.26f, 0.38f, 1f), () => SetTurntable(playerView, rigOverride, HeroSpriteHelper.ViewDirection.FrontDiagonal, false)),
                ("동", new Color(0.16f, 0.26f, 0.38f, 1f), () => SetTurntable(playerView, rigOverride, HeroSpriteHelper.ViewDirection.Side, false)),
                ("북동", new Color(0.16f, 0.26f, 0.38f, 1f), () => SetTurntable(playerView, rigOverride, HeroSpriteHelper.ViewDirection.BackDiagonal, false)),
                ("북", new Color(0.16f, 0.26f, 0.38f, 1f), () => SetTurntable(playerView, rigOverride, HeroSpriteHelper.ViewDirection.Back, false)),
                ("북서", new Color(0.16f, 0.26f, 0.38f, 1f), () => SetTurntable(playerView, rigOverride, HeroSpriteHelper.ViewDirection.BackDiagonal, true)),
                ("서", new Color(0.16f, 0.26f, 0.38f, 1f), () => SetTurntable(playerView, rigOverride, HeroSpriteHelper.ViewDirection.Side, true)),
                ("남서", new Color(0.16f, 0.26f, 0.38f, 1f), () => SetTurntable(playerView, rigOverride, HeroSpriteHelper.ViewDirection.FrontDiagonal, true)),
                ("자유", new Color(0.24f, 0.42f, 0.26f, 1f), () => SetTurntable(playerView, rigOverride, null, null))
            });

            // 3. Slow-Motion Speed Row (0.1x / 0.25x / 0.5x / 1.0x — temporary preview auto-restored on panel close/save)
            CreateButtonBar(container, "Row_MotionLab_Speed", ref yOffset, onRowCreated, new (string, Color, Action)[]
            {
                ("🐢 0.1x", new Color(0.24f, 0.20f, 0.42f, 1f), () => ApplyQuickSlowMoPreview(motion, 0.10f)),
                ("🎞️ 0.25x", new Color(0.20f, 0.28f, 0.46f, 1f), () => ApplyQuickSlowMoPreview(motion, 0.25f)),
                ("⏱️ 0.5x", new Color(0.18f, 0.38f, 0.52f, 1f), () => ApplyQuickSlowMoPreview(motion, 0.50f)),
                ("▶️ 1.0x", new Color(0.18f, 0.52f, 0.36f, 1f), () => ApplyQuickSlowMoPreview(motion, 1.00f))
            });

            // 4. One-Click Combat & Dash Showcase Row
            CreateButtonBar(container, "Row_MotionLab_ActionsA", ref yOffset, onRowCreated, new (string, Color, Action)[]
            {
                ("⚔️ 주력액션", new Color(0.72f, 0.36f, 0.14f, 1f), () => TriggerPrimaryShowcase(GetRig(), GetClass())),
                ("💥 강타/광역", new Color(0.68f, 0.24f, 0.24f, 1f), () => TriggerHeavyShowcase(GetRig(), GetClass())),
                ("🌪️ 회전/투척", new Color(0.20f, 0.46f, 0.66f, 1f), () => TriggerSpinShowcase(GetRig(), GetClass())),
                ("💨 3색 대시", new Color(0.26f, 0.56f, 0.46f, 1f), () => GetRig()?.TriggerDashVisual(Vector2.right, 0.22f))
            });

            // 5. One-Click Party / Ceremony / Expression / Infusion Row
            CreateButtonBar(container, "Row_MotionLab_ActionsB", ref yOffset, onRowCreated, new (string, Color, Action)[]
            {
                ("👑 태그강림", new Color(0.56f, 0.28f, 0.72f, 1f), () => GetRig()?.TriggerStageDPose(HeroStageDResolver.ResolveTagInPose(GetClass()))),
                ("🎉 세리머니", new Color(0.74f, 0.56f, 0.14f, 1f), () => { GetRig()?.TriggerStageDPose(HeroCeremonyPoseType.BossVictoryCeremony, 2.2f); GetRig()?.TriggerHappyExpression(2.4f); }),
                ("😊 표정순환", new Color(0.24f, 0.54f, 0.62f, 1f), () => CycleExpressionPreview(playerView, GetRig())),
                ("🔥 원소전이", new Color(0.76f, 0.34f, 0.18f, 1f), () => CycleInfusionPreview(GetRig()))
            });

            // 6. Evolution Tier Instant Preview Row (Lv.1 / Lv.5 / Evolved + Legendary Rune)
            CreateButtonBar(container, "Row_MotionLab_Evolution", ref yOffset, onRowCreated, new (string, Color, Action)[]
            {
                ("Lv.1 기본", new Color(0.22f, 0.26f, 0.34f, 1f), () => ApplyEvolutionPreview(playerView, GetRig(), GetClass(), HeroWeaponTier.Tier1Base)),
                ("Lv.5 마스터", new Color(0.26f, 0.44f, 0.68f, 1f), () => ApplyEvolutionPreview(playerView, GetRig(), GetClass(), HeroWeaponTier.Tier2Master)),
                ("🌟 궁극진화+룬", new Color(0.76f, 0.48f, 0.14f, 1f), () => ApplyEvolutionPreview(playerView, GetRig(), GetClass(), HeroWeaponTier.Tier3Evolved))
            });

            // 7. Live Sliders & Toggles (persisted via JSON SaveConfig)
            void AddSlider(string title, float curVal, float min, float max, float step, Action<float> onChanged)
            {
                var row = SkillTuningSliderFactory.CreateSliderRow(
                    container, title, curVal, min, max, step,
                    v => { onChanged?.Invoke(v); CharacterMotionRuntime.ActiveConfig = motion; },
                    ref yOffset, isInt: false);
                onRowCreated?.Invoke(row);
            }

            void AddToggle(string title, bool curVal, Action<bool> onToggle)
            {
                var row = SkillTuningSliderFactory.CreateSliderRow(
                    container, title, curVal ? 1f : 0f, 0f, 1f, 1f,
                    v => { onToggle?.Invoke(v >= 0.5f); CharacterMotionRuntime.ActiveConfig = motion; },
                    ref yOffset, isInt: true);
                onRowCreated?.Invoke(row);
            }

            AddSlider("🎞️ 모션 재생 배속 (0.10~2.00x)", motion.MotionPlaybackScale, 0.10f, 2.00f, 0.05f, v => { motion.MotionPlaybackScale = v; _savedPlaybackScale = v; _isQuickSlowMoPreviewActive = false; });
            AddSlider("⚡ 예비동작 리드타임 (0.03~0.20s)", motion.AnticipationLeadSeconds, 0.03f, 0.20f, 0.01f, v => motion.AnticipationLeadSeconds = v);
            AddSlider("📄 2.5D 플립 속도 (0.025~0.16s)", motion.PaperFlipDuration, 0.025f, 0.16f, 0.005f, v => motion.PaperFlipDuration = v);
            AddSlider("🐾 귀염 바운스 배율 (0.25~2.0x)", motion.CuteBounceScale, 0.25f, 2.0f, 0.05f, v => motion.CuteBounceScale = v);
            AddSlider("⚔️ 대검 잔심 유지 (0.12~1.00s)", motion.SwordFollowThroughHoldSeconds, 0.12f, 1.00f, 0.04f, v => motion.SwordFollowThroughHoldSeconds = v);
            AddSlider("🧣 망토 Verlet 강성 (4~32)", motion.ClothStiffness, 4.0f, 32.0f, 1.0f, v => motion.ClothStiffness = v);
            AddSlider("🧣 망토 Verlet 감쇠 (0.55~0.97)", motion.ClothDamping, 0.55f, 0.97f, 0.02f, v => motion.ClothDamping = v);
            AddSlider("💤 대기 이스터에그 시간 (1.5~12s)", motion.IdleCharmDelaySeconds, 1.5f, 12.0f, 0.5f, v => motion.IdleCharmDelaySeconds = v);
            AddSlider("✨ 1px 림 하이라이트 (0~1.25)", motion.HeroRimIntensity, 0.0f, 1.25f, 0.05f, v => motion.HeroRimIntensity = v);
            AddSlider("💎 무기 광택 강도 (0~1.25)", motion.HeroGlintStrength, 0.0f, 1.25f, 0.05f, v => motion.HeroGlintStrength = v);
            AddSlider("💨 속도 전단 스트레치 (0~2.0)", motion.HeroShearStrength, 0.0f, 2.0f, 0.1f, v => motion.HeroShearStrength = v);

            AddToggle("A. 0ms 선행 예비동작 (Pre-Anticipation)", motion.EnablePreAnticipation, on => motion.EnablePreAnticipation = on);
            AddToggle("A. 2.5D 종이인형 플립 (Paper Flip)", motion.EnablePaperFlipTurn, on => motion.EnablePaperFlipTurn = on);
            AddToggle("A. 실시간 검기 메쉬 리본 (Slash Ribbon)", motion.EnableSlashRibbonMesh, on => motion.EnableSlashRibbonMesh = on);
            AddToggle("B. 관절 파츠 & 양손 IK (Articulated Parts)", motion.EnableArticulatedParts, on => motion.EnableArticulatedParts = on);
            AddToggle("B. 대검 스미어 프레임 (Weapon Smear)", motion.EnableWeaponSmearFrames, on => motion.EnableWeaponSmearFrames = on);
            AddToggle("C. Verlet 2차 물리 (Cloth/Hat Physics)", motion.EnableSecondaryPhysics, on => motion.EnableSecondaryPhysics = on);
            AddToggle("C. 살아있는 눈 표정 (Eye Expressions)", motion.EnableEyeExpressions, on => motion.EnableEyeExpressions = on);
            AddToggle("C. 3색 클래스 대시 (Class Dash)", motion.EnableClassDashChoreography, on => motion.EnableClassDashChoreography = on);
            AddToggle("C. 바이옴 발걸음 먼지 (Footstep Dust)", motion.EnableFootstepDust, on => motion.EnableFootstepDust = on);
            AddToggle("D. 파티 태그-인 안무 (Party Tag-In)", motion.EnablePartyTagInChoreography, on => motion.EnablePartyTagInChoreography = on);
            AddToggle("D. 진화 오라 & 공전 룬 (Evolution Aura)", motion.EnableVisualEvolutionAura, on => motion.EnableVisualEvolutionAura = on);
            AddToggle("D. 원소 무기 전이 (Element Infusion)", motion.EnableElementalWeaponInfusion, on => motion.EnableElementalWeaponInfusion = on);
            AddToggle("E. Zero-Blur 영웅 셰이더 (Hero Shader)", motion.EnableHeroChibiShader, on => motion.EnableHeroChibiShader = on);
            AddToggle("E. 2.5D 동적 그림자 (Dynamic Shadow)", motion.EnableDynamicShadow25D, on => motion.EnableDynamicShadow25D = on);
            AddToggle("E. 전장 먼지 검압 반응 (Dust Wind)", motion.EnableDustWindImpulse, on => motion.EnableDustWindImpulse = on);
            AddToggle("E. 일섬 컷라인 VFX (Impact Cut-Line)", motion.EnableImpactCutLineVfx, on => motion.EnableImpactCutLineVfx = on);
            AddToggle("F. 몬스터·보스 파츠 모션 (Monster Parts)", motion.EnableMonsterPartMotion, on => motion.EnableMonsterPartMotion = on);
            AddToggle("F. 몬스터 경고 눈빛 (Danger Glint)", motion.EnableMonsterDangerGlint, on => motion.EnableMonsterDangerGlint = on);
        }

        private static void SwitchHero(PlayerView playerView, HeroCharacterRigView rigOverride, CharacterClassType classType)
        {
            if (playerView != null)
            {
                // Prefer switching through PartySwitchController so ExpeditionParty, HUD, Companions & Spawner remain unified
                var partyCtrl = UnityEngine.Object.FindFirstObjectByType<PartySwitchController>();
                if (partyCtrl != null && partyCtrl.Party != null)
                {
                    partyCtrl.ForceSwitchForSandbox(classType);
                    return;
                }
                playerView.SetClassType(classType);
            }
            else
            {
                rigOverride?.SetClassType(classType);
            }
        }

        private static void SetTurntable(PlayerView playerView, HeroCharacterRigView rigOverride, HeroSpriteHelper.ViewDirection? dir, bool? faceLeft)
        {
            if (playerView != null) playerView.SetPreviewDirection(dir, faceLeft);
            else rigOverride?.SetPreviewDirection(dir, faceLeft);
        }

        private static void TriggerPrimaryShowcase(HeroCharacterRigView rig, CharacterClassType cls)
        {
            if (rig == null) return;
            if (cls == CharacterClassType.Warrior) rig.TriggerWarriorSlash(0f, 155f, 3.0f, rig.WeaponVisualState.IsBloodEater);
            else if (cls == CharacterClassType.Wizard) rig.TriggerWizardCast("fireball", Vector2.right);
            else rig.TriggerRangerShot(Vector2.right, 3, rig.WeaponVisualState.IsStormBow);
        }

        private static void TriggerHeavyShowcase(HeroCharacterRigView rig, CharacterClassType cls)
        {
            if (rig == null) return;
            if (cls == CharacterClassType.Warrior) rig.TriggerWarriorGroundStomp(Vector2.right, isEarthshaker: true);
            else if (cls == CharacterClassType.Wizard) rig.TriggerWizardCast("meteor_strike", Vector2.right);
            else rig.TriggerRangerArrowRain(isStellarRain: true);
        }

        private static void TriggerSpinShowcase(HeroCharacterRigView rig, CharacterClassType cls)
        {
            if (rig == null) return;
            if (cls == CharacterClassType.Warrior) rig.TriggerWarriorWhirlwind(isTempest: true);
            else if (cls == CharacterClassType.Wizard) rig.TriggerWizardCast("glacial_cataclysm", Vector2.right);
            else rig.TriggerRangerGlaiveThrow(Vector2.right, isPhantom: true);
        }

        private static void CycleExpressionPreview(PlayerView playerView, HeroCharacterRigView rig)
        {
            if (rig == null) return;
            _expressionToggleIdx = (_expressionToggleIdx + 1) % 3;
            if (_expressionToggleIdx == 0)
            {
                playerView?.SetHealthRatioPreviewOverride(1.0f);
                rig.SetHealthRatio(1.0f);
                rig.TriggerHappyExpression(2.0f);
            }
            else if (_expressionToggleIdx == 1)
            {
                playerView?.SetHealthRatioPreviewOverride(1.0f);
                rig.SetHealthRatio(1.0f);
                rig.TriggerHurtExpression(1.2f);
            }
            else
            {
                playerView?.SetHealthRatioPreviewOverride(0.18f);
                rig.SetHealthRatio(0.18f);
            }
        }

        private static void CycleInfusionPreview(HeroCharacterRigView rig)
        {
            if (rig == null) return;
            WeaponInfusionElement[] elems = { WeaponInfusionElement.Fire, WeaponInfusionElement.Frost, WeaponInfusionElement.Lightning, WeaponInfusionElement.Arcane };
            var elem = elems[_infusionToggleIdx % elems.Length];
            _infusionToggleIdx++;
            rig.TriggerElementalInfusion(elem, 4.5f);
        }

        private static void ApplyEvolutionPreview(PlayerView playerView, HeroCharacterRigView rig, CharacterClassType cls, HeroWeaponTier tier)
        {
            if (rig == null) return;
            playerView?.SetEvolutionPreviewOverride(true);
            WizardStaffElement staffElem = tier >= HeroWeaponTier.Tier3Evolved ? WizardStaffElement.Inferno : WizardStaffElement.Arcane;
            rig.SetWeaponVisualState(new HeroWeaponVisualState(
                tier,
                staffElem,
                isBloodEater: cls == CharacterClassType.Warrior && tier >= HeroWeaponTier.Tier3Evolved,
                isStormBow: cls == CharacterClassType.Ranger && tier >= HeroWeaponTier.Tier3Evolved));

            var glow = tier >= HeroWeaponTier.Tier3Evolved
                ? ForgeRuneGlowTheme.LegendaryGold
                : (tier >= HeroWeaponTier.Tier2Master ? ForgeRuneGlowTheme.AmethystArcane : ForgeRuneGlowTheme.None);
            int runeLv = tier >= HeroWeaponTier.Tier3Evolved ? 10 : (tier >= HeroWeaponTier.Tier2Master ? 5 : 0);
            int floatingRunes = HeroStageDResolver.ComputeFloatingRuneCount(tier, runeLv);
            rig.SetEvolutionSnapshot(new HeroEvolutionVisualSnapshot(tier, staffElem, glow, runeLv, floatingRunes, tier >= HeroWeaponTier.Tier2Master));
        }

        private static void CreateButtonBar(
            Transform parent,
            string rowName,
            ref float yOffset,
            Action<GameObject> onRowCreated,
            (string label, Color color, Action onClick)[] buttons)
        {
            var rowGo = new GameObject(rowName, typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(1f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = new Vector2(0f, yOffset);
            rowRt.sizeDelta = new Vector2(0f, 34f);

            var bg = rowGo.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.10f, 0.14f, 0.22f, 0.92f);

            int count = buttons.Length;
            float totalW = 452f;
            float gap = 4f;
            float btnW = (totalW - (gap * (count - 1))) / count;
            float startX = -(totalW * 0.5f) + (btnW * 0.5f);
            int fontSize = count >= 8 ? 10 : 11;

            for (int i = 0; i < count; i++)
            {
                var (label, col, cb) = buttons[i];
                var go = new GameObject($"Btn_{i}", typeof(RectTransform));
                go.transform.SetParent(rowGo.transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(startX + i * (btnW + gap), 0f);
                rt.sizeDelta = new Vector2(btnW, 26f);

                var img = go.AddComponent<Image>();
                img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
                img.color = col;
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => cb?.Invoke());

                SkillTuningSliderFactory.CreateText(go.transform, "Txt", label, fontSize, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
            }

            yOffset -= 38f;
            var parentRt = parent.GetComponent<RectTransform>();
            if (parentRt != null && parentRt.sizeDelta.y < Mathf.Abs(yOffset) + 20f)
            {
                parentRt.sizeDelta = new Vector2(parentRt.sizeDelta.x, Mathf.Abs(yOffset) + 20f);
            }
            onRowCreated?.Invoke(rowGo);
        }
    }
}
