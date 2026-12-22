using System;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Interactive "Game Juice Lab" sandbox tab inside SkillTuningUiView.
    /// Provides 4 one-click presets (Off / Subtle / Standard / Overdrive) and live toggles/sliders
    /// for all hit feel features inspired by game.bobthief.com/game-juice/play.
    /// </summary>
    public static class SkillTuningGameJuiceConfigurator
    {
        public static void ConfigureRows(
            SkillConfigData config,
            Transform container,
            Action<GameObject> onRowCreated,
            Action onRebuildRequested)
        {
            if (config == null || container == null) return;
            if (config.GameJuice == null) config.GameJuice = new GameJuiceConfigData();
            var juice = config.GameJuice;
            GameJuiceRuntime.ActiveConfig = juice;

            float yOffset = 0f;

            // Preset bar row (4 one-click presets)
            var presetRow = CreatePresetBar(container, juice, ref yOffset, onRebuildRequested);
            onRowCreated?.Invoke(presetRow);

            void AddToggle(string title, bool curVal, Action<bool> onToggle)
            {
                var row = SkillTuningSliderFactory.CreateSliderRow(
                    container, title, curVal ? 1f : 0f, 0f, 1f, 1f,
                    v => { onToggle?.Invoke(v >= 0.5f); GameJuiceRuntime.ActiveConfig = juice; },
                    ref yOffset, isInt: true);
                onRowCreated?.Invoke(row);
            }

            void AddSlider(string title, float curVal, float min, float max, float step, Action<float> onChanged)
            {
                var row = SkillTuningSliderFactory.CreateSliderRow(
                    container, title, curVal, min, max, step,
                    v => { onChanged?.Invoke(v); GameJuiceRuntime.ActiveConfig = juice; },
                    ref yOffset, isInt: false);
                onRowCreated?.Invoke(row);
            }

            // Core 7+1 & Bonus 4 controls
            AddToggle("0. 맞는 모션/경직 (Hit Reaction)", juice.EnableHitReaction, on => juice.EnableHitReaction = on);
            AddToggle("1-A. 로컬 히트스톱 진동 (Local Freeze)", juice.EnableLocalHitStop, on => juice.EnableLocalHitStop = on);
            AddToggle("1-B. 글로벌 히트스톱 (Hit Stop)", juice.EnableHitStop, on => juice.EnableHitStop = on);
            AddSlider("1-C. 히트스톱 길이 배율 (0.0~2.0x)", juice.HitStopScale, 0.0f, 2.0f, 0.1f, v => juice.HitStopScale = v);

            AddToggle("2-A. 흰 번쩍 플래시 (Hit Flash)", juice.EnableHitFlash, on => juice.EnableHitFlash = on);
            AddSlider("2-B. 번쩍이는 시간 (0.03~0.20s)", juice.HitFlashDuration, 0.03f, 0.20f, 0.01f, v => juice.HitFlashDuration = v);

            AddToggle("3-A. 물리 감쇠 넉백 (Knockback)", juice.EnableKnockback, on => juice.EnableKnockback = on);
            AddSlider("3-B. 넉백 밀림 배율 (0.0~2.5x)", juice.KnockbackMultiplier, 0.0f, 2.5f, 0.1f, v => juice.KnockbackMultiplier = v);
            AddToggle("3-C. 중형/보스 강인도 (Poise)", juice.EnablePoise, on => juice.EnablePoise = on);
            AddToggle("3-D. 넉백 볼링 연쇄충돌 (Bowling)", juice.EnableBowling, on => juice.EnableBowling = on);

            AddToggle("4-A. 효과음 피치 변주 (Pitch Var)", juice.EnablePitchVariation, on => juice.EnablePitchVariation = on);
            AddToggle("4-B. 연속 콤보 피치 상승 (Combo Pitch)", juice.EnableComboPitch, on => juice.EnableComboPitch = on);

            AddToggle("5-A. 화면 흔들림 (Screen Shake)", juice.EnableScreenShake, on => juice.EnableScreenShake = on);
            AddToggle("5-B. 센 공격에만 흔들기 (Heavy Only)", juice.HeavyShakeOnly, on => juice.HeavyShakeOnly = on);
            AddSlider("5-C. 흔들림 세기 배율 (0.0~2.5x)", juice.ShakeIntensityMultiplier, 0.0f, 2.5f, 0.1f, v => juice.ShakeIntensityMultiplier = v);

            AddToggle("6-A. 방향성 히트 파편 (Hit Particles)", juice.EnableHitParticles, on => juice.EnableHitParticles = on);
            AddToggle("6-B. 데미지 포물선 팝업 (Dmg Bounce)", juice.EnableDamageBounce, on => juice.EnableDamageBounce = on);

            AddToggle("7-A. GPU 쇼크웨이브 왜곡 (Shockwave)", juice.EnableShockwave, on => juice.EnableShockwave = on);
            AddSlider("7-B. 쇼크웨이브 세기 (0.3~2.5x)", juice.ShockwaveStrength, 0.3f, 2.5f, 0.1f, v => juice.ShockwaveStrength = v);

            AddToggle("8-A. 마무리 슬로 모션 (Finisher SlowMo)", juice.EnableFinisherSlowMo, on => juice.EnableFinisherSlowMo = on);
            AddSlider("8-B. 슬로 모션 속도 (0.12~0.60x)", juice.FinisherSlowMoScale, 0.12f, 0.60f, 0.04f, v => juice.FinisherSlowMoScale = v);

            AddToggle("9. 발사 플래시/트레이서 (Muzzle/Tracer)", juice.EnableRangedMuzzleAndTracer, on => juice.EnableRangedMuzzleAndTracer = on);
            AddToggle("10. 처치 날아감/데칼 (Corpse/Decal)", juice.EnableCorpseLaunchAndDecal, on => juice.EnableCorpseLaunchAndDecal = on);
        }

        private static GameObject CreatePresetBar(
            Transform parent,
            GameJuiceConfigData juice,
            ref float yOffset,
            Action onRebuildRequested)
        {
            var rowGo = new GameObject("Row_GameJuicePresets", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(1f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = new Vector2(0f, yOffset);
            rowRt.sizeDelta = new Vector2(0f, 40f);

            var bg = rowGo.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.10f, 0.14f, 0.22f, 0.95f);

            AddPresetBtn(rowGo.transform, "🔇 전부 끄기", -171f, new Color(0.32f, 0.20f, 0.22f, 1f), () =>
            {
                juice.ApplyPreset(GameJuicePreset.Off);
                GameJuiceRuntime.ActiveConfig = juice;
                onRebuildRequested?.Invoke();
            });
            AddPresetBtn(rowGo.transform, "🌿 약하게", -57f, new Color(0.18f, 0.36f, 0.32f, 1f), () =>
            {
                juice.ApplyPreset(GameJuicePreset.Subtle);
                GameJuiceRuntime.ActiveConfig = juice;
                onRebuildRequested?.Invoke();
            });
            AddPresetBtn(rowGo.transform, "⚡ 표준 (추천)", 57f, new Color(0.16f, 0.48f, 0.72f, 1f), () =>
            {
                juice.ApplyPreset(GameJuicePreset.Standard);
                GameJuiceRuntime.ActiveConfig = juice;
                onRebuildRequested?.Invoke();
            });
            AddPresetBtn(rowGo.transform, "🔥 과하게", 171f, new Color(0.75f, 0.28f, 0.14f, 1f), () =>
            {
                juice.ApplyPreset(GameJuicePreset.Overdrive);
                GameJuiceRuntime.ActiveConfig = juice;
                onRebuildRequested?.Invoke();
            });

            yOffset -= 44f;
            var parentRt = parent.GetComponent<RectTransform>();
            if (parentRt != null && parentRt.sizeDelta.y < Mathf.Abs(yOffset) + 20f)
            {
                parentRt.sizeDelta = new Vector2(parentRt.sizeDelta.x, Mathf.Abs(yOffset) + 20f);
            }

            return rowGo;
        }

        private static void AddPresetBtn(Transform parent, string label, float posX, Color bgColor, Action onClick)
        {
            var go = new GameObject($"BtnPreset_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(posX, 0f);
            rt.sizeDelta = new Vector2(108f, 28f);

            var img = go.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = bgColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            SkillTuningSliderFactory.CreateText(
                go.transform, "Txt", label, 11, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
        }
    }
}
