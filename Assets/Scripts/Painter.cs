using UnityEngine;

namespace NaiwaJump
{
    /// <summary>
    /// 用「距離函數」在記憶體裡畫出有抗鋸齒的圖形，再做成 Sprite。
    /// 座標系跟網頁版 canvas 一樣：x 往右、y 往下，單位是「畫面像素」。
    /// </summary>
    public class Painter
    {
        public delegate float Sdf(float x, float y);

        readonly int w, h;
        readonly float scale, ox, oy;
        readonly Color[] px;

        /// <param name="width">貼圖寬（像素）</param>
        /// <param name="height">貼圖高（像素）</param>
        /// <param name="scale">每個畫面單位對應幾個貼圖像素</param>
        /// <param name="originX">貼圖左上角對應的畫面 x</param>
        /// <param name="originY">貼圖左上角對應的畫面 y</param>
        public Painter(int width, int height, float scale, float originX, float originY)
        {
            w = width; h = height; this.scale = scale; ox = originX; oy = originY;
            px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(1, 1, 1, 0);
        }

        public void Fill(Sdf sdf, Color c)
        {
            for (int j = 0; j < h; j++)
            {
                float cy = oy + (j + 0.5f) / scale;
                for (int i = 0; i < w; i++)
                {
                    float cx = ox + (i + 0.5f) / scale;
                    float d = sdf(cx, cy) * scale;
                    if (d >= 0.5f) continue;
                    float a = Mathf.Clamp01(0.5f - d) * c.a;
                    if (a <= 0f) continue;
                    int k = (h - 1 - j) * w + i; // Unity 貼圖第 0 列在最下面
                    Color d0 = px[k];
                    float outA = a + d0.a * (1 - a);
                    if (outA <= 0f) continue;
                    px[k] = new Color(
                        (c.r * a + d0.r * d0.a * (1 - a)) / outA,
                        (c.g * a + d0.g * d0.a * (1 - a)) / outA,
                        (c.b * a + d0.b * d0.a * (1 - a)) / outA,
                        outA);
                }
            }
        }

        public Texture2D ToTexture()
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <param name="pivotX">以畫面座標指定的支點 x</param>
        /// <param name="pivotY">以畫面座標指定的支點 y</param>
        public Sprite ToSprite(float pivotX, float pivotY, float worldUnitsPerScreenPx = 0.01f)
        {
            var t = ToTexture();
            var pivot = new Vector2((pivotX - ox) * scale / w, 1f - (pivotY - oy) * scale / h);
            return Sprite.Create(t, new Rect(0, 0, w, h), pivot, scale / worldUnitsPerScreenPx);
        }

        // ---------- 距離函數 ----------
        public static float Circle(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        public static float Ellipse(float x, float y, float cx, float cy, float rx, float ry, float rot = 0f)
        {
            float dx = x - cx, dy = y - cy;
            if (rot != 0f)
            {
                float c = Mathf.Cos(-rot), s = Mathf.Sin(-rot);
                float nx = dx * c - dy * s, ny = dx * s + dy * c;
                dx = nx; dy = ny;
            }
            float k = Mathf.Sqrt((dx / rx) * (dx / rx) + (dy / ry) * (dy / ry));
            return (k - 1f) * Mathf.Min(rx, ry);
        }

        /// <summary>左上角 (x0,y0)、寬 bw、高 bh、圓角 r 的方塊</summary>
        public static float Box(float x, float y, float x0, float y0, float bw, float bh, float r = 0f)
        {
            float hw = bw / 2f, hh = bh / 2f;
            float dx = Mathf.Abs(x - (x0 + hw)) - (hw - r);
            float dy = Mathf.Abs(y - (y0 + hh)) - (hh - r);
            float ox2 = Mathf.Max(dx, 0f), oy2 = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ox2 * ox2 + oy2 * oy2) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        }

        public static float Segment(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float t = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay + 1e-6f));
            float dx = pax - bax * t, dy = pay - bay * t;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        /// <summary>二次貝茲曲線（用多段線段近似）</summary>
        public static float Curve(float x, float y, float ax, float ay, float cx, float cy, float bx, float by, float r)
        {
            float best = float.MaxValue;
            float px0 = ax, py0 = ay;
            const int N = 10;
            for (int i = 1; i <= N; i++)
            {
                float t = i / (float)N, u = 1 - t;
                float px1 = u * u * ax + 2 * u * t * cx + t * t * bx;
                float py1 = u * u * ay + 2 * u * t * cy + t * t * by;
                best = Mathf.Min(best, Segment(x, y, px0, py0, px1, py1, r));
                px0 = px1; py0 = py1;
            }
            return best;
        }

        public static Color Hex(string hex, float a = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = a;
            return c;
        }
    }
}
