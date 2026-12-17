using UnityEngine;

namespace NaiwaJump
{
    /// <summary>遊戲裡所有圖片都在這裡用程式畫出來，不需要外部美術檔。</summary>
    public static class Art
    {
        public static Sprite FrogNormal, FrogBlink, FrogScared, FrogJump;
        public static Sprite CloudNormal, CloudMoving, CloudFragile, CloudGoal;
        public static Sprite Fly, Flag, Dot, BgPuff, Sky;
        public static Texture2D SkyTex;
        public static Texture2D RoundWhite, RoundOrange, RoundOrangeDown, RoundSel, RoundDark, RoundGlass, Pixel;

        public const float CloudBaseW = 80f;
        public const float GoalW = 380f;

        static bool ready;

        public static void Build()
        {
            if (ready) return;
            ready = true;

            FrogNormal = Frog(false, false, false);
            FrogBlink = Frog(true, false, false);
            FrogScared = Frog(false, true, false);
            FrogJump = Frog(false, false, true);

            CloudNormal = Cloud(CloudBaseW, Painter.Hex("#ffffff"), Painter.Hex("#d9e6f7"), false);
            CloudMoving = Cloud(CloudBaseW, Painter.Hex("#e8f6ff"), Painter.Hex("#9fd2f2"), false);
            CloudFragile = Cloud(CloudBaseW, Painter.Hex("#c9cfdb"), Painter.Hex("#959db0"), true);
            CloudGoal = Cloud(GoalW, Painter.Hex("#ffe58a"), Painter.Hex("#e0b23c"), false, 1.5f);

            Fly = MakeFly();
            Flag = MakeFlag();
            Dot = MakeDot();
            BgPuff = MakePuff();

            SkyTex = new Texture2D(1, 2, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Sky = Sprite.Create(SkyTex, new Rect(0, 0, 1, 2), new Vector2(0.5f, 0.5f), 1f);

            RoundWhite = Rounded(Painter.Hex("#ffffff", 0.94f));
            RoundOrange = Rounded(Painter.Hex("#f6943f"));
            RoundOrangeDown = Rounded(Painter.Hex("#d9772a"));
            RoundSel = RoundedBorder(Painter.Hex("#fff4e8"), Painter.Hex("#f29b4a"));
            RoundDark = Rounded(Painter.Hex("#eef3ff"));
            RoundGlass = Rounded(new Color(1, 1, 1, 0.6f));
            Pixel = new Texture2D(1, 1);
            Pixel.SetPixel(0, 0, Color.white);
            Pixel.Apply();
        }

        // ---------- 奶蛙 ----------
        static Sprite Frog(bool blink, bool scared, bool jump)
        {
            // 畫面範圍 x:-28..28, y:-60..4，放大 2 倍
            var p = new Painter(112, 128, 2f, -28f, -60f);
            Color Y = Painter.Hex("#f7cf3c"), YD = Painter.Hex("#dba91c"), BL = Painter.Hex("#fff2c4");
            Color LINE = Painter.Hex("#6b4a10"), INK = Painter.Hex("#2a2a2a");

            float fy = jump ? 3f : 0f;
            // 腳
            p.Fill((x, y) => Mathf.Min(
                Painter.Ellipse(x, y, -9, -2 + fy, 8, 3.5f, -0.15f),
                Painter.Ellipse(x, y, 9, -2 + fy, 8, 3.5f, 0.15f)), YD);
            p.Fill((x, y) => Mathf.Min(
                Painter.Box(x, y, -11, -10, 6, 9 + fy, 2),
                Painter.Box(x, y, 5, -10, 6, 9 + fy, 2)), Y);
            // 圓胖身體（洋梨形）
            p.Fill((x, y) => Mathf.Min(
                Painter.Ellipse(x, y, 0, -17, 18, 13),
                Painter.Ellipse(x, y, 0, -33, 14.5f, 15)), Y);
            // 陰影
            p.Fill((x, y) => Painter.Ellipse(x, y, -10, -18, 5, 11, 0.1f), new Color(0.78f, 0.55f, 0f, 0.18f));
            // 肚子
            p.Fill((x, y) => Painter.Ellipse(x, y, 2, -18, 10, 11), BL);
            // 小手
            float hy = jump ? -8f : 0f;
            p.Fill((x, y) => Mathf.Min(
                Painter.Ellipse(x, y, -14, -23 + hy, 3.5f, 5.5f, 0.6f),
                Painter.Ellipse(x, y, 16, -23 + hy, 3.5f, 5.5f, -0.6f)), YD);
            // 頭頂眼睛凸起
            p.Fill((x, y) => Mathf.Min(
                Painter.Circle(x, y, -3, -48, 6),
                Painter.Circle(x, y, 8, -47, 6)), Y);
            p.Fill((x, y) => Mathf.Min(
                Painter.Circle(x, y, -3, -49, 4.2f),
                Painter.Circle(x, y, 8, -48, 4.2f)), Color.white);
            if (blink)
            {
                p.Fill((x, y) => Mathf.Min(
                    Painter.Segment(x, y, -6, -49, 0, -49, 0.9f),
                    Painter.Segment(x, y, 5, -48, 11, -48, 0.9f)), LINE);
            }
            else
            {
                float pr = scared ? 1.3f : 2.4f;
                p.Fill((x, y) => Mathf.Min(
                    Painter.Circle(x, y, -1.8f, -49, pr),
                    Painter.Circle(x, y, 9.2f, -48, pr)), INK);
                if (!scared)
                    p.Fill((x, y) => Mathf.Min(
                        Painter.Circle(x, y, -1, -50, 0.9f),
                        Painter.Circle(x, y, 10, -49, 0.9f)), Color.white);
            }
            // 嘴巴
            if (scared)
                p.Fill((x, y) => Mathf.Abs(Painter.Ellipse(x, y, 6, -37, 2.5f, 3f)) - 0.7f, LINE);
            else
                p.Fill((x, y) => Painter.Curve(x, y, -1, -39, 6, -34, 14, -39, 0.75f), LINE);
            // 腮紅
            p.Fill((x, y) => Mathf.Min(
                Painter.Circle(x, y, -5, -38, 2.4f),
                Painter.Circle(x, y, 15, -38, 2.4f)), new Color(1f, 0.55f, 0.47f, 0.4f));

            return p.ToSprite(0f, 0f);
        }

        // ---------- 雲朵 ----------
        static float Blob(float x, float y, float w)
        {
            const float h = 14f;
            float d = Painter.Circle(x, y, h * .8f, 0, h * .8f);
            d = Mathf.Min(d, Painter.Circle(x, y, w * .35f, -h * .45f, h * .95f));
            d = Mathf.Min(d, Painter.Circle(x, y, w * .65f, -h * .5f, h * .9f));
            d = Mathf.Min(d, Painter.Circle(x, y, w - h * .8f, 0, h * .8f));
            d = Mathf.Min(d, Painter.Box(x, y, h * .8f, -h * .2f, w - h * 1.6f, h));
            d = Mathf.Min(d, Painter.Circle(x, y, h * .8f, h * .2f, h * .6f));
            d = Mathf.Min(d, Painter.Circle(x, y, w - h * .8f, h * .2f, h * .6f));
            return d;
        }

        static Sprite Cloud(float w, Color main, Color shade, bool cracks, float scale = 2f)
        {
            int tw = Mathf.CeilToInt((w + 4) * scale), th = Mathf.CeilToInt(42 * scale);
            var p = new Painter(tw, th, scale, -2f, -22f);
            p.Fill((x, y) => Blob(x, y - 3, w), shade);
            p.Fill((x, y) => Blob(x, y, w), main);
            if (cracks)
            {
                Color c = Painter.Hex("#7b8396");
                p.Fill((x, y) =>
                {
                    float d = Painter.Segment(x, y, w * .35f, -8, w * .42f, -1, .8f);
                    d = Mathf.Min(d, Painter.Segment(x, y, w * .42f, -1, w * .38f, 5, .8f));
                    d = Mathf.Min(d, Painter.Segment(x, y, w * .62f, -9, w * .57f, -2, .8f));
                    d = Mathf.Min(d, Painter.Segment(x, y, w * .57f, -2, w * .64f, 4, .8f));
                    return d;
                }, c);
            }
            return p.ToSprite(0f, 0f);
        }

        // ---------- 小蒼蠅（超級跳道具） ----------
        static Sprite MakeFly()
        {
            var p = new Painter(64, 64, 2f, -16f, -16f);
            p.Fill((x, y) => Painter.Circle(x, y, 0, 0, 15), new Color(1f, 0.9f, 0.47f, 0.35f));
            Color wing = new Color(0.86f, 0.94f, 1f, 0.9f), edge = new Color(0.35f, 0.47f, 0.63f, 0.8f);
            p.Fill((x, y) => Mathf.Min(
                Painter.Ellipse(x, y, -4, -6, 5.6f, 8.6f, -0.6f),
                Painter.Ellipse(x, y, 4, -6, 5.6f, 8.6f, 0.6f)), edge);
            p.Fill((x, y) => Mathf.Min(
                Painter.Ellipse(x, y, -4, -6, 5, 8, -0.6f),
                Painter.Ellipse(x, y, 4, -6, 5, 8, 0.6f)), wing);
            p.Fill((x, y) => Painter.Ellipse(x, y, 0, 0, 5, 7), Painter.Hex("#3b3f52"));
            p.Fill((x, y) => Mathf.Min(
                Painter.Circle(x, y, -2.5f, -5, 1.8f),
                Painter.Circle(x, y, 2.5f, -5, 1.8f)), Painter.Hex("#c0392b"));
            return p.ToSprite(0f, 0f);
        }

        // ---------- 終點旗子 ----------
        static Sprite MakeFlag()
        {
            var p = new Painter(84, 150, 2f, -2f, -73f);
            p.Fill((x, y) => Painter.Box(x, y, 0, -70, 3.5f, 72, 1.5f), Painter.Hex("#8a5a2b"));
            p.Fill((x, y) => Painter.Circle(x, y, 1.75f, -71, 3), Painter.Hex("#ffd34d"));
            const float fx = 3.5f, fy = -68f, cs = 6f;
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 6; c++)
                {
                    float bx = fx + c * cs, by = fy + r * cs;
                    Color col = ((r + c) % 2 == 0) ? Color.white : Painter.Hex("#222633");
                    p.Fill((x, y) => Painter.Box(x, y, bx, by, cs + 0.3f, cs + 0.3f), col);
                }
            return p.ToSprite(0f, 0f);
        }

        static Sprite MakeDot()
        {
            var p = new Painter(32, 32, 2f, -8f, -8f);
            p.Fill((x, y) => Painter.Circle(x, y, 0, 0, 7.5f), Color.white);
            // 1 單位 = 直徑 15 畫面像素
            return p.ToSprite(0f, 0f);
        }

        static Sprite MakePuff()
        {
            const float w = 100f;
            var p = new Painter(110, 70, 1f, -5f, -40f);
            float r = w * 0.22f;
            p.Fill((x, y) =>
            {
                float d = Painter.Circle(x, y, w * .25f, 0, r);
                d = Mathf.Min(d, Painter.Circle(x, y, w * .5f, -r * .6f, r * 1.25f));
                d = Mathf.Min(d, Painter.Circle(x, y, w * .75f, 0, r));
                d = Mathf.Min(d, Painter.Box(x, y, w * .25f, 0, w * .5f, r));
                return d;
            }, Color.white);
            return p.ToSprite(w / 2f, 0f);
        }

        // ---------- 介面用圓角方塊 ----------
        static Texture2D Rounded(Color c)
        {
            var p = new Painter(64, 64, 1f, 0f, 0f);
            p.Fill((x, y) => Painter.Box(x, y, 1, 1, 62, 62, 18), c);
            return p.ToTexture();
        }

        static Texture2D RoundedBorder(Color fill, Color border)
        {
            var p = new Painter(64, 64, 1f, 0f, 0f);
            p.Fill((x, y) => Painter.Box(x, y, 1, 1, 62, 62, 18), border);
            p.Fill((x, y) => Painter.Box(x, y, 4, 4, 56, 56, 15), fill);
            return p.ToTexture();
        }
    }
}
