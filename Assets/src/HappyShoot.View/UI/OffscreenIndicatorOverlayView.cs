using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Chests;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.World;
using HappyShoot.View.Chests;
using HappyShoot.View.LevelDesign;
using HappyShoot.View.Monsters;
using HappyShoot.View.UI.Core;
using HappyShoot.View.World;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// 0-GC 6-slot pooled off-screen directional pointer overlay mounted on UiLayer.Hud SafeArea (subPriority=35).
    /// Points toward off-screen Bosses, Fleeing Golden Goblins, Treasure Chests, Rule-Breaker Orbs,
    /// and beneficial Field Objects with quantized integer meter labels. Deactivates when idle or in Hub/SideScroll.
    /// </summary>
    public sealed class OffscreenIndicatorOverlayView : MonoBehaviour
    {
        public delegate bool WorldPositionProvider(out Vector3 position);

        public const int MaxSlots = 6;
        private const float EdgePadding = 44f;
        private static readonly string DistanceFormat = "{0:0}m";

        private sealed class IndicatorSlot
        {
            public GameObject Root;
            public RectTransform RootRt;
            public RectTransform ArrowRt;
            public Image ArrowImg;
            public Image BadgeImg;
            public Image IconImg;
            public TMP_Text DistanceText;
            public int CachedMeters = -1;
            public string CachedIconKey;
        }

        private readonly IndicatorSlot[] _slots = new IndicatorSlot[MaxSlots];

        private GameObject _rootGo;
        private RectTransform _rootRt;
        private MonsterSpawnerView _spawnerView;
        private TreasureChestManagerView _chestView;
        private BattleEventManagerView _eventView;
        private FieldObjectManagerView _fieldObjView;
        private GameSessionEntity _session;
        private WorldPositionProvider _dimensionPortalProvider;
        private Camera _cachedCam;
        private int _activeCount;

        public void SetDimensionPortalProvider(WorldPositionProvider provider) => _dimensionPortalProvider = provider;

        public int ActiveIndicatorCount => _activeCount;
        public int MaxIndicatorSlots => MaxSlots;
        public bool IsOverlayVisible => _rootGo != null && _rootGo.activeSelf;

        public Vector2 GetSlotPosition(int index)
        {
            if (index < 0 || index >= MaxSlots || _slots[index]?.RootRt == null) return Vector2.zero;
            return _slots[index].RootRt.anchoredPosition;
        }

        public void Initialize(
            MonsterSpawnerView spawnerView,
            TreasureChestManagerView chestView,
            BattleEventManagerView eventView,
            FieldObjectManagerView fieldObjView,
            GameSessionEntity session)
        {
            _spawnerView = spawnerView;
            _chestView = chestView;
            _eventView = eventView;
            _fieldObjView = fieldObjView;
            _session = session;
            BuildUi();
        }

        private void OnDestroy()
        {
            if (_rootGo != null) Destroy(_rootGo);
        }

        private void BuildUi()
        {
            if (_rootGo != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _rootGo = new GameObject("OffscreenIndicatorsOverlay", typeof(RectTransform));
            _rootRt = _rootGo.GetComponent<RectTransform>();
            _rootRt.anchorMin = Vector2.zero;
            _rootRt.anchorMax = Vector2.one;
            _rootRt.offsetMin = Vector2.zero;
            _rootRt.offsetMax = Vector2.zero;
            canvasMgr.Mount(UiLayer.Hud, _rootRt, subPriority: 35, insideSafeArea: true);

            for (int i = 0; i < MaxSlots; i++)
            {
                _slots[i] = CreateSlot(i);
            }
        }

        private IndicatorSlot CreateSlot(int index)
        {
            var go = new GameObject($"OffscreenIndicator_{index}", typeof(RectTransform));
            go.transform.SetParent(_rootGo.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(54f, 54f);

            var badgeGo = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(go.transform, false);
            var badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.5f, 0.5f);
            badgeRt.anchorMax = new Vector2(0.5f, 0.5f);
            badgeRt.sizeDelta = new Vector2(36f, 36f);
            var badgeImg = badgeGo.GetComponent<Image>();
            FantasyUiSkinHelper.ApplySimple(badgeImg, FantasyUiSkinHelper.IndicatorBadge, Color.white);
            badgeImg.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(badgeGo.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(6f, 6f);
            iconRt.offsetMax = new Vector2(-6f, -6f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var arrowGo = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
            arrowGo.transform.SetParent(go.transform, false);
            var arrowRt = arrowGo.GetComponent<RectTransform>();
            arrowRt.anchorMin = new Vector2(0.5f, 0.5f);
            arrowRt.anchorMax = new Vector2(0.5f, 0.5f);
            arrowRt.sizeDelta = new Vector2(22f, 22f);
            var arrowImg = arrowGo.GetComponent<Image>();
            FantasyUiSkinHelper.ApplySimple(arrowImg, FantasyUiSkinHelper.DirectionalArrow, Color.white);
            arrowImg.raycastTarget = false;

            var distText = UiTextFactory.Create(
                go.transform, "DistText", "0m", 11.5f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0f, 6f), new Vector2(54f, 16f),
                Color.white, FontStyles.Bold, withOutline: true);
            distText.raycastTarget = false;

            go.SetActive(false);
            return new IndicatorSlot
            {
                Root = go,
                RootRt = rt,
                ArrowRt = arrowRt,
                ArrowImg = arrowImg,
                BadgeImg = badgeImg,
                IconImg = iconImg,
                DistanceText = distText
            };
        }

        private void LateUpdate()
        {
            if (_rootGo == null) return;
            bool shouldShow = _session != null && _session.IsPlaying && !_session.IsSideScrollMode;
            if (_rootGo.activeSelf != shouldShow) _rootGo.SetActive(shouldShow);
            if (!shouldShow)
            {
                _activeCount = 0;
                return;
            }

            if (_cachedCam == null) _cachedCam = Camera.main;
            if (_cachedCam == null) return;

            RefreshIndicators(_cachedCam, Time.unscaledTime);
        }

        public void RefreshIndicators(Camera cam, float unscaledTime)
        {
            if (_rootGo == null || cam == null) return;

            if (_session != null && (!_session.IsPlaying || _session.IsSideScrollMode))
            {
                if (_rootGo.activeSelf) _rootGo.SetActive(false);
                _activeCount = 0;
                return;
            }

            if (!_rootGo.activeSelf) _rootGo.SetActive(true);

            Rect rect = _rootRt.rect;
            float halfW = (rect.width > 10f ? rect.width : 1440f) * 0.5f - EdgePadding;
            float halfH = (rect.height > 10f ? rect.height : 810f) * 0.5f - EdgePadding;
            Vector3 camPos = cam.transform.position;

            int used = 0;

            // 0. Active Dimension Portal (highest priority so StageClear exit is never lost)
            if (_dimensionPortalProvider != null && _dimensionPortalProvider(out Vector3 portalPos) && used < MaxSlots)
            {
                if (TryPlaceIndicator(used, cam, camPos, portalPos.x, portalPos.y, halfW, halfH,
                    new Color(0.82f, 0.36f, 1.0f, 1f), UiIconRichText.Portal, urgentPulse: true, unscaledTime))
                {
                    used++;
                }
            }

            // 1. Live Bosses (highest combat priority)
            var monsters = _spawnerView?.DomainSpawner?.ActiveMonsters;
            if (monsters != null)
            {
                for (int i = 0; i < monsters.Count && used < MaxSlots; i++)
                {
                    var m = monsters[i];
                    if (m == null || !m.IsActive || m.IsDead || !m.IsBoss) continue;
                    if (TryPlaceIndicator(used, cam, camPos, m.Position.X, m.Position.Y, halfW, halfH,
                        new Color(1.0f, 0.24f, 0.28f, 1f), UiIconRichText.Skull, urgentPulse: true, unscaledTime))
                    {
                        used++;
                    }
                }

                // 2. Fleeing Golden Goblins
                for (int i = 0; i < monsters.Count && used < MaxSlots; i++)
                {
                    var m = monsters[i];
                    if (m == null || !m.IsActive || m.IsDead || !m.IsFleeingGoblin) continue;
                    if (TryPlaceIndicator(used, cam, camPos, m.Position.X, m.Position.Y, halfW, halfH,
                        new Color(1.0f, 0.86f, 0.22f, 1f), UiIconRichText.Gold, urgentPulse: true, unscaledTime))
                    {
                        used++;
                    }
                }
            }

            // 3. Unopened Treasure Chests
            var chests = _chestView?.DomainManager?.ActiveChests;
            if (chests != null)
            {
                for (int i = 0; i < chests.Count && used < MaxSlots; i++)
                {
                    var c = chests[i];
                    if (c == null || !c.IsActive || c.IsOpened) continue;
                    if (TryPlaceIndicator(used, cam, camPos, c.Position.X, c.Position.Y, halfW, halfH,
                        new Color(1.0f, 0.78f, 0.20f, 1f), UiIconRichText.Chest, urgentPulse: false, unscaledTime))
                    {
                        used++;
                    }
                }
            }

            // 4. Rule-Breaker Orbs
            var orbs = _eventView?.EventDirector?.ActiveOrbs;
            if (orbs != null)
            {
                for (int i = 0; i < orbs.Count && used < MaxSlots; i++)
                {
                    var o = orbs[i];
                    if (o == null || !o.IsActive) continue;
                    if (TryPlaceIndicator(used, cam, camPos, o.Position.X, o.Position.Y, halfW, halfH,
                        new Color(0.26f, 0.92f, 1.0f, 1f), UiIconRichText.Lightning, urgentPulse: false, unscaledTime))
                    {
                        used++;
                    }
                }
            }

            // 5. Beneficial Field Objects (Healing Shrine, Power Pylon, Gold Magnet Obelisk)
            var fieldObjs = _fieldObjView?.DomainManager?.ActiveObjects;
            if (fieldObjs != null)
            {
                for (int i = 0; i < fieldObjs.Count && used < MaxSlots; i++)
                {
                    var f = fieldObjs[i];
                    if (f == null || !f.IsActive || f.Type == FieldObjectType.ExplosiveBarrel) continue;

                    Color tint;
                    string iconKey;
                    if (f.Type == FieldObjectType.HealingShrine)
                    {
                        tint = new Color(0.30f, 0.96f, 0.56f, 1f);
                        iconKey = UiIconRichText.Heart;
                    }
                    else if (f.Type == FieldObjectType.PowerPylon)
                    {
                        tint = new Color(1.0f, 0.62f, 0.24f, 1f);
                        iconKey = UiIconRichText.Sword;
                    }
                    else
                    {
                        tint = new Color(0.76f, 0.45f, 1.0f, 1f);
                        iconKey = UiIconRichText.Portal;
                    }

                    if (TryPlaceIndicator(used, cam, camPos, f.Position.X, f.Position.Y, halfW, halfH,
                        tint, iconKey, urgentPulse: false, unscaledTime))
                    {
                        used++;
                    }
                }
            }

            _activeCount = used;
            for (int i = used; i < MaxSlots; i++)
            {
                if (_slots[i].Root.activeSelf) _slots[i].Root.SetActive(false);
            }
        }

        private bool TryPlaceIndicator(
            int slotIndex,
            Camera cam,
            Vector3 camPos,
            float worldX,
            float worldY,
            float halfW,
            float halfH,
            Color tint,
            string iconKey,
            bool urgentPulse,
            float unscaledTime)
        {
            Vector3 vp = cam.WorldToViewportPoint(new Vector3(worldX, worldY, 0f));
            if (vp.z > 0f && vp.x >= 0.04f && vp.x <= 0.96f && vp.y >= 0.05f && vp.y <= 0.95f)
            {
                return false;
            }

            if (vp.z < 0f)
            {
                vp.x = 1f - vp.x;
                vp.y = 1f - vp.y;
            }

            float dirX = vp.x - 0.5f;
            float dirY = vp.y - 0.5f;
            float mag = Mathf.Sqrt(dirX * dirX + dirY * dirY);
            if (mag < 0.0001f)
            {
                dirX = 1f;
                dirY = 0f;
            }
            else
            {
                dirX /= mag;
                dirY /= mag;
            }

            // Intersect ray from screen center with padded SafeArea rectangle
            float tx = Mathf.Abs(dirX) > 0.0001f ? halfW / Mathf.Abs(dirX) : 100000f;
            float ty = Mathf.Abs(dirY) > 0.0001f ? halfH / Mathf.Abs(dirY) : 100000f;
            float t = Mathf.Min(tx, ty);
            Vector2 pos = new Vector2(dirX * t, dirY * t);

            var slot = _slots[slotIndex];
            if (!slot.Root.activeSelf) slot.Root.SetActive(true);
            slot.RootRt.anchoredPosition = pos;

            float angleDeg = Mathf.Atan2(dirY, dirX) * Mathf.Rad2Deg;
            slot.ArrowRt.anchoredPosition = new Vector2(dirX * 26f, dirY * 26f);
            slot.ArrowRt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            slot.ArrowImg.color = tint;
            slot.BadgeImg.color = tint;

            if (slot.CachedIconKey != iconKey)
            {
                slot.CachedIconKey = iconKey;
                slot.IconImg.sprite = UiIconProvider.GetIcon(iconKey);
            }

            float dx = worldX - camPos.x;
            float dy = worldY - camPos.y;
            int meters = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(dx * dx + dy * dy)));
            if (slot.CachedMeters != meters)
            {
                slot.CachedMeters = meters;
                slot.DistanceText.SetText(DistanceFormat, (float)meters);
            }

            float scale = urgentPulse ? (1f + 0.09f * Mathf.Sin(unscaledTime * 7.5f)) : 1f;
            slot.RootRt.localScale = new Vector3(scale, scale, 1f);
            return true;
        }
    }
}
