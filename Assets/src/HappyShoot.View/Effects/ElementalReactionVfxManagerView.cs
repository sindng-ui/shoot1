using TMPro;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Zero-GC O(1) Pooled VFX & world callout manager for Elemental Reactions (Melt, Overload, Superconduct + Tag Resonance).
    /// </summary>
    public sealed class ElementalReactionVfxManagerView : MonoBehaviour
    {
        private sealed class ReactionBurstSlot
        {
            public GameObject Root;
            public Transform RootTf;
            public SpriteRenderer RingSr;
            public Transform RingTf;
            public TextMeshPro LabelTmp;
            public Transform LabelTf;
            public float Elapsed;
            public float Duration;
            public float MaxDiameter;
            public Color BaseColor;
        }

        private const int PoolSize = 24;
        private readonly PooledActiveList<ReactionBurstSlot> _pool = new PooledActiveList<ReactionBurstSlot>(PoolSize);
        private EventBus _eventBus;
        private Sprite _ringSprite;
        private TMP_FontAsset _font;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            _ringSprite = SpriteHelper.GetOrCreateWarningCircleSprite(64);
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
            ringSr.sprite = _ringSprite;
            SortingLayerHelper.ApplyLayer(ringSr, SortingLayerHelper.VfxProjectilesId, 28);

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
                LabelTmp = tmp,
                LabelTf = labelGo.transform
            };
        }

        private void OnReactionTriggered(ElementalReactionTriggeredEvent evt)
        {
            var slot = _pool.Acquire(recycleOldestWhenFull: true);
            if (slot == null) return;

            slot.Elapsed = 0f;
            slot.Duration = evt.IsTagResonance ? 0.85f : 0.65f;

            string text;
            Color col;
            float maxDiam;
            switch (evt.ReactionType)
            {
                case ElementalReactionType.Melt:
                    text = evt.IsTagResonance ? "공명 융해!" : "융해!";
                    col = DamageColorPalette.ReactionMelt;
                    maxDiam = 5.4f;
                    break;
                case ElementalReactionType.Overload:
                    text = evt.IsTagResonance ? "공명 과부하!" : "과부하!";
                    col = DamageColorPalette.ReactionOverload;
                    maxDiam = 7.0f;
                    break;
                default:
                    text = evt.IsTagResonance ? "공명 초전도!" : "초전도!";
                    col = DamageColorPalette.ReactionSuperconduct;
                    maxDiam = 6.2f;
                    break;
            }

            slot.BaseColor = col;
            slot.MaxDiameter = evt.IsTagResonance ? maxDiam * 1.18f : maxDiam;
            slot.RootTf.position = new Vector3(evt.Position.X, evt.Position.Y, -1.5f);
            slot.RingTf.localScale = Vector3.one * 0.4f;
            slot.RingSr.color = col;
            slot.LabelTf.localPosition = new Vector3(0f, 0.7f, 0f);
            slot.LabelTf.localScale = Vector3.one * (evt.IsTagResonance ? 1.25f : 1.0f);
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
            float dt = Time.deltaTime;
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
                float ringScale = Mathf.Lerp(0.4f, s.MaxDiameter, 1f - ((1f - t) * (1f - t)));
                s.RingTf.localScale = new Vector3(ringScale, ringScale, 1f);

                Color rc = s.BaseColor;
                rc.a = (1f - t) * 0.80f;
                s.RingSr.color = rc;

                s.LabelTf.localPosition = new Vector3(0f, 0.7f + t * 1.1f, 0f);
                Color lc = s.BaseColor;
                lc.a = t < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f);
                s.LabelTmp.color = lc;
            }
        }
    }
}
