using TMPro;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Zero-GC O(1) Pooled signature VFX &amp; world callout manager for the 3 Elemental Reactions:
    /// - Melt: Expanding steam-flame ring + 4 rising steam/ember puffs
    /// - Overload: Fast-spinning 8-point starburst + 4 high-speed radial blast sparks
    /// - Superconduct: Rotating 6-point crystalline frost nova + 4 crackling electric arc bolts
    /// </summary>
    public sealed class ElementalReactionVfxManagerView : MonoBehaviour
    {
        private const int ShardsPerSlot = 4;

        private sealed class ReactionBurstSlot
        {
            public GameObject Root;
            public Transform RootTf;
            public SpriteRenderer RingSr;
            public Transform RingTf;
            public SpriteRenderer[] ShardSrs;
            public Transform[] ShardTfs;
            public Vector2[] ShardDirs;
            public TextMeshPro LabelTmp;
            public Transform LabelTf;
            public ElementalReactionType ReactionType;
            public float Elapsed;
            public float Duration;
            public float MaxDiameter;
            public float BaseLabelScale;
            public Color BaseColor;
            public Color ShardColor;
        }

        private const int PoolSize = 24;
        private readonly PooledActiveList<ReactionBurstSlot> _pool = new PooledActiveList<ReactionBurstSlot>(PoolSize);
        private EventBus _eventBus;
        private TMP_FontAsset _font;

        public int ActiveVfxCount => _pool.ActiveCount;
        public ElementalReactionType LastTriggeredReaction { get; private set; }
        public Sprite LastTriggeredRingSprite { get; private set; }

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            _font = FontHelper.GetKoreanTmpFont();

            _pool.Prewarm(PoolSize, CreateSlot);
            _eventBus?.Subscribe<ElementalReactionTriggeredEvent>(OnReactionTriggered);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<ElementalReactionTriggeredEvent>(OnReactionTriggered);
        }

        private ReactionBurstSlot CreateSlot(int index)
        {
            var root = new GameObject($"ReactionVfx_{index}");
            root.transform.SetParent(transform, false);

            var ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(root.transform, false);
            var ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = ElementalReactionSpriteFactory.GetMeltRingSprite();
            SortingLayerHelper.ApplyLayer(ringSr, SortingLayerHelper.VfxProjectilesId, 28);

            var shardSrs = new SpriteRenderer[ShardsPerSlot];
            var shardTfs = new Transform[ShardsPerSlot];
            var shardDirs = new Vector2[ShardsPerSlot];
            for (int s = 0; s < ShardsPerSlot; s++)
            {
                var shGo = new GameObject($"Shard_{s}");
                shGo.transform.SetParent(root.transform, false);
                var shSr = shGo.AddComponent<SpriteRenderer>();
                SortingLayerHelper.ApplyLayer(shSr, SortingLayerHelper.VfxProjectilesId, 29);
                shardSrs[s] = shSr;
                shardTfs[s] = shGo.transform;
            }

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(root.transform, false);
            var tmp = labelGo.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.fontSize = 4.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.sortingLayerID = SortingLayerHelper.WorldUiId;
            tmp.sortingOrder = 55;
            if (_font != null)
            {
                tmp.font = _font;
                var outlineMat = FontHelper.GetKoreanTmpOutlineMaterial();
                if (outlineMat != null) tmp.fontSharedMaterial = outlineMat;
            }
            var rt = labelGo.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(8f, 2f);

            root.SetActive(false);
            return new ReactionBurstSlot
            {
                Root = root,
                RootTf = root.transform,
                RingSr = ringSr,
                RingTf = ringGo.transform,
                ShardSrs = shardSrs,
                ShardTfs = shardTfs,
                ShardDirs = shardDirs,
                LabelTmp = tmp,
                LabelTf = labelGo.transform
            };
        }

        private void OnReactionTriggered(ElementalReactionTriggeredEvent evt)
        {
            var slot = _pool.Acquire(recycleOldestWhenFull: true);
            if (slot == null) return;

            slot.ReactionType = evt.ReactionType;
            slot.Elapsed = 0f;
            slot.Duration = evt.IsTagResonance ? 0.85f : 0.65f;

            string text;
            Color col;
            Color shardCol;
            Sprite ringSprite;
            Sprite shardSprite;
            float maxDiam;

            switch (evt.ReactionType)
            {
                case ElementalReactionType.Melt:
                    text = evt.IsTagResonance ? "공명 융해!" : "융해!";
                    col = DamageColorPalette.ReactionMelt;
                    shardCol = new Color(1.0f, 0.94f, 0.82f, 0.92f);
                    ringSprite = ElementalReactionSpriteFactory.GetMeltRingSprite();
                    shardSprite = ElementalReactionSpriteFactory.GetSteamPuffSprite();
                    maxDiam = 5.4f;
                    break;
                case ElementalReactionType.Overload:
                    text = evt.IsTagResonance ? "공명 과부하!" : "과부하!";
                    col = DamageColorPalette.ReactionOverload;
                    shardCol = new Color(1.0f, 0.86f, 0.24f, 0.96f);
                    ringSprite = ElementalReactionSpriteFactory.GetOverloadStarSprite();
                    shardSprite = ElementalReactionSpriteFactory.GetSparkShardSprite();
                    maxDiam = 7.0f;
                    break;
                default:
                    text = evt.IsTagResonance ? "공명 초전도!" : "초전도!";
                    col = DamageColorPalette.ReactionSuperconduct;
                    shardCol = new Color(0.65f, 0.96f, 1.0f, 0.96f);
                    ringSprite = ElementalReactionSpriteFactory.GetSuperconductCrystalSprite();
                    shardSprite = ElementalReactionSpriteFactory.GetArcShardSprite();
                    maxDiam = 6.2f;
                    break;
            }

            LastTriggeredReaction = evt.ReactionType;
            LastTriggeredRingSprite = ringSprite;

            slot.BaseColor = col;
            slot.ShardColor = shardCol;
            slot.MaxDiameter = evt.IsTagResonance ? maxDiam * 1.24f : maxDiam;
            slot.BaseLabelScale = evt.IsTagResonance ? 1.28f : 1.0f;
            slot.RootTf.position = new Vector3(evt.Position.X, evt.Position.Y, -1.5f);

            slot.RingSr.sprite = ringSprite;
            slot.RingTf.localScale = Vector3.one * 0.4f;
            slot.RingTf.localRotation = Quaternion.identity;
            slot.RingSr.color = col;

            float baseAngle = (evt.Position.X * 13.7f + evt.Position.Y * 7.3f);
            for (int s = 0; s < ShardsPerSlot; s++)
            {
                float ang = baseAngle + (s * Mathf.PI * 0.5f) + 0.38f;
                Vector2 dir = evt.ReactionType == ElementalReactionType.Melt
                    ? new Vector2(Mathf.Cos(ang) * 0.7f, 0.75f + Mathf.Abs(Mathf.Sin(ang)) * 0.65f)
                    : new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                slot.ShardDirs[s] = dir;
                slot.ShardSrs[s].sprite = shardSprite;
                slot.ShardSrs[s].color = shardCol;
                slot.ShardTfs[s].localPosition = Vector3.zero;
                slot.ShardTfs[s].localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                slot.ShardTfs[s].localScale = Vector3.one * (evt.IsTagResonance ? 1.15f : 0.90f);
            }

            slot.LabelTf.localPosition = new Vector3(0f, 0.7f, 0f);
            slot.LabelTf.localScale = Vector3.one * (slot.BaseLabelScale * 1.35f);
            slot.LabelTmp.text = text;
            slot.LabelTmp.color = col;
            slot.Root.SetActive(true);

            if (evt.IsTagResonance)
            {
                HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Light, 0.025f, 0.25f);
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (dt <= 0f || _pool.ActiveCount == 0) return;

            for (int i = _pool.ActiveCount - 1; i >= 0; i--)
            {
                var s = _pool[i];
                s.Elapsed += dt;
                if (s.Elapsed >= s.Duration)
                {
                    s.Root.SetActive(false);
                    _pool.ReleaseAt(i);
                    continue;
                }

                float t = s.Elapsed / s.Duration;
                float easeOut = 1f - ((1f - t) * (1f - t));
                float ringScale = Mathf.Lerp(0.45f, s.MaxDiameter, easeOut);
                s.RingTf.localScale = new Vector3(ringScale, ringScale, 1f);

                if (s.ReactionType == ElementalReactionType.Overload)
                {
                    s.RingTf.Rotate(0f, 0f, 185f * dt);
                }
                else if (s.ReactionType == ElementalReactionType.Superconduct)
                {
                    s.RingTf.Rotate(0f, 0f, -110f * dt);
                }

                Color rc = s.BaseColor;
                rc.a = Utils.SkillVfxOpacityHelper.Apply((1f - t) * 0.85f);
                s.RingSr.color = rc;

                float shardTravel = s.MaxDiameter * 0.44f * easeOut;
                Color sc = s.ShardColor;
                sc.a = Utils.SkillVfxOpacityHelper.Apply((1f - t * t) * s.ShardColor.a);
                float shardScale = s.ReactionType == ElementalReactionType.Melt
                    ? Mathf.Lerp(0.65f, 1.35f, easeOut)
                    : Mathf.Lerp(1.15f, 0.35f, t);

                for (int k = 0; k < ShardsPerSlot; k++)
                {
                    Vector2 d = s.ShardDirs[k];
                    s.ShardTfs[k].localPosition = new Vector3(d.x * shardTravel, d.y * shardTravel, 0f);
                    s.ShardTfs[k].localScale = Vector3.one * shardScale;
                    s.ShardSrs[k].color = sc;
                }

                float punch = t < 0.18f ? Mathf.Lerp(1.38f, 1.0f, t / 0.18f) : 1.0f;
                s.LabelTf.localScale = Vector3.one * (s.BaseLabelScale * punch);
                s.LabelTf.localPosition = new Vector3(0f, 0.7f + t * 1.15f, 0f);
                Color lc = s.BaseColor;
                lc.a = t < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f);
                s.LabelTmp.color = lc;
            }
        }
    }
}
