using UnityEngine;

namespace HappyShoot.View.Companion
{
    /// <summary>
    /// Lightweight overhead speech bubble billboard for companions during tactical order changes.
    /// Uses TextMesh and a procedural rounded-rect backdrop for 0-GC, instant feedback without canvas overhead.
    /// Strictly under 200 lines.
    /// </summary>
    public class CompanionSpeechBubbleView : MonoBehaviour
    {
        private TextMesh _textMesh;
        private MeshRenderer _meshRenderer;
        private SpriteRenderer _bubbleBackdrop;
        private Transform _rootTransform;

        private float _displayTimer = 0f;
        private float _totalDuration = 1.8f;
        private bool _isShowing = false;
        private Color _textColor = Color.white;
        private Color _bubbleColor = new Color(0.08f, 0.10f, 0.15f, 0.90f);

        private static Sprite _sharedBackdropSprite;

        public void Initialize(Transform companionTransform)
        {
            _rootTransform = transform;
            _rootTransform.SetParent(companionTransform, false);
            _rootTransform.localPosition = new Vector3(0f, 1.25f, 0f);

            CreateBackdrop();
            CreateTextMesh();

            gameObject.SetActive(false);
        }

        private void CreateBackdrop()
        {
            var backdropGo = new GameObject("Backdrop");
            backdropGo.transform.SetParent(_rootTransform, false);
            backdropGo.transform.localPosition = Vector3.zero;

            _bubbleBackdrop = backdropGo.AddComponent<SpriteRenderer>();
            _bubbleBackdrop.sprite = GetOrCreateBackdropSprite();
            _bubbleBackdrop.color = _bubbleColor;
            Utils.SortingLayerHelper.ApplyLayer(_bubbleBackdrop, Utils.SortingLayerHelper.WorldUiId, 60);
        }

        private void CreateTextMesh()
        {
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(_rootTransform, false);
            textGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);

            _textMesh = textGo.AddComponent<TextMesh>();
            _meshRenderer = textGo.GetComponent<MeshRenderer>();

            _textMesh.alignment = TextAlignment.Center;
            _textMesh.anchor = TextAnchor.MiddleCenter;
            _textMesh.fontSize = 28;
            _textMesh.characterSize = 0.065f;
            _textMesh.color = Color.white;

            var defaultFont = HappyShoot.View.Utils.FontHelper.GetKoreanFont();
            if (defaultFont != null)
            {
                _textMesh.font = defaultFont;
                _meshRenderer.sharedMaterial = defaultFont.material;
            }

            if (_meshRenderer != null)
            {
                Utils.SortingLayerHelper.ApplyLayer(_meshRenderer, Utils.SortingLayerHelper.WorldUiId, 62);
            }
        }

        public void ShowMessage(string message, Color themeColor)
        {
            if (_textMesh == null) return;

            gameObject.SetActive(true);
            _textMesh.text = message;
            _textColor = themeColor;
            _textMesh.color = themeColor;

            // Fit backdrop to text length
            float width = Mathf.Max(1.4f, message.Length * 0.15f + 0.35f);
            float height = 0.45f;
            if (_bubbleBackdrop != null)
            {
                _bubbleBackdrop.transform.localScale = new Vector3(width, height, 1f);
                _bubbleBackdrop.color = new Color(0.06f, 0.08f, 0.12f, 0.92f);
            }

            _displayTimer = _totalDuration;
            _isShowing = true;
            _rootTransform.localScale = Vector3.zero;
        }

        private void Update()
        {
            if (!_isShowing) return;

            float dt = Time.deltaTime;
            _displayTimer -= dt;

            if (_displayTimer <= 0f)
            {
                _isShowing = false;
                gameObject.SetActive(false);
                return;
            }

            float elapsed = _totalDuration - _displayTimer;

            // 1. Pop-in Punch Scale (0.0s -> 0.15s)
            if (elapsed < 0.15f)
            {
                float t = elapsed / 0.15f;
                float scale = Mathf.Sin(t * Mathf.PI * 0.5f) * 1.15f;
                _rootTransform.localScale = Vector3.one * scale;
            }
            else if (elapsed < 0.25f)
            {
                float t = (elapsed - 0.15f) / 0.10f;
                float scale = Mathf.Lerp(1.15f, 1.0f, t);
                _rootTransform.localScale = Vector3.one * scale;
            }
            else if (_displayTimer < 0.30f)
            {
                // 2. Smooth Fade-Out (Last 0.3s)
                float alpha = _displayTimer / 0.30f;
                if (_textMesh != null)
                {
                    Color tc = _textColor;
                    tc.a = alpha;
                    _textMesh.color = tc;
                }
                if (_bubbleBackdrop != null)
                {
                    Color bc = _bubbleColor;
                    bc.a = alpha * 0.90f;
                    _bubbleBackdrop.color = bc;
                }
            }
            else
            {
                _rootTransform.localScale = Vector3.one;
            }
        }

        private static Sprite GetOrCreateBackdropSprite()
        {
            if (_sharedBackdropSprite != null) return _sharedBackdropSprite;

            const int w = 32;
            const int h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var colors = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int index = y * w + x;
                    // Soft rounded corner pill shape
                    float cornerRadius = 3.5f;
                    float dx = (x < cornerRadius) ? (cornerRadius - x) : (x > w - 1 - cornerRadius) ? (x - (w - 1 - cornerRadius)) : 0f;
                    float dy = (y < cornerRadius) ? (cornerRadius - y) : (y > h - 1 - cornerRadius) ? (y - (h - 1 - cornerRadius)) : 0f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist > cornerRadius)
                    {
                        colors[index] = new Color32(0, 0, 0, 0);
                    }
                    else
                    {
                        // Border accent
                        bool isBorder = (dist >= cornerRadius - 1.2f) || x == 0 || x == w - 1 || y == 0 || y == h - 1;
                        colors[index] = isBorder
                            ? new Color32(100, 180, 255, 230) // Cyan accent border
                            : new Color32(20, 24, 34, 240);    // Dark slate fill
                    }
                }
            }

            tex.SetPixels32(colors);
            tex.Apply();

            _sharedBackdropSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32);
            return _sharedBackdropSprite;
        }
    }
}
