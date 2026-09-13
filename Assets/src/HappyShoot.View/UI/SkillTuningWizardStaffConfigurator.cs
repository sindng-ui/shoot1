using System;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Developer sandbox configurator for precision 8-directional wizard staff positioning & rotation.
    /// Provides 8-direction toolbar, 6 precise sliders, mirroring, and live player preview.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public static class SkillTuningWizardStaffConfigurator
    {
        // Default selected direction is 1 (SouthEast ↘️), as specifically requested by user
        private static int _selectedDirectionIndex = 1;

        private static readonly string[] DirectionNames = new string[]
        {
            "동 ➡️ (East)",
            "남동 ↘️ (SouthEast)",
            "남 ⬇️ (South)",
            "남서 ↙️ (SouthWest)",
            "서 ⬅️ (West)",
            "북서 ↖️ (NorthWest)",
            "북 ⬆️ (North)",
            "북동 ↗️ (NorthEast)"
        };

        public static void ConfigureRows(
            SkillConfigData config,
            Transform container,
            PlayerView playerView,
            Action<GameObject> onRowCreated)
        {
            if (container == null || config == null) return;
            if (config.WizardStaffOffsets == null)
            {
                config.WizardStaffOffsets = new WizardStaffOffsetsConfig();
            }

            BuildUi(config, container, playerView, onRowCreated);
        }

        private static void BuildUi(
            SkillConfigData config,
            Transform container,
            PlayerView playerView,
            Action<GameObject> onRowCreated)
        {
            // Clear existing rows in container
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(container.GetChild(i).gameObject);
            }

            var staffOffsets = config.WizardStaffOffsets;
            var currentOffset = staffOffsets.GetOffsetByDirectionIndex(_selectedDirectionIndex);
            var staffDir = (WizardStaffDirection)_selectedDirectionIndex;

            // 1. Lock Player Preview Direction
            UpdatePlayerPreview(playerView, staffDir);

            float yOffset = 0f;

            // 2. Direction Selection Toolbar (4x2 grid)
            CreateDirectionToolbar(container, config, playerView, onRowCreated, ref yOffset);

            // 3. Current Direction Header
            var headerRow = CreateHeaderRow(container, $"🪄 [{DirectionNames[_selectedDirectionIndex]}] 세부 위치 튜닝", ref yOffset);
            onRowCreated?.Invoke(headerRow);

            void SaveChanges()
            {
                staffOffsets.IsCustom = true;
                Config.SkillConfigRepository.Instance?.Save(config);
            }

            void AddRow(string title, float curVal, float min, float max, float step, Action<float> onChanged, bool isInt = false)
            {
                var row = SkillTuningSliderFactory.CreateSliderRow(container, title, curVal, min, max, step, onChanged, ref yOffset, isInt);
                onRowCreated?.Invoke(row);
            }

            // 4. Six Precision Tuning Sliders
            // 4.1 Offset X (-0.80m ~ +0.80m)
            AddRow("↔️ 지팡이 가로 위치 (Offset X: -0.8 ~ 0.8)", currentOffset.OffsetX, -0.80f, 0.80f, 0.01f, v =>
            {
                currentOffset.OffsetX = (float)Math.Round(v, 2);
                SaveChanges();
            });

            // 4.2 Offset Y (-0.80m ~ +0.80m)
            AddRow("↕️ 지팡이 세로 위치 (Offset Y: -0.8 ~ 0.8)", currentOffset.OffsetY, -0.80f, 0.80f, 0.01f, v =>
            {
                currentOffset.OffsetY = (float)Math.Round(v, 2);
                SaveChanges();
            });

            // 4.3 Rotation Z (-180° ~ +180°)
            AddRow("🔄 지팡이 회전 각도 (Rotation Z: -180° ~ 180°)", currentOffset.RotationZ, -180f, 180f, 1f, v =>
            {
                currentOffset.RotationZ = (float)Math.Round(v, 1);
                SaveChanges();
            }, isInt: true);

            // 4.4 Sorting Order (5 ~ 25)
            AddRow("🪜 렌더 정렬 순서 (Sorting Order: 5 ~ 25)", currentOffset.SortingOrder, 5f, 25f, 1f, v =>
            {
                currentOffset.SortingOrder = Mathf.RoundToInt(v);
                SaveChanges();
            }, isInt: true);

            // 4.5 Scale (0.50x ~ 2.50x)
            AddRow("🔍 지팡이 크기 비율 (Scale: 0.5x ~ 2.5x)", currentOffset.Scale, 0.50f, 2.50f, 0.05f, v =>
            {
                currentOffset.Scale = (float)Math.Round(v, 2);
                SaveChanges();
            });

            // 4.6 Flip X Toggle (0 = Normal, 1 = Flipped)
            AddRow("🪞 지팡이 스프라이트 좌우반전 (Flip X)", currentOffset.FlipX ? 1f : 0f, 0f, 1f, 1f, v =>
            {
                currentOffset.FlipX = (v >= 0.5f);
                SaveChanges();
            }, isInt: true);

            // 5. Utility Actions
            // 5.1 Mirror to opposite side
            AddRow("↔️ 반대편으로 대칭 복사 (Mirror to Opposite)", 0f, 0f, 1f, 1f, v =>
            {
                if (v >= 0.5f)
                {
                    MirrorCurrentDirection(config, _selectedDirectionIndex);
                    SaveChanges();
                    BuildUi(config, container, playerView, onRowCreated);
                }
            }, isInt: true);

            // 5.2 Reset this direction to default
            AddRow("🔄 현재 방향 기본값 복원 (Reset This Direction)", 0f, 0f, 1f, 1f, v =>
            {
                if (v >= 0.5f)
                {
                    ResetDirectionToDefault(config, _selectedDirectionIndex);
                    SaveChanges();
                    BuildUi(config, container, playerView, onRowCreated);
                }
            }, isInt: true);

            // 5.3 Reset all 8 directions
            AddRow("⚠️ 8방향 전체 기본값 초기화 (Reset All 8)", 0f, 0f, 1f, 1f, v =>
            {
                if (v >= 0.5f)
                {
                    config.WizardStaffOffsets = new WizardStaffOffsetsConfig();
                    SaveChanges();
                    BuildUi(config, container, playerView, onRowCreated);
                }
            }, isInt: true);
        }

        private static void UpdatePlayerPreview(PlayerView playerView, WizardStaffDirection staffDir)
        {
            var p = (playerView != null) ? playerView : UnityEngine.Object.FindFirstObjectByType<PlayerView>();
            if (p != null)
            {
                WizardWeaponPlacementHelper.GetViewDirectionFromStaffDirection(staffDir, out var vDir, out var isLeft);
                p.SetPreviewDirection(vDir, isLeft);
            }
        }

        private static void CreateDirectionToolbar(
            Transform container,
            SkillConfigData config,
            PlayerView playerView,
            Action<GameObject> onRowCreated,
            ref float yOffset)
        {
            var toolbarGo = new GameObject("StaffDirToolbar");
            toolbarGo.transform.SetParent(container, false);
            var rt = toolbarGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(0f, 72f);
            yOffset -= 76f;

            var bg = toolbarGo.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);

            float btnW = 108f;
            float btnH = 28f;
            float startX = -174f;
            float spacingX = 116f;

            for (int i = 0; i < 8; i++)
            {
                int dirIdx = i;
                int row = dirIdx / 4; // 0 (top: East, SE, South, SW), 1 (bottom: West, NW, North, NE)
                int col = dirIdx % 4;

                float xPos = startX + (col * spacingX);
                float yPos = row == 0 ? -6f : -38f;

                var btnGo = new GameObject($"BtnDir_{dirIdx}");
                btnGo.transform.SetParent(toolbarGo.transform, false);
                var btnRt = btnGo.AddComponent<RectTransform>();
                btnRt.anchorMin = new Vector2(0.5f, 1f);
                btnRt.anchorMax = new Vector2(0.5f, 1f);
                btnRt.pivot = new Vector2(0.5f, 1f);
                btnRt.anchoredPosition = new Vector2(xPos, yPos);
                btnRt.sizeDelta = new Vector2(btnW, btnH);

                var img = btnGo.AddComponent<Image>();
                img.sprite = SpriteHelper.GetOrCreateWhiteSprite();

                bool isSelected = (_selectedDirectionIndex == dirIdx);
                img.color = isSelected ? new Color(0.18f, 0.65f, 0.92f, 1f) : new Color(0.14f, 0.18f, 0.26f, 0.95f);

                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    _selectedDirectionIndex = dirIdx;
                    BuildUi(config, container, playerView, onRowCreated);
                });

                string shortLabel = GetShortDirectionLabel(dirIdx);
                SkillTuningSliderFactory.CreateText(
                    btnGo.transform,
                    "Txt",
                    shortLabel,
                    11,
                    TextAnchor.MiddleCenter,
                    Vector2.zero,
                    Vector2.one,
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    Vector2.zero,
                    isSelected ? Color.white : new Color(0.80f, 0.85f, 0.92f));
            }

            onRowCreated?.Invoke(toolbarGo);
        }

        private static string GetShortDirectionLabel(int idx)
        {
            switch (idx)
            {
                case 0: return "동 ➡️ E";
                case 1: return "남동 ↘️ SE";
                case 2: return "남 ⬇️ S";
                case 3: return "남서 ↙️ SW";
                case 4: return "서 ⬅️ W";
                case 5: return "북서 ↖️ NW";
                case 6: return "북 ⬆️ N";
                case 7: return "북동 ↗️ NE";
                default: return $"Dir {idx}";
            }
        }

        private static GameObject CreateHeaderRow(Transform container, string title, ref float yOffset)
        {
            var headerGo = new GameObject($"Header_{title}");
            headerGo.transform.SetParent(container, false);
            var rt = headerGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(0f, 26f);
            yOffset -= 30f;

            var bg = headerGo.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.12f, 0.22f, 0.35f, 0.95f);

            SkillTuningSliderFactory.CreateText(
                headerGo.transform,
                "Txt",
                title,
                12,
                TextAnchor.MiddleLeft,
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 0.5f),
                new Vector2(10f, 0f),
                new Vector2(0f, 0f),
                new Color(0.35f, 0.95f, 1f));

            return headerGo;
        }

        private static void MirrorCurrentDirection(SkillConfigData config, int srcIdx)
        {
            int targetIdx = GetOppositeDirectionIndex(srcIdx);
            if (targetIdx < 0 || targetIdx == srcIdx) return;

            var src = config.WizardStaffOffsets.GetOffsetByDirectionIndex(srcIdx);
            var target = config.WizardStaffOffsets.GetOffsetByDirectionIndex(targetIdx);

            target.OffsetX = -src.OffsetX;
            target.OffsetY = src.OffsetY;
            target.RotationZ = -src.RotationZ;
            target.FlipX = !src.FlipX;
            target.SortingOrder = src.SortingOrder;
            target.Scale = src.Scale;
        }

        private static int GetOppositeDirectionIndex(int idx)
        {
            switch (idx)
            {
                case 0: return 4; // East <-> West
                case 4: return 0;
                case 1: return 3; // SouthEast <-> SouthWest
                case 3: return 1;
                case 7: return 5; // NorthEast <-> NorthWest
                case 5: return 7;
                case 2: return 2; // South (Vertical mirror)
                case 6: return 6; // North (Vertical mirror)
                default: return -1;
            }
        }

        private static void ResetDirectionToDefault(SkillConfigData config, int idx)
        {
            var defaultSet = new WizardStaffOffsetsConfig();
            var def = defaultSet.GetOffsetByDirectionIndex(idx);
            var target = config.WizardStaffOffsets.GetOffsetByDirectionIndex(idx);

            target.OffsetX = def.OffsetX;
            target.OffsetY = def.OffsetY;
            target.RotationZ = def.RotationZ;
            target.FlipX = def.FlipX;
            target.SortingOrder = def.SortingOrder;
            target.Scale = def.Scale;
        }
    }
}
