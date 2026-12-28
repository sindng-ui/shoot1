using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.View.Assets;
using HappyShoot.View.Background;
using HappyShoot.View.Utils;

namespace HappyShoot.View.LevelDesign
{
    /// <summary>
    /// Modular 0-GC visual helper for BattleEventManagerView:
    /// - Resolves Phase 11B Concept C sprites for Rule-Breaker orbs &amp; pulsing ground glow halos
    /// - Renders 4-slot falling diagonal fiery meteor streaks during MeteorShower weather
    /// Keeps BattleEventManagerView strictly under 500 lines.
    /// </summary>
    internal sealed class BattleEventVisualHelper
    {
        private const int MeteorStreakCount = 4;
        private const float DefaultMeteorLeadSeconds = 1.15f;

        private static Sprite _meteorStreakSprite;

        private readonly GameObject[] _meteorGos = new GameObject[MeteorStreakCount];
        private readonly Transform[] _meteorTfs = new Transform[MeteorStreakCount];
        private readonly SpriteRenderer[] _meteorSrs = new SpriteRenderer[MeteorStreakCount];

        public void InitializeMeteorPool(Transform parent)
        {
            Sprite streak = GetOrCreateMeteorStreakSprite();
            for (int i = 0; i < MeteorStreakCount; i++)
            {
                var go = new GameObject($"WeatherMeteorStreak_{i}");
                go.transform.SetParent(parent, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = streak;
                sr.color = new Color(1.0f, 0.78f, 0.32f, 0.95f);
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 26);
                go.transform.rotation = Quaternion.Euler(0f, 0f, -120f);
                go.SetActive(false);

                _meteorGos[i] = go;
                _meteorTfs[i] = go.transform;
                _meteorSrs[i] = sr;
            }
        }

        public void HideAllMeteors()
        {
            for (int i = 0; i < _meteorGos.Length; i++)
            {
                if (_meteorGos[i] != null && _meteorGos[i].activeSelf)
                {
                    _meteorGos[i].SetActive(false);
                }
            }
        }

        public void SyncMeteorStreaks(IReadOnlyList<ActiveWeatherMeteor> meteors)
        {
            for (int i = 0; i < _meteorGos.Length; i++)
            {
                var go = _meteorGos[i];
                if (go == null) continue;

                if (meteors != null && i < meteors.Count)
                {
                    var m = meteors[i];
                    float progress = 1.0f - Mathf.Clamp01(m.RemainingTelegraph / DefaultMeteorLeadSeconds);
                    float startX = m.Position.X + 5.2f;
                    float startY = m.Position.Y + 9.2f;
                    float curX = Mathf.Lerp(startX, m.Position.X, progress);
                    float curY = Mathf.Lerp(startY, m.Position.Y, progress);

                    _meteorTfs[i].position = new Vector3(curX, curY, 0f);
                    float sc = Mathf.Lerp(1.1f, 1.9f, progress);
                    _meteorTfs[i].localScale = new Vector3(sc, sc * 1.45f, 1f);
                    _meteorSrs[i].color = progress > 0.85f
                        ? new Color(1.0f, 0.96f, 0.78f, 1.0f)
                        : new Color(1.0f, 0.56f, 0.16f, 0.92f);
                    if (!go.activeSelf) go.SetActive(true);
                }
                else if (go.activeSelf)
                {
                    go.SetActive(false);
                }
            }
        }

        public static bool ApplyOrbVisual(
            SpriteRenderer bodySr,
            SpriteRenderer glowSr,
            BattleRuleBreakerType type,
            Sprite fallbackSprite,
            Color accentColor,
            float animTime,
            int slotIndex)
        {
            Sprite custom = BattleVfxArtCatalog.TryGetRuleBreakerOrb(type);
            bool hasCustom = custom != null;
            if (bodySr != null)
            {
                bodySr.sprite = hasCustom ? custom : fallbackSprite;
                bodySr.color = hasCustom ? Color.white : accentColor;
                bodySr.transform.localScale = hasCustom ? Vector3.one * 1.05f : Vector3.one * 0.72f;
                bodySr.transform.rotation = hasCustom
                    ? Quaternion.Euler(0f, 0f, Mathf.Sin(animTime * 2.4f + slotIndex) * 7f)
                    : Quaternion.Euler(0f, 0f, animTime * 75f);
            }

            if (glowSr != null)
            {
                float pulse = 0.34f + 0.16f * Mathf.Sin(animTime * 4.2f + slotIndex);
                glowSr.color = new Color(accentColor.r, accentColor.g, accentColor.b, pulse);
            }
            return hasCustom;
        }

        public static Sprite GetOrbGlowSprite() => BackgroundSpriteHelper.GetOrCreateSoftGlowSprite();

        public static Sprite GetOrCreateMeteorStreakSprite()
        {
            if (_meteorStreakSprite != null) return _meteorStreakSprite;
            const int w = 16;
            const int h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1); // 0 = fiery head, 1 = fading tail
                float halfW = Mathf.Lerp(5.5f, 1.2f, v);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - cx) / Mathf.Max(0.5f, halfW);
                    if (dx > 1f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }
                    float radial = 1f - dx * dx;
                    float tailFade = Mathf.Pow(1f - v, 1.3f);
                    Color col = v < 0.25f
                        ? new Color(1.0f, 0.96f, 0.72f, radial)
                        : new Color(1.0f, 0.42f, 0.10f, radial * tailFade);
                    px[y * w + x] = col;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            _meteorStreakSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.18f), 16f);
            return _meteorStreakSprite;
        }
    }
}
