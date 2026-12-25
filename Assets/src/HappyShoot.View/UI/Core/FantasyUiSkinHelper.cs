using UnityEngine;
using UnityEngine.UI;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Procedural GPU-only 9-Slice fantasy UI skin factory (Zero Blur, isReadable=false, mipChain=false).
    /// Generates chamfered beveled slate frames, ornate gold frames, rarity card borders,
    /// recessed bar housings, tactile buttons, and off-screen directional chevrons once and caches them.
    /// </summary>
    public static class FantasyUiSkinHelper
    {
        private static Sprite _panelSlate;
        private static Sprite _panelOrnateGold;
        private static Sprite _rarityCardFrame;
        private static Sprite _barTrackFrame;
        private static Sprite _buttonBevel;
        private static Sprite _directionalArrow;
        private static Sprite _indicatorBadge;

        public static Sprite PanelSlate => _panelSlate != null ? _panelSlate : (_panelSlate = BuildPanelSlate());
        public static Sprite PanelOrnateGold => _panelOrnateGold != null ? _panelOrnateGold : (_panelOrnateGold = BuildPanelOrnateGold());
        public static Sprite RarityCardFrame => _rarityCardFrame != null ? _rarityCardFrame : (_rarityCardFrame = BuildRarityCardFrame());
        public static Sprite BarTrackFrame => _barTrackFrame != null ? _barTrackFrame : (_barTrackFrame = BuildBarTrackFrame());
        public static Sprite ButtonBevel => _buttonBevel != null ? _buttonBevel : (_buttonBevel = BuildButtonBevel());
        public static Sprite DirectionalArrow => _directionalArrow != null ? _directionalArrow : (_directionalArrow = BuildDirectionalArrow());
        public static Sprite IndicatorBadge => _indicatorBadge != null ? _indicatorBadge : (_indicatorBadge = BuildIndicatorBadge());

        public static void ApplySlicedFrame(Image img, Sprite sprite, Color tint)
        {
            if (img == null) return;
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = tint;
        }

        public static void ApplySimple(Image img, Sprite sprite, Color tint)
        {
            if (img == null) return;
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.color = tint;
        }

        private static Sprite BuildPanelSlate()
        {
            const int s = 64;
            var pixels = new Color32[s * s];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outerEdge = new Color32(150, 166, 194, 255);
            Color32 bevelLight = new Color32(214, 224, 240, 255);
            Color32 innerShadow = new Color32(72, 82, 102, 255);
            Color32 bodyTop = new Color32(238, 242, 248, 255);
            Color32 bodyBot = new Color32(198, 206, 220, 255);
            Color32 rivet = new Color32(246, 232, 180, 255);

            for (int y = 0; y < s; y++)
            {
                float vt = y / (float)(s - 1);
                Color32 body = Color32.Lerp(bodyBot, bodyTop, vt);
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dy = Mathf.Min(y, s - 1 - y);
                    int edge = Mathf.Min(dx, dy);
                    int chamfer = dx + dy;

                    if (chamfer < 6)
                    {
                        pixels[y * s + x] = clear;
                        continue;
                    }

                    if (chamfer <= 7 || edge <= 1)
                    {
                        pixels[y * s + x] = outerEdge;
                    }
                    else if (chamfer == 8 || edge == 2)
                    {
                        pixels[y * s + x] = (y > s / 2) ? bevelLight : innerShadow;
                    }
                    else if (edge == 4 && dx >= 5 && dy >= 5)
                    {
                        pixels[y * s + x] = innerShadow;
                    }
                    else
                    {
                        pixels[y * s + x] = body;
                    }

                    // Corner rivets
                    if ((dx == 6 || dx == 7) && (dy == 6 || dy == 7))
                    {
                        pixels[y * s + x] = rivet;
                    }
                }
            }

            return CreateGpuSprite(pixels, s, s, new Vector4(18f, 18f, 18f, 18f));
        }

        private static Sprite BuildPanelOrnateGold()
        {
            const int s = 64;
            var pixels = new Color32[s * s];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 goldDark = new Color32(168, 122, 38, 255);
            Color32 goldBright = new Color32(255, 224, 118, 255);
            Color32 goldInner = new Color32(226, 178, 72, 255);
            Color32 darkInset = new Color32(58, 44, 34, 255);
            Color32 bodyTop = new Color32(240, 232, 218, 255);
            Color32 bodyBot = new Color32(196, 186, 174, 255);

            for (int y = 0; y < s; y++)
            {
                float vt = y / (float)(s - 1);
                Color32 body = Color32.Lerp(bodyBot, bodyTop, vt);
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dy = Mathf.Min(y, s - 1 - y);
                    int edge = Mathf.Min(dx, dy);
                    int chamfer = dx + dy;

                    if (chamfer < 6)
                    {
                        pixels[y * s + x] = clear;
                        continue;
                    }

                    if (chamfer == 6 || edge == 0)
                    {
                        pixels[y * s + x] = goldDark;
                    }
                    else if (chamfer <= 8 || edge == 1 || edge == 2)
                    {
                        pixels[y * s + x] = goldBright;
                    }
                    else if (edge == 3 || chamfer == 9)
                    {
                        pixels[y * s + x] = darkInset;
                    }
                    else if (edge == 5 && dx >= 6 && dy >= 6)
                    {
                        pixels[y * s + x] = goldInner;
                    }
                    else
                    {
                        pixels[y * s + x] = body;
                    }

                    // Ornate corner diamond accents
                    int cdx = Mathf.Abs(dx - 8);
                    int cdy = Mathf.Abs(dy - 8);
                    if (cdx + cdy <= 2)
                    {
                        pixels[y * s + x] = (cdx + cdy <= 1) ? goldBright : goldDark;
                    }
                }
            }

            return CreateGpuSprite(pixels, s, s, new Vector4(18f, 18f, 18f, 18f));
        }

        private static Sprite BuildRarityCardFrame()
        {
            const int s = 64;
            var pixels = new Color32[s * s];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outerRim = new Color32(255, 255, 255, 255);
            Color32 rimShade = new Color32(198, 206, 222, 255);
            Color32 groove = new Color32(96, 104, 122, 255);
            Color32 innerTop = new Color32(246, 248, 252, 255);
            Color32 innerBot = new Color32(204, 210, 224, 255);

            for (int y = 0; y < s; y++)
            {
                float vt = y / (float)(s - 1);
                Color32 body = Color32.Lerp(innerBot, innerTop, vt);
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dy = Mathf.Min(y, s - 1 - y);
                    int edge = Mathf.Min(dx, dy);
                    int chamfer = dx + dy;

                    if (chamfer < 5)
                    {
                        pixels[y * s + x] = clear;
                        continue;
                    }

                    if (chamfer <= 7 || edge <= 2)
                    {
                        pixels[y * s + x] = (y > s / 2) ? outerRim : rimShade;
                    }
                    else if (edge == 3 || chamfer == 8)
                    {
                        pixels[y * s + x] = groove;
                    }
                    else if (edge == 4 && dx >= 6 && dy >= 6)
                    {
                        pixels[y * s + x] = rimShade;
                    }
                    else
                    {
                        pixels[y * s + x] = body;
                    }

                    // Top corner gem notches
                    if (y > s - 14 && (dx >= 5 && dx <= 8) && (dy >= 5 && dy <= 8))
                    {
                        pixels[y * s + x] = outerRim;
                    }
                }
            }

            return CreateGpuSprite(pixels, s, s, new Vector4(18f, 18f, 18f, 18f));
        }

        private static Sprite BuildBarTrackFrame()
        {
            const int s = 64;
            var pixels = new Color32[s * s];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outerMetal = new Color32(198, 206, 222, 255);
            Color32 darkEdge = new Color32(78, 86, 102, 255);
            Color32 recessedTop = new Color32(142, 146, 158, 255);
            Color32 recessedBot = new Color32(190, 196, 208, 255);

            for (int y = 0; y < s; y++)
            {
                float vt = y / (float)(s - 1);
                Color32 body = Color32.Lerp(recessedBot, recessedTop, vt);
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dy = Mathf.Min(y, s - 1 - y);
                    int edge = Mathf.Min(dx, dy);
                    int chamfer = dx + dy;

                    if (chamfer < 3)
                    {
                        pixels[y * s + x] = clear;
                        continue;
                    }

                    if (edge <= 1 || chamfer <= 4)
                    {
                        pixels[y * s + x] = (y > s / 2) ? outerMetal : darkEdge;
                    }
                    else if (edge == 2)
                    {
                        pixels[y * s + x] = darkEdge;
                    }
                    else
                    {
                        pixels[y * s + x] = body;
                    }
                }
            }

            return CreateGpuSprite(pixels, s, s, new Vector4(10f, 8f, 10f, 8f));
        }

        private static Sprite BuildButtonBevel()
        {
            const int s = 64;
            var pixels = new Color32[s * s];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 rimHi = new Color32(255, 255, 255, 255);
            Color32 rimLo = new Color32(138, 142, 154, 255);
            Color32 topGlow = new Color32(252, 252, 255, 255);
            Color32 botShade = new Color32(182, 186, 198, 255);

            for (int y = 0; y < s; y++)
            {
                float vt = y / (float)(s - 1);
                Color32 fill = Color32.Lerp(botShade, topGlow, Mathf.Pow(vt, 0.7f));
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dy = Mathf.Min(y, s - 1 - y);
                    int edge = Mathf.Min(dx, dy);
                    int chamfer = dx + dy;

                    if (chamfer < 5)
                    {
                        pixels[y * s + x] = clear;
                        continue;
                    }

                    if (edge <= 1 || chamfer <= 6)
                    {
                        pixels[y * s + x] = (y >= s / 2) ? rimHi : rimLo;
                    }
                    else if (y >= s - 5 && edge >= 2)
                    {
                        pixels[y * s + x] = rimHi;
                    }
                    else if (y <= 4 && edge >= 2)
                    {
                        pixels[y * s + x] = rimLo;
                    }
                    else
                    {
                        pixels[y * s + x] = fill;
                    }
                }
            }

            return CreateGpuSprite(pixels, s, s, new Vector4(14f, 12f, 14f, 12f));
        }

        private static Sprite BuildDirectionalArrow()
        {
            const int s = 48;
            var pixels = new Color32[s * s];
            float half = (s - 1) * 0.5f;

            // Crisp beveled chevron pointing RIGHT (+X, 0 deg) so Atan2(dy, dx) rotates directly
            for (int y = 0; y < s; y++)
            {
                float ny = (y - half) / half; // -1..1
                float absY = Mathf.Abs(ny);
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - half) / half; // -1..1
                    float tipX = 0.88f - absY * 1.15f;
                    float backX = -0.35f - absY * 0.45f;
                    bool inside = nx <= tipX && nx >= backX && absY <= 0.82f;
                    if (!inside)
                    {
                        pixels[y * s + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float distEdge = Mathf.Min(tipX - nx, nx - backX);
                    bool isRim = distEdge < 0.14f || absY > 0.70f;
                    byte shade = isRim ? (byte)255 : (ny > 0f ? (byte)238 : (byte)200);
                    pixels[y * s + x] = new Color32(shade, shade, shade, 255);
                }
            }

            return CreateGpuSprite(pixels, s, s, Vector4.zero);
        }

        private static Sprite BuildIndicatorBadge()
        {
            const int s = 48;
            var pixels = new Color32[s * s];
            float half = (s - 1) * 0.5f;
            float outerR = half - 1.5f;
            float rimInnerR = outerR - 3.2f;

            for (int y = 0; y < s; y++)
            {
                float dy = y - half;
                for (int x = 0; x < s; x++)
                {
                    float dx = x - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > outerR + 0.8f)
                    {
                        pixels[y * s + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    byte alpha = r > outerR ? (byte)Mathf.Clamp(Mathf.RoundToInt((outerR + 0.8f - r) / 0.8f * 255f), 0, 255) : (byte)255;
                    if (r >= rimInnerR)
                    {
                        pixels[y * s + x] = new Color32(255, 255, 255, alpha);
                    }
                    else
                    {
                        byte core = (byte)Mathf.Clamp(Mathf.RoundToInt(42f + (1f - r / rimInnerR) * 28f), 32, 76);
                        pixels[y * s + x] = new Color32(core, (byte)(core + 4), (byte)(core + 14), 238);
                    }
                }
            }

            return CreateGpuSprite(pixels, s, s, Vector4.zero);
        }

        private static Sprite CreateGpuSprite(Color32[] pixels, int w, int h, Vector4 border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, border);
        }
    }
}
