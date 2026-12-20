using UnityEngine;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// Renders the rotating, pulsing 5m guardian aura circle on the ground beneath the Arcane Core.
    /// Compressed vertically (0.65x) to match HappyShoot's 2.5D perspective.
    /// Strictly modular and under 200 lines.
    /// </summary>
    public class ArcaneCoreAuraRingView : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _baseAlpha = 0.55f;
        private float _rotationSpeed = -15.0f; // Slow majestic clockwise rotation
        private bool _isPlayerInside;

        private void Awake()
        {
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = ArcaneCoreSpriteFactory.GetOrCreateAuraRingSprite();
            SortingLayerHelper.ApplyLayer(_sr, SortingLayerHelper.GroundDecalId, -5);
            _sr.color = new Color(1f, 1f, 1f, _baseAlpha);

            // Scale to match 10m diameter (5m radius) with 2.5D perspective
            transform.localScale = new Vector3(1.0f, 0.65f, 1.0f);
        }

        private void Update()
        {
            // Smooth rotation
            transform.Rotate(0f, 0f, _rotationSpeed * Time.deltaTime);

            // Gentle breathing alpha pulse
            float pulse = Mathf.Sin(Time.time * 2.2f) * 0.08f;
            float targetAlpha = _baseAlpha + pulse + (_isPlayerInside ? 0.20f : 0f);

            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 6f);
                _sr.color = c;
            }
        }

        /// <summary>
        /// Updates visual intensity when player or companions enter/leave the protective zone.
        /// </summary>
        public void SetPlayerInside(bool inside)
        {
            _isPlayerInside = inside;
        }
    }
}
