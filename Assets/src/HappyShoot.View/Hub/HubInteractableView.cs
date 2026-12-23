using TMPro;
using UnityEngine;
using HappyShoot.Domain.Hub;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Clean, painterly facility view for Concept C World-Tree Sky Sanctuary.
    /// Uses a sleek translucent dark pill backdrop beneath the title, hides subtitle until player approaches,
    /// and tucks the '!' alert badge neatly to the top-right corner of the pill so roofs stay unobstructed.
    /// </summary>
    public sealed class HubInteractableView : MonoBehaviour
    {
        private HubFacilityDefinition _definition;
        private SpriteRenderer _mainSr;
        private SpriteRenderer _ringSr;
        private SpriteRenderer _pillBgSr;
        private SpriteRenderer _alertSr;
        private TextMeshPro _titleLabel;
        private TextMeshPro _subLabel;

        private bool _isHighlighted;
        private bool _isLocked;
        private bool _hasAlert;
        private float _animClock;
        private Vector3 _baseAlertLocalPos;

        public HubFacilityDefinition Definition => _definition;
        public SpriteRenderer MainRenderer => _mainSr;

        public void Initialize(
            HubFacilityDefinition def,
            Sprite mainSprite,
            Vector3 visualOffset,
            Vector3 visualScale,
            float labelY,
            float ringScaleX = 1.15f,
            float ringScaleY = 0.95f)
        {
            _definition = def;
            transform.position = new Vector3(def.Position.X, def.Position.Y, 0f);

            // 1. Subtle proximity ground ring
            var ringGo = new GameObject("HighlightRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, -0.14f, 0f);
            ringGo.transform.localScale = new Vector3(ringScaleX, ringScaleY, 1f);
            _ringSr = ringGo.AddComponent<SpriteRenderer>();
            _ringSr.sprite = HubFacilitySpriteFactory.GetInteractRingSprite();
            _ringSr.color = new Color(0.55f, 0.92f, 1.0f, 0.16f);
            SortingLayerHelper.ApplyLayer(_ringSr, SortingLayerHelper.GroundDecalId, 12);

            // 2. Main facility visual (Y-sorted on Actors layer)
            if (mainSprite != null)
            {
                var bodyGo = new GameObject("FacilitySprite");
                bodyGo.transform.SetParent(transform, false);
                bodyGo.transform.localPosition = visualOffset;
                bodyGo.transform.localScale = visualScale;
                _mainSr = bodyGo.AddComponent<SpriteRenderer>();
                _mainSr.sprite = mainSprite;
                SortingLayerHelper.ApplyActorYSort(_mainSr, def.Position.Y, subOffset: 0);
            }

            // 3. Sleek dark pill backdrop + compact title label (uncluttered!)
            float pillW = Mathf.Clamp(def.DisplayName.Length * 0.24f + 0.55f, 1.45f, 2.85f);
            var pillGo = new GameObject("LabelPillBg");
            pillGo.transform.SetParent(transform, false);
            pillGo.transform.localPosition = new Vector3(0f, labelY, 0f);
            pillGo.transform.localScale = new Vector3(pillW, 0.36f, 1f);
            _pillBgSr = pillGo.AddComponent<SpriteRenderer>();
            _pillBgSr.sprite = SpriteHelper.GetOrCreateSquareSprite();
            _pillBgSr.color = new Color(0.04f, 0.05f, 0.12f, 0.74f);
            SortingLayerHelper.ApplyLayer(_pillBgSr, SortingLayerHelper.WorldUiId, 48);

            var labelGo = new GameObject("TitleLabel");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, labelY, 0f);
            _titleLabel = labelGo.AddComponent<TextMeshPro>();
            _titleLabel.text = def.DisplayName;
            _titleLabel.fontSize = 2.2f;
            _titleLabel.fontStyle = FontStyles.Bold;
            _titleLabel.alignment = TextAlignmentOptions.Center;
            _titleLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _titleLabel.color = new Color(0.95f, 0.96f, 1.0f, 0.94f);
            _titleLabel.sortingLayerID = SortingLayerHelper.WorldUiId;
            _titleLabel.sortingOrder = 50;
            var krFont = FontHelper.GetKoreanTmpFont();
            if (krFont != null) _titleLabel.font = krFont;

            // Subtitle appears ONLY when player approaches (keeps village clean!)
            var subGo = new GameObject("SubLabel");
            subGo.transform.SetParent(transform, false);
            subGo.transform.localPosition = new Vector3(0f, labelY - 0.30f, 0f);
            _subLabel = subGo.AddComponent<TextMeshPro>();
            _subLabel.text = def.Subtitle;
            _subLabel.fontSize = 1.65f;
            _subLabel.alignment = TextAlignmentOptions.Center;
            _subLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _subLabel.color = new Color(0.84f, 0.92f, 1.0f, 0.92f);
            _subLabel.sortingLayerID = SortingLayerHelper.WorldUiId;
            _subLabel.sortingOrder = 50;
            if (krFont != null) _subLabel.font = krFont;
            subGo.SetActive(false);

            // 4. Compact '!' alert badge tucked neatly to upper-right of the label pill
            var alertGo = new GameObject("AlertBadge");
            alertGo.transform.SetParent(transform, false);
            _baseAlertLocalPos = new Vector3(pillW * 0.5f + 0.12f, labelY + 0.14f, 0f);
            alertGo.transform.localPosition = _baseAlertLocalPos;
            alertGo.transform.localScale = Vector3.one * 0.48f;
            _alertSr = alertGo.AddComponent<SpriteRenderer>();
            _alertSr.sprite = HubFacilitySpriteFactory.GetAlertBadgeSprite();
            SortingLayerHelper.ApplyLayer(_alertSr, SortingLayerHelper.WorldUiId, 55);
            alertGo.SetActive(false);
        }

        public void SetMainSprite(Sprite sprite)
        {
            if (_mainSr != null && sprite != null) _mainSr.sprite = sprite;
        }

        public void SetHighlighted(bool highlighted)
        {
            if (_isHighlighted == highlighted) return;
            _isHighlighted = highlighted;
            if (_titleLabel != null)
            {
                _titleLabel.color = highlighted
                    ? new Color(1.0f, 0.94f, 0.45f, 1.0f)
                    : (_isLocked ? new Color(0.64f, 0.68f, 0.78f, 0.82f) : new Color(0.95f, 0.96f, 1.0f, 0.94f));
            }
            if (_pillBgSr != null)
            {
                _pillBgSr.color = highlighted
                    ? new Color(0.14f, 0.10f, 0.28f, 0.92f)
                    : new Color(0.04f, 0.05f, 0.12f, 0.74f);
            }
            if (_subLabel != null)
            {
                _subLabel.gameObject.SetActive(highlighted);
            }
        }

        public void SetLockedState(bool locked)
        {
            _isLocked = locked;
            if (_mainSr != null)
            {
                _mainSr.color = locked ? new Color(0.58f, 0.62f, 0.74f, 0.92f) : Color.white;
            }
            if (_subLabel != null && _definition != null)
            {
                _subLabel.text = locked ? "3보스 클리어 시 개방" : _definition.Subtitle;
                _subLabel.color = locked ? new Color(1.0f, 0.72f, 0.46f, 0.95f) : new Color(0.84f, 0.92f, 1.0f, 0.92f);
            }
        }

        public void SetAlertVisible(bool visible)
        {
            _hasAlert = visible && !_isLocked;
            if (_alertSr != null && _alertSr.gameObject.activeSelf != _hasAlert)
            {
                _alertSr.gameObject.SetActive(_hasAlert);
            }
        }

        private void Update()
        {
            _animClock += Time.deltaTime;

            if (_ringSr != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(_animClock * (_isHighlighted ? 5.2f : 2.1f));
                float alpha = _isHighlighted ? (0.58f + pulse * 0.34f) : (0.10f + pulse * 0.06f);
                _ringSr.color = _isHighlighted
                    ? new Color(1.0f, 0.90f, 0.42f, alpha)
                    : new Color(0.52f, 0.88f, 1.0f, alpha);
            }

            if (_hasAlert && _alertSr != null)
            {
                float bob = Mathf.Sin(_animClock * 4.5f) * 0.08f;
                _alertSr.transform.localPosition = new Vector3(_baseAlertLocalPos.x, _baseAlertLocalPos.y + bob, 0f);
            }
        }
    }
}
