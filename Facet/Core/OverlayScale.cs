using System;

namespace Facet
{
    /// Screen-space overlays use a geometric mean to match width and height equally.
    public static class OverlayScale
    {
        public const float Min = .5f, Max = 2f;
        public static float Normalize(float factor)
            => float.IsNaN(factor) || float.IsInfinity(factor) ? 1f : Math.Max(Min, Math.Min(Max, factor));

        public static float PixelsPerUnit(float width, float height, float referenceWidth, float referenceHeight, float factor)
        {
            if (width <= 0 || height <= 0 || referenceWidth <= 0 || referenceHeight <= 0) return 1f;
            return Normalize(factor) * (float)Math.Sqrt((width / referenceWidth) * (height / referenceHeight));
        }
    }
}
