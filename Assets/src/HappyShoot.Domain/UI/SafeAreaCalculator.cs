using System;

namespace HappyShoot.Domain.UI
{
    public enum SafeAreaSimPreset
    {
        None = 0,
        NotchLandscape = 1,
        PunchHoleLandscape = 2
    }

    public readonly struct SafeAreaRect
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Width;
        public readonly float Height;

        public SafeAreaRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }
    }

    public readonly struct SafeAreaAnchors
    {
        public readonly float MinX;
        public readonly float MinY;
        public readonly float MaxX;
        public readonly float MaxY;

        public static readonly SafeAreaAnchors FullScreen = new SafeAreaAnchors(0f, 0f, 1f, 1f);

        public SafeAreaAnchors(float minX, float minY, float maxX, float maxY)
        {
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
        }
    }

    /// <summary>
    /// Pure C# SafeArea normalized anchor calculator and device notch simulator.
    /// Zero UnityEngine dependencies so edge cases can be exhaustively NUnit-tested.
    /// </summary>
    public static class SafeAreaCalculator
    {
        public static SafeAreaAnchors ComputeNormalizedAnchors(
            float safeX,
            float safeY,
            float safeWidth,
            float safeHeight,
            int screenWidth,
            int screenHeight)
        {
            if (screenWidth <= 0 || screenHeight <= 0)
            {
                return SafeAreaAnchors.FullScreen;
            }

            if (float.IsNaN(safeX) || float.IsNaN(safeY) || float.IsNaN(safeWidth) || float.IsNaN(safeHeight)
                || float.IsInfinity(safeX) || float.IsInfinity(safeY) || float.IsInfinity(safeWidth) || float.IsInfinity(safeHeight)
                || safeWidth <= 0f || safeHeight <= 0f)
            {
                return SafeAreaAnchors.FullScreen;
            }

            float invW = 1f / screenWidth;
            float invH = 1f / screenHeight;

            float minX = Clamp01(safeX * invW);
            float minY = Clamp01(safeY * invH);
            float maxX = Clamp01((safeX + safeWidth) * invW);
            float maxY = Clamp01((safeY + safeHeight) * invH);

            if (maxX <= minX || maxY <= minY)
            {
                return SafeAreaAnchors.FullScreen;
            }

            return new SafeAreaAnchors(minX, minY, maxX, maxY);
        }

        public static SafeAreaRect ComputeSimulatedRect(int screenWidth, int screenHeight, SafeAreaSimPreset preset)
        {
            if (screenWidth <= 0 || screenHeight <= 0 || preset == SafeAreaSimPreset.None)
            {
                return new SafeAreaRect(0f, 0f, Math.Max(0, screenWidth), Math.Max(0, screenHeight));
            }

            switch (preset)
            {
                case SafeAreaSimPreset.NotchLandscape:
                {
                    // iPhone 15 Pro landscape style symmetric horizontal notch + bottom home indicator
                    float sideInset = screenWidth * 0.048f;
                    float bottomInset = screenHeight * 0.042f;
                    return new SafeAreaRect(
                        sideInset,
                        bottomInset,
                        Math.Max(1f, screenWidth - sideInset * 2f),
                        Math.Max(1f, screenHeight - bottomInset));
                }
                case SafeAreaSimPreset.PunchHoleLandscape:
                {
                    // Android punch-hole left camera cutout + slim gesture bar
                    float leftInset = screenWidth * 0.036f;
                    float rightInset = screenWidth * 0.012f;
                    float bottomInset = screenHeight * 0.028f;
                    return new SafeAreaRect(
                        leftInset,
                        bottomInset,
                        Math.Max(1f, screenWidth - leftInset - rightInset),
                        Math.Max(1f, screenHeight - bottomInset));
                }
                default:
                    return new SafeAreaRect(0f, 0f, screenWidth, screenHeight);
            }
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
