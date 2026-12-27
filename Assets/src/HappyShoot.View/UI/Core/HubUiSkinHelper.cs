using UnityEngine;
using UnityEngine.UI;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Procedural GPU-only 9-Slice fantasy UI skin factory dedicated to the Playable Hub Sanctuary
    /// (Zero Blur, isReadable=false, mipChain=false).
    /// Provides royal chamfered banners, starlit gem capsules, crystal bevel buttons, and ornate double-gold modal frames.
    /// </summary>
    public static class HubUiSkinHelper
    {
        private static Sprite _royalHeaderBanner;
        private static Sprite _gemCapsuleFrame;
        private static Sprite _crystalPillButton;
        private static Sprite _ornateModalFrame;

        public static Sprite RoyalHeaderBanner => _royalHeaderBanner != null ? _royalHeaderBanner : (_royalHeaderBanner = BuildRoyalHeaderBanner());
        public static Sprite GemCapsuleFrame => _gemCapsuleFrame != null ? _gemCapsuleFrame : (_gemCapsuleFrame = BuildGemCapsuleFrame());
        public static Sprite CrystalPillButton => _crystalPillButton != null ? _crystalPillButton : (_crystalPillButton = BuildCrystalPillButton());
        public static Sprite OrnateModalFrame => _ornateModalFrame != null ? _ornateModalFrame : (_ornateModalFrame = BuildOrnateModalFrame());

        public static void ApplySliced(Image img, Sprite sprite, Color tint)
        {
            if (img == null) return;
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = tint;
        }

        private static Sprite BuildRoyalHeaderBanner()
        {
            const int w = 96;
            const int h = 64;
            var pixels = new Color32[w * h];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 goldDark = new Color32(158, 114, 40, 255);
            Color32 goldBright = new Color32(255, 224, 130, 255);
            Color32 goldMid = new Color32(218, 174, 80, 255);
            Color32 innerShadow = new Color32(52, 46, 74, 255);
            Color32 bodyTop = new Color32(236, 234, 250, 255);
            Color32 bodyBot = new Color32(174, 176, 204, 255);

            for (int y = 0; y < h; y++)
            {
                float vt = y / (float)(h - 1);
                Color32 body = Color32.Lerp(bodyBot, bodyTop, vt);
                int dy = Mathf.Min(y, h - 1 - y);

                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int edge = Mathf.Min(dx, dy);
                    // Tapered royal ribbon corners
                    int chamfer = dx + dy;
                    if (chamfer < 10)
                    {
                        pixels[y * w + x] = clear;
                        continue;
                    }

                    if (chamfer == 10 || edge == 0)
                    {
                        pixels[y * w + x] = goldDark;
                    }
                    else if (chamfer <= 12 || edge == 1 || edge == 2)
                    {
                        pixels[y * w + x] = (y > h / 2) ? goldBright : goldMid;
                    }
                    else if (chamfer == 13 || edge == 3)
                    {
                        pixels[y * w + x] = innerShadow;
                    }
                    else if (edge == 5 && dx >= 8 && dy >= 5)
                    {
                        pixels[y * w + x] = goldMid;
                    }
                    else
                    {
                        pixels[y * w + x] = body;
                    }

                    // Corner diamond filigree gem
                    int gdx = Mathf.Abs(dx - 11);
                    int gdy = Mathf.Abs(dy - 9);
                    if (gdx + gdy <= 2)
                    {
                        pixels[y * w + x] = (gdx + gdy <= 1) ? goldBright : goldDark;
                    }
                }
            }

            return CreateGpuSprite(pixels, w, h, new Vector4(24f, 16f, 24f, 16f));
        }

        private static Sprite BuildGemCapsuleFrame()
        {
            const int s = 64;
            var pixels = new Color32[s * s];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 rimOuter = new Color32(142, 152, 184, 255);
            Color32 rimGold = new Color32(236, 212, 146, 255);
            Color32 groove = new Color32(58, 64, 88, 255);
            Color32 topFill = new Color32(236, 240, 250, 255);
            Color32 botFill = new Color32(184, 192, 214, 255);

            for (int y = 0; y < s; y++)
            {
                float vt = y / (float)(s - 1);
                Color32 fill = Color32.Lerp(botFill, topFill, vt);
                int dy = Mathf.Min(y, s - 1 - y);
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int edge = Mathf.Min(dx, dy);
                    int chamfer = dx + dy;
                    if (chamfer < 8)
                    {
                        pixels[y * s + x] = clear;
                        continue;
                    }

                    if (chamfer == 8 || edge == 0)
                    {
                        pixels[y * s + x] = rimOuter;
                    }
                    else if (chamfer <= 10 || edge == 1)
                    {
                        pixels[y * s + x] = (y > s / 2) ? rimGold : rimOuter;
                    }
                    else if (edge == 2 || chamfer == 11)
                    {
                        pixels[y * s + x] = groove;
                    }
                    else
                    {
                        pixels[y * s + x] = fill;
                    }
                }
            }

            return CreateGpuSprite(pixels, s, s, new Vector4(18f, 14f, 18f, 14f));
        }

        private static Sprite BuildCrystalPillButton()
        {
            const int s = 64;
            var pixels = new Color32[s * s];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 rimHi = new Color32(255, 246, 212, 255);
            Color32 rimLo = new Color32(128, 134, 158, 255);
            Color32 sheen = new Color32(252, 252, 255, 255);
            Color32 bodyTop = new Color32(242, 244, 252, 255);
            Color32 bodyBot = new Color32(178, 184, 204, 255);
            Color32 rivet = new Color32(255, 232, 160, 255);

            for (int y = 0; y < s; y++)
            {
                float vt = y / (float)(s - 1);
                Color32 fill = Color32.Lerp(bodyBot, bodyTop, Mathf.Pow(vt, 0.72f));
                int dy = Mathf.Min(y, s - 1 - y);
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int edge = Mathf.Min(dx, dy);
                    int chamfer = dx + dy;
                    if (chamfer < 6)
                    {
                        pixels[y * s + x] = clear;
                        continue;
                    }

                    if (chamfer <= 7 || edge <= 1)
                    {
                        pixels[y * s + x] = (y >= s / 2) ? rimHi : rimLo;
                    }
                    else if (y >= s - 5 && edge >= 2)
                    {
                        pixels[y * s + x] = sheen;
                    }
                    else if (y <= 4 && edge >= 2)
                    {
                        pixels[y * s + x] = rimLo;
                    }
                    else
                    {
                        pixels[y * s + x] = fill;
                    }

                    if ((dx == 7 || dx == 8) && (dy == 7 || dy == 8))
                    {
                        pixels[y * s + x] = rivet;
                    }
                }
            }

            return CreateGpuSprite(pixels, s, s, new Vector4(16f, 14f, 16f, 14f));
        }

        private static Sprite BuildOrnateModalFrame()
        {
            const int s = 96;
            var pixels = new Color32[s * s];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 goldDark = new Color32(150, 108, 36, 255);
            Color32 goldBright = new Color32(255, 226, 128, 255);
            Color32 goldInner = new Color32(216, 172, 76, 255);
            Color32 darkGroove = new Color32(46, 42, 64, 255);
            Color32 bodyTop = new Color32(240, 238, 248, 255);
            Color32 bodyBot = new Color32(188, 186, 206, 255);

            for (int y = 0; y < s; y++)
            {
                float vt = y / (float)(s - 1);
                Color32 body = Color32.Lerp(bodyBot, bodyTop, vt);
                int dy = Mathf.Min(y, s - 1 - y);
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int edge = Mathf.Min(dx, dy);
                    int chamfer = dx + dy;
                    if (chamfer < 10)
                    {
                        pixels[y * s + x] = clear;
                        continue;
                    }

                    if (chamfer == 10 || edge == 0)
                    {
                        pixels[y * s + x] = goldDark;
                    }
                    else if (chamfer <= 12 || edge == 1 || edge == 2)
                    {
                        pixels[y * s + x] = (y > s / 2) ? goldBright : goldInner;
                    }
                    else if (edge == 3 || edge == 4 || chamfer <= 14)
                    {
                        pixels[y * s + x] = darkGroove;
                    }
                    else if (edge == 6 && dx >= 10 && dy >= 10)
                    {
                        pixels[y * s + x] = goldInner;
                    }
                    else
                    {
                        pixels[y * s + x] = body;
                    }

                    // Ornate corner diamond medallion
                    int cdx = Mathf.Abs(dx - 12);
                    int cdy = Mathf.Abs(dy - 12);
                    if (cdx + cdy <= 3)
                    {
                        pixels[y * s + x] = (cdx + cdy <= 1) ? goldBright : (cdx + cdy == 2 ? goldInner : goldDark);
                    }
                }
            }

            return CreateGpuSprite(pixels, s, s, new Vector4(24f, 24f, 24f, 24f));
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
