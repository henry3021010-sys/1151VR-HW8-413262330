using System.Collections.Generic;
using UnityEngine;

namespace NaiwaJump
{
    /// <summary>
    /// 奶蛙踩雲朵：整個遊戲的主程式。
    /// 遊戲邏輯使用 400 x 700 的「畫面座標」（x 往右、y 往下），
    /// 畫面往上捲動時，所有東西一起往下移，跟網頁版做法相同。
    /// </summary>
    public class NaiwaGame : MonoBehaviour
    {
        // 只要進入任何場景就自動啟動，所以場景裡不需要事先擺東西
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (FindFirstObjectByType<NaiwaGame>() == null)
                new GameObject("NaiwaGame").AddComponent<NaiwaGame>();
        }

        const float W = 400f, H = 700f, StartY = 590f;

        // ---------- 難度 ----------
        class Diff
        {
            public string Key, Name, Desc;
            public int Goal;                       // 終點高度（公尺）
            public float G, Jump, CloudW, GapMin, GapMax, GapGrow, Move, Frag, Fly, MSpeed, Grow;
        }

        static readonly Diff[] Diffs =
        {
            new Diff { Key = "easy", Name = "簡單", Desc = "雲朵大又密", Goal = 300,
                G = .34f, Jump = -11f, CloudW = 92, GapMin = 45, GapMax = 78, GapGrow = 25, Move = .08f, Frag = .04f, Fly = .09f, MSpeed = .8f, Grow = .10f },
            new Diff { Key = "normal", Name = "普通", Desc = "會有移動的雲", Goal = 500,
                G = .40f, Jump = -11.5f, CloudW = 78, GapMin = 55, GapMax = 98, GapGrow = 30, Move = .20f, Frag = .12f, Fly = .06f, MSpeed = 1.3f, Grow = .18f },
            new Diff { Key = "hard", Name = "困難", Desc = "雲小、易碎又快", Goal = 800,
                G = .46f, Jump = -12f, CloudW = 64, GapMin = 70, GapMax = 112, GapGrow = 26, Move = .35f, Frag = .20f, Fly = .04f, MSpeed = 2.0f, Grow = .22f },
        };

        int diffIndex = 1;
        Diff D => Diffs[diffIndex];
        float GoalPx => D.Goal * 10f;

        // ---------- 狀態 ----------
        enum State { Menu, Play, Pause, Over, Win }
        State state = State.Menu;

        enum CloudType { Normal, Moving, Fragile, Goal }

        class Cloud
        {
            public float X, Y, W, Vx, Fade = 1f, Wob;
            public CloudType Type;
            public bool Broken, HasFly;
            public SpriteRenderer Sr, FlySr, FlagL, FlagR;
        }

        class Particle
        {
            public float X, Y, Vx, Vy, Life, R;
            public SpriteRenderer Sr;
        }

        class Frog
        {
            public float X, Y, Vx, Vy, Face = 1, Squash, Blink;
        }

        Frog frog;
        readonly List<Cloud> clouds = new List<Cloud>();
        readonly List<Particle> particles = new List<Particle>();
        float height, nextY, t, playTime;
        int score;
        bool goalPlaced, newRecord;
        string resultText = "";

        // ---------- 繪圖物件 ----------
        Camera cam;
        Transform world;
        SpriteRenderer frogSr, frogGhostSr, skySr, moonSr, moonCutSr;
        readonly List<(SpriteRenderer sr, float sp, float s)> bgPuffs = new List<(SpriteRenderer, float, float)>();
        readonly List<(SpriteRenderer sr, float tw)> stars = new List<(SpriteRenderer, float)>();
        Sfx sfx;
        Font font;

        // 主選單展示用
        Frog demo;
        Cloud demoCloud;

        // ---------- 初始化 ----------
        void Awake()
        {
            Application.targetFrameRate = 60;
            Art.Build();
            sfx = gameObject.AddComponent<Sfx>();
            font = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft JhengHei UI", "Microsoft JhengHei", "Microsoft YaHei", "PingFang TC", "Noto Sans CJK TC", "Arial" }, 32);

            // 外框用的黑色背景攝影機
            var bgCamGo = new GameObject("LetterboxCamera");
            var bgCam = bgCamGo.AddComponent<Camera>();
            bgCam.depth = -10;
            bgCam.cullingMask = 0;
            bgCam.clearFlags = CameraClearFlags.SolidColor;
            bgCam.backgroundColor = new Color(0.106f, 0.122f, 0.231f);

            // 場景（New Scene）裡已經有 Main Camera 就直接用，沒有才自己建立
            cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 3.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0, 0, -10);

            world = new GameObject("World").transform;

            skySr = MakeSr("Sky", Art.Sky, -100);
            skySr.transform.localScale = new Vector3(4.2f, 3.6f, 1);
            moonSr = MakeSr("Moon", Art.Dot, -90);
            moonCutSr = MakeSr("MoonCut", Art.Dot, -89);

            var rnd = new System.Random(7);
            for (int i = 0; i < 70; i++)
            {
                var sr = MakeSr("Star", Art.Dot, -80);
                float r = (float)rnd.NextDouble() * 1.6f + .4f;
                sr.transform.position = ToWorld((float)rnd.NextDouble() * W, (float)rnd.NextDouble() * H);
                sr.transform.localScale = Vector3.one * (2 * r / 15f);
                stars.Add((sr, (float)rnd.NextDouble() * 6f));
            }
            for (int i = 0; i < 7; i++)
            {
                var sr = MakeSr("BgCloud", Art.BgPuff, -70);
                float s = .5f + Random.value * .9f;
                sr.transform.position = ToWorld(Random.value * W, Random.value * H);
                sr.transform.localScale = new Vector3(s * .9f, s * .9f, 1);
                bgPuffs.Add((sr, .15f + Random.value * .3f, s));
            }

            frogSr = MakeSr("Frog", Art.FrogNormal, 20);
            frogGhostSr = MakeSr("FrogGhost", Art.FrogNormal, 20);
            frogGhostSr.enabled = false;

            demo = new Frog { X = W / 2, Y = 560, Vy = -10 };
            demoCloud = NewCloudObj(W / 2 - 50, 606, 100, CloudType.Normal, false);

            Screen.SetResolution(540, 945, FullScreenMode.Windowed);
        }

        SpriteRenderer MakeSr(string name, Sprite sp, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            return sr;
        }

        static Vector3 ToWorld(float x, float y) => new Vector3((x - W / 2) / 100f, (H / 2 - y) / 100f, 0);

        // ---------- 雲朵 ----------
        Cloud NewCloudObj(float x, float y, float w, CloudType type, bool fly)
        {
            var c = new Cloud { X = x, Y = y, W = w, Type = type, HasFly = fly, Wob = Random.value * 6f };
            Sprite sp = type == CloudType.Moving ? Art.CloudMoving
                      : type == CloudType.Fragile ? Art.CloudFragile
                      : type == CloudType.Goal ? Art.CloudGoal : Art.CloudNormal;
            c.Sr = MakeSr("Cloud", sp, type == CloudType.Goal ? 1 : 0);
            if (type != CloudType.Goal)
                c.Sr.transform.localScale = new Vector3(w / Art.CloudBaseW, 1, 1);
            if (fly) c.FlySr = MakeSr("Fly", Art.Fly, 5);
            if (type == CloudType.Goal)
            {
                c.FlagL = MakeSr("FlagL", Art.Flag, 2);
                c.FlagR = MakeSr("FlagR", Art.Flag, 2);
            }
            return c;
        }

        void DestroyCloud(Cloud c)
        {
            if (c.Sr) Destroy(c.Sr.gameObject);
            if (c.FlySr) Destroy(c.FlySr.gameObject);
            if (c.FlagL) Destroy(c.FlagL.gameObject);
            if (c.FlagR) Destroy(c.FlagR.gameObject);
        }

        float Prog => Mathf.Clamp01(height / GoalPx);

        Cloud MakeCloud(float y, bool first)
        {
            float w = Mathf.Max(D.CloudW - Prog * 14f, 50f);
            float x = Random.value * (W - w);
            var type = CloudType.Normal;
            float vx = 0;
            bool fly = false;
            if (!first)
            {
                float r = Random.value;
                if (r < D.Frag + Prog * .08f) type = CloudType.Fragile;
                else if (r < D.Frag + D.Move + Prog * D.Grow)
                {
                    type = CloudType.Moving;
                    vx = (Random.value < .5f ? -1 : 1) * (D.MSpeed + Random.value * D.MSpeed * .6f + Prog);
                }
                if (type != CloudType.Fragile && Random.value < D.Fly) fly = true;
            }
            var c = NewCloudObj(x, y, w, type, fly);
            c.Vx = vx;
            return c;
        }

        float Gap() => D.GapMin + Random.value * (D.GapMax - D.GapMin) + Prog * D.GapGrow;

        void FillClouds()
        {
            while (!goalPlaced && nextY > -60)
            {
                float y = nextY - Gap();
                float alt = height + (StartY - y);
                if (alt >= GoalPx)
                {
                    // 終點雲：橫跨整個畫面，踩到就過關
                    var g = NewCloudObj(10, y - 20, Art.GoalW, CloudType.Goal, false);
                    clouds.Add(g);
                    goalPlaced = true;
                    nextY = y - 20;
                    break;
                }
                nextY = y;
                clouds.Add(MakeCloud(y, height < 300 && clouds.Count < 6));
            }
        }

        // ---------- 遊戲流程 ----------
        void StartGame()
        {
            foreach (var c in clouds) DestroyCloud(c);
            clouds.Clear();
            foreach (var p in particles) Destroy(p.Sr.gameObject);
            particles.Clear();
            height = 0; score = 0; playTime = 0; goalPlaced = false; newRecord = false;
            frog = new Frog { X = W / 2, Y = StartY, Vy = D.Jump };
            var b = NewCloudObj(0, StartY, D.CloudW, CloudType.Normal, false);
            b.X = W / 2 - b.W / 2;
            clouds.Add(b);
            nextY = StartY;
            FillClouds();
            demoCloud.Sr.enabled = false;
            state = State.Play;
            sfx.Jump();
        }

        void ToMenu()
        {
            foreach (var c in clouds) DestroyCloud(c);
            clouds.Clear();
            foreach (var p in particles) Destroy(p.Sr.gameObject);
            particles.Clear();
            height = 0;
            demoCloud.Sr.enabled = true;
            frogGhostSr.enabled = false;
            state = State.Menu;
        }

        void GameOver()
        {
            state = State.Over;
            sfx.Over();
            int best = PlayerPrefs.GetInt("best_" + D.Key, 0);
            newRecord = score > best && score > 0;
            if (newRecord) { PlayerPrefs.SetInt("best_" + D.Key, score); PlayerPrefs.Save(); }
            resultText = $"{D.Name}模式最高：{Mathf.Max(best, score)} m / {D.Goal} m";
        }

        void Win()
        {
            state = State.Win;
            sfx.Win();
            score = D.Goal;
            PlayerPrefs.SetInt("best_" + D.Key, D.Goal);
            float bestT = PlayerPrefs.GetFloat("time_" + D.Key, 0f);
            newRecord = bestT <= 0f || playTime < bestT;
            if (newRecord) PlayerPrefs.SetFloat("time_" + D.Key, playTime);
            PlayerPrefs.Save();
            resultText = $"最快紀錄：{FormatTime(newRecord ? playTime : bestT)}";
            for (int i = 0; i < 40; i++)
            {
                Color[] cols = { Painter.Hex("#ff6b6b"), Painter.Hex("#ffd34d"), Painter.Hex("#4fc3f7"), Painter.Hex("#81c784"), Painter.Hex("#ba68c8") };
                Puff(Random.value * W, Random.value * 200 + 100, cols[i % cols.Length], 1, 3f);
            }
        }

        static string FormatTime(float s)
        {
            int m = (int)(s / 60);
            return $"{m}:{(s - m * 60):00.0}";
        }

        void Puff(float x, float y, Color col, int n, float spread)
        {
            for (int i = 0; i < n; i++)
            {
                var p = new Particle
                {
                    X = x, Y = y,
                    Vx = (Random.value - .5f) * spread * 2,
                    Vy = -Random.value * spread,
                    Life = 1, R = 3 + Random.value * 4,
                    Sr = MakeSr("Particle", Art.Dot, 10)
                };
                p.Sr.color = col;
                particles.Add(p);
            }
        }

        // ---------- 輸入 ----------
        bool touchL, touchR;

        Rect GameRect()
        {
            float sc = Mathf.Min(Screen.width / W, Screen.height / H);
            float gw = W * sc, gh = H * sc;
            return new Rect((Screen.width - gw) / 2, (Screen.height - gh) / 2, gw, gh);
        }

        void ReadPointer()
        {
            touchL = touchR = false;
            if (state != State.Play) return;
            var r = GameRect();
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var tc = Input.GetTouch(i);
                    if (tc.phase != TouchPhase.Ended && tc.phase != TouchPhase.Canceled) CheckPointer(tc.position, r);
                }
            }
            else if (Input.GetMouseButton(0)) CheckPointer(Input.mousePosition, r);
        }

        void CheckPointer(Vector2 sp, Rect r)
        {
            // sp 是螢幕座標（左下為原點），換成遊戲畫面座標
            float vx = (sp.x - r.x) / r.width * W;
            float vy = (1f - (sp.y - r.y) / r.height) * H;
            if (vy < 70 || vx < 0 || vx > W) return; // 上方留給按鈕
            if (vx < W / 2) touchL = true; else touchR = true;
        }

        void HandleKeys()
        {
            bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
            bool esc = Input.GetKeyDown(KeyCode.Escape);
            switch (state)
            {
                case State.Menu:
                    if (Input.GetKeyDown(KeyCode.Alpha1)) SelectDiff(0);
                    if (Input.GetKeyDown(KeyCode.Alpha2)) SelectDiff(1);
                    if (Input.GetKeyDown(KeyCode.Alpha3)) SelectDiff(2);
                    if (Input.GetKeyDown(KeyCode.UpArrow)) SelectDiff(Mathf.Max(0, diffIndex - 1));
                    if (Input.GetKeyDown(KeyCode.DownArrow)) SelectDiff(Mathf.Min(2, diffIndex + 1));
                    if (enter) StartGame();
                    break;
                case State.Play:
                    if (Input.GetKeyDown(KeyCode.P) || esc) state = State.Pause;
                    break;
                case State.Pause:
                    if (Input.GetKeyDown(KeyCode.P) || esc || enter) state = State.Play;
                    break;
                case State.Over:
                case State.Win:
                    if (enter) StartGame();
                    else if (esc) ToMenu();
                    break;
            }
            if (Input.GetKeyDown(KeyCode.M)) sfx.Muted = !sfx.Muted;
            if (Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen = !Screen.fullScreen;
        }

        void SelectDiff(int i)
        {
            if (i == diffIndex) return;
            diffIndex = i;
            sfx.Click();
        }

        // ---------- 每一幀 ----------
        void Update()
        {
            float f = Mathf.Min(Time.unscaledDeltaTime * 60f, 2.5f);
            HandleKeys();
            ReadPointer();
            if (state == State.Play || state == State.Win) { t += f; }
            if (state == State.Play) Step(f);
            else if (state == State.Menu) StepMenu(f);
            if (state == State.Win || state == State.Over) StepParticles(f);
            UpdateCameraRect();
            Render();
        }

        void UpdateCameraRect()
        {
            var r = GameRect();
            cam.rect = new Rect(r.x / Screen.width, r.y / Screen.height, r.width / Screen.width, r.height / Screen.height);
        }

        void StepMenu(float f)
        {
            t += f;
            demo.Vy += .4f * f;
            demo.Y += demo.Vy * f;
            if (demo.Y >= 600) { demo.Y = 600; demo.Vy = -10; demo.Squash = 1; }
            demo.Squash = Mathf.Max(0, demo.Squash - .08f * f);
        }

        void Step(float f)
        {
            playTime += Time.unscaledDeltaTime;
            bool left = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) || touchL;
            bool right = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) || touchR;
            const float acc = .65f, maxV = 6.8f;
            if (left && !right) frog.Vx -= acc * f;
            else if (right && !left) frog.Vx += acc * f;
            else frog.Vx *= Mathf.Pow(.86f, f);
            frog.Vx = Mathf.Clamp(frog.Vx, -maxV, maxV);
            if (frog.Vx < -.4f) frog.Face = -1; else if (frog.Vx > .4f) frog.Face = 1;
            frog.X += frog.Vx * f;
            if (frog.X < -18) frog.X = W + 18; else if (frog.X > W + 18) frog.X = -18;

            float prevY = frog.Y;
            frog.Vy = Mathf.Min(frog.Vy + D.G * f, 14f);
            frog.Y += frog.Vy * f;

            foreach (var c in clouds)
            {
                if (c.Type == CloudType.Moving)
                {
                    c.X += c.Vx * f;
                    if (c.X < 0) { c.X = 0; c.Vx *= -1; }
                    if (c.X + c.W > W) { c.X = W - c.W; c.Vx *= -1; }
                }
                if (c.Broken) { c.Fade -= .05f * f; c.Y += 2 * f; }
            }

            // 踩雲（只在往下掉時判定）
            if (frog.Vy > 0)
            {
                foreach (var c in clouds)
                {
                    if (c.Broken) continue;
                    float top = c.Y - 6;
                    if (prevY <= top + 2 && frog.Y >= top && frog.X + 13 > c.X + 4 && frog.X - 13 < c.X + c.W - 4)
                    {
                        frog.Y = top;
                        frog.Squash = 1;
                        if (c.Type == CloudType.Goal)
                        {
                            frog.Vy = 0;
                            Win();
                            return;
                        }
                        if (c.HasFly)
                        {
                            c.HasFly = false;
                            if (c.FlySr) { Destroy(c.FlySr.gameObject); c.FlySr = null; }
                            frog.Vy = D.Jump * 1.6f;
                            sfx.Fly();
                            Puff(frog.X, top, Painter.Hex("#ffd36b"), 14, 3.5f);
                        }
                        else
                        {
                            frog.Vy = D.Jump;
                            sfx.Jump();
                            Puff(frog.X, top, Color.white, 6, 1.6f);
                        }
                        if (c.Type == CloudType.Fragile)
                        {
                            c.Broken = true;
                            sfx.Crack();
                            Puff(c.X + c.W / 2, c.Y, Painter.Hex("#a9b3c9"), 12, 2.6f);
                        }
                        break;
                    }
                }
            }
            frog.Squash = Mathf.Max(0, frog.Squash - .08f * f);

            // 畫面往上捲
            const float line = H * .42f;
            if (frog.Y < line)
            {
                float d = line - frog.Y;
                frog.Y = line;
                height += d;
                nextY += d;
                foreach (var c in clouds) c.Y += d;
                foreach (var p in particles) p.Y += d;
                for (int i = 0; i < bgPuffs.Count; i++)
                {
                    var tr = bgPuffs[i].sr.transform;
                    var pos = tr.position;
                    pos.y -= d * bgPuffs[i].sp / 100f;
                    if (pos.y < -3.9f) pos = ToWorld(Random.value * W, -40);
                    tr.position = pos;
                }
                foreach (var s in stars)
                {
                    var pos = s.sr.transform.position;
                    pos.y -= d * .08f / 100f;
                    if (pos.y < -3.5f) pos = ToWorld(Random.value * W, 0);
                    s.sr.transform.position = pos;
                }
            }
            score = Mathf.Min(Mathf.FloorToInt(height / 10f), D.Goal);

            for (int i = clouds.Count - 1; i >= 0; i--)
            {
                var c = clouds[i];
                if (c.Y > H + 50 || c.Fade <= 0) { DestroyCloud(c); clouds.RemoveAt(i); }
            }
            FillClouds();
            StepParticles(f);

            if (Random.value < .006f * f) frog.Blink = 8;
            if (frog.Blink > 0) frog.Blink -= f;

            if (frog.Y > H + 60) GameOver();
        }

        void StepParticles(float f)
        {
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.X += p.Vx * f; p.Y += p.Vy * f; p.Vy += .08f * f; p.Life -= .03f * f;
                if (p.Life <= 0) { Destroy(p.Sr.gameObject); particles.RemoveAt(i); }
            }
        }

        // ---------- 畫面 ----------
        static readonly Color[][] SkyStops =
        {
            new[] { new Color(126/255f, 196/255f, 255/255f), new Color(205/255f, 235/255f, 255/255f) }, // 白天
            new[] { new Color(255/255f, 150/255f, 120/255f), new Color(255/255f, 214/255f, 160/255f) }, // 黃昏
            new[] { new Color(40/255f, 40/255f, 110/255f),   new Color(120/255f, 90/255f, 170/255f) },  // 傍晚
            new[] { new Color(10/255f, 12/255f, 40/255f),    new Color(35/255f, 30/255f, 85/255f) },    // 星空
        };

        void Render()
        {
            // 天空顏色依「離終點多近」變化：起點白天，終點是星空
            float k = state == State.Menu ? 0 : Mathf.Clamp01(height / GoalPx) * 2.999f;
            int i0 = Mathf.FloorToInt(k);
            float fr = k - i0;
            Color top = Color.Lerp(SkyStops[i0][0], SkyStops[i0 + 1][0], fr);
            Color bot = Color.Lerp(SkyStops[i0][1], SkyStops[i0 + 1][1], fr);
            Art.SkyTex.SetPixel(0, 1, top);
            Art.SkyTex.SetPixel(0, 0, bot);
            Art.SkyTex.Apply();

            float starA = Mathf.Clamp01((k - 1.3f) / 1.2f);
            foreach (var s in stars)
                s.sr.color = new Color(1, 1, 1, starA * (.5f + .5f * Mathf.Sin(t * .05f + s.tw)));
            foreach (var b in bgPuffs)
                b.sr.color = new Color(1, 1, 1, .28f * (1 - starA * .6f));

            // 太陽 / 月亮
            moonSr.transform.position = ToWorld(320, 110);
            moonSr.transform.localScale = Vector3.one * (68 / 15f);
            moonSr.color = new Color(1f, .96f, .8f, .85f);
            bool night = k >= 1.5f;
            moonCutSr.enabled = night;
            if (night)
            {
                moonCutSr.transform.position = ToWorld(334, 100) + new Vector3(0, 0, -0.01f);
                moonCutSr.transform.localScale = Vector3.one * (60 / 15f);
                moonCutSr.color = top;
            }

            if (state == State.Menu)
            {
                PlaceCloud(demoCloud);
                DrawFrog(frogSr, demo, demo.X);
                frogGhostSr.enabled = false;
            }
            else
            {
                foreach (var c in clouds) PlaceCloud(c);
                DrawFrog(frogSr, frog, frog.X);
                frogGhostSr.enabled = frog.X < 20 || frog.X > W - 20;
                if (frogGhostSr.enabled) DrawFrog(frogGhostSr, frog, frog.X < 20 ? frog.X + W + 36 : frog.X - W - 36);
            }

            foreach (var p in particles)
            {
                p.Sr.transform.position = ToWorld(p.X, p.Y);
                p.Sr.transform.localScale = Vector3.one * (2 * (p.R * p.Life + 1) / 15f);
                var c = p.Sr.color; c.a = Mathf.Max(0, p.Life); p.Sr.color = c;
            }
        }

        void PlaceCloud(Cloud c)
        {
            float y = c.Y + Mathf.Sin(t * .04f + c.Wob) * 1.2f;
            c.Sr.transform.position = ToWorld(c.X, y);
            c.Sr.color = new Color(1, 1, 1, Mathf.Max(0, c.Fade));
            if (c.FlySr)
            {
                float bob = Mathf.Sin(t * .12f) * 3f;
                c.FlySr.transform.position = ToWorld(c.X + c.W / 2, y - 20 + bob);
                c.FlySr.transform.localScale = new Vector3(1, 1 + Mathf.Sin(t * .9f) * .08f, 1);
            }
            if (c.FlagL)
            {
                c.FlagL.transform.position = ToWorld(c.X + 22, y - 8);
                c.FlagR.transform.position = ToWorld(c.X + c.W - 22, y - 8);
                c.FlagR.flipX = true;
            }
        }

        void DrawFrog(SpriteRenderer sr, Frog fg, float x)
        {
            bool scared = state == State.Over || fg.Vy > 10;
            sr.sprite = scared ? Art.FrogScared
                      : fg.Blink > 0 ? Art.FrogBlink
                      : fg.Vy < -2 ? Art.FrogJump : Art.FrogNormal;
            float sq = fg.Squash * .25f, st = Mathf.Min(Mathf.Abs(fg.Vy) / 40f, .12f);
            sr.transform.position = ToWorld(x, fg.Y);
            sr.transform.localScale = new Vector3(fg.Face * (1 + sq - st * .5f), 1 - sq + st, 1);
        }

        // ---------- 介面 (IMGUI) ----------
        GUIStyle sTitle, sText, sSmall, sBtn, sGhost, sCard, sDiff, sDiffSel, sHud, sIcon, sBig, sCenter;
        bool stylesReady;

        GUIStyle Base(int size, Color col, TextAnchor a = TextAnchor.MiddleCenter, FontStyle fs = FontStyle.Normal)
        {
            var s = new GUIStyle { font = font, fontSize = size, alignment = a, fontStyle = fs, wordWrap = true, richText = true };
            s.normal.textColor = col;
            return s;
        }

        void BuildStyles()
        {
            if (stylesReady) return;
            stylesReady = true;
            sTitle = Base(50, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            sBig = Base(60, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            sText = Base(16, Color.white);
            sCenter = Base(15, Painter.Hex("#33406b"));
            sSmall = Base(12, Painter.Hex("#7a86b0"), TextAnchor.MiddleRight);
            sHud = Base(28, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);

            sBtn = Base(20, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            sBtn.normal.background = Art.RoundOrange;
            sBtn.hover.background = Art.RoundOrange; sBtn.hover.textColor = Color.white;
            sBtn.active.background = Art.RoundOrangeDown; sBtn.active.textColor = Color.white;
            sBtn.border = new RectOffset(20, 20, 20, 20);

            sGhost = Base(16, Painter.Hex("#33406b"), TextAnchor.MiddleCenter, FontStyle.Bold);
            sGhost.normal.background = Art.RoundGlass;
            sGhost.hover.background = Art.RoundWhite; sGhost.hover.textColor = Painter.Hex("#33406b");
            sGhost.active.background = Art.RoundWhite; sGhost.active.textColor = Painter.Hex("#33406b");
            sGhost.border = new RectOffset(20, 20, 20, 20);

            sIcon = Base(15, Painter.Hex("#33406b"), TextAnchor.MiddleCenter, FontStyle.Bold);
            sIcon.normal.background = Art.RoundGlass;
            sIcon.hover.background = Art.RoundWhite; sIcon.hover.textColor = Painter.Hex("#33406b");
            sIcon.border = new RectOffset(20, 20, 20, 20);

            sCard = new GUIStyle { border = new RectOffset(20, 20, 20, 20) };
            sCard.normal.background = Art.RoundWhite;

            sDiff = Base(17, Painter.Hex("#33406b"), TextAnchor.MiddleLeft, FontStyle.Bold);
            sDiff.padding = new RectOffset(14, 14, 0, 0);
            sDiff.normal.background = Art.RoundDark;
            sDiff.hover.background = Art.RoundSel; sDiff.hover.textColor = Painter.Hex("#33406b");
            sDiff.border = new RectOffset(20, 20, 20, 20);
            sDiffSel = new GUIStyle(sDiff);
            sDiffSel.normal.background = Art.RoundSel;
        }

        void Shadowed(Rect r, string s, GUIStyle st, Color shadow)
        {
            var c = st.normal.textColor;
            st.normal.textColor = shadow;
            GUI.Label(new Rect(r.x, r.y + 4, r.width, r.height), s, st);
            st.normal.textColor = c;
            GUI.Label(r, s, st);
        }

        void Dim(float a)
        {
            var old = GUI.color;
            GUI.color = new Color(0.12f, 0.14f, 0.32f, a);
            GUI.DrawTexture(new Rect(0, 0, W, H), Art.Pixel);
            GUI.color = old;
        }

        void OnGUI()
        {
            BuildStyles();
            var r = GameRect();
            float sc = r.width / W;
            // 螢幕座標的 Y 在 IMGUI 是往下，GameRect 的 y 是從下算，置中時兩者一樣
            GUI.matrix = Matrix4x4.TRS(new Vector3(r.x, r.y, 0), Quaternion.identity, new Vector3(sc, sc, 1));
            Color orange = Painter.Hex("#f29b4a");

            if (state != State.Menu && goalPlaced)
            {
                foreach (var c in clouds)
                    if (c.Type == CloudType.Goal)
                        Shadowed(new Rect(0, c.Y - 70, W, 40), "終點 GOAL", Base2(26), Painter.Hex("#c9852a"));
            }

            switch (state)
            {
                case State.Menu: DrawMenu(orange); break;
                case State.Play: DrawHud(); break;
                case State.Pause:
                    DrawHud();
                    Dim(.55f);
                    Shadowed(new Rect(0, 230, W, 70), "暫停中", sTitle, orange);
                    if (GUI.Button(new Rect(110, 330, 180, 54), "繼續", sBtn)) state = State.Play;
                    if (GUI.Button(new Rect(120, 400, 160, 44), "回到主選單", sGhost)) ToMenu();
                    break;
                case State.Over:
                    DrawHud();
                    Dim(.55f);
                    Shadowed(new Rect(0, 150, W, 60), "呱～掉下去了", Base2(40), orange);
                    GUI.Label(new Rect(0, 215, W, 30), "這次跳了", sText);
                    Shadowed(new Rect(0, 245, W, 80), $"{score} m", sBig, orange);
                    if (newRecord) GUI.Label(new Rect(0, 325, W, 30), "<color=#ffe066><b>新紀錄！</b></color>", sText);
                    GUI.Label(new Rect(0, 355, W, 30), resultText, sText);
                    GUI.Label(new Rect(0, 382, W, 26), $"距離終點還差 {D.Goal - score} m", sText);
                    if (GUI.Button(new Rect(100, 430, 200, 56), "再玩一次", sBtn)) StartGame();
                    if (GUI.Button(new Rect(120, 500, 160, 44), "回到主選單", sGhost)) ToMenu();
                    break;
                case State.Win:
                    DrawHud();
                    Dim(.45f);
                    Shadowed(new Rect(0, 140, W, 70), "抵達終點！", Base2(46), orange);
                    GUI.Label(new Rect(0, 215, W, 30), $"{D.Name}模式 {D.Goal} m 完成，花了", sText);
                    Shadowed(new Rect(0, 245, W, 80), FormatTime(playTime), sBig, orange);
                    if (newRecord) GUI.Label(new Rect(0, 325, W, 30), "<color=#ffe066><b>最快紀錄！</b></color>", sText);
                    GUI.Label(new Rect(0, 355, W, 30), resultText, sText);
                    if (diffIndex < 2)
                    {
                        if (GUI.Button(new Rect(90, 410, 220, 56), $"挑戰{Diffs[diffIndex + 1].Name}模式", sBtn)) { diffIndex++; StartGame(); }
                        if (GUI.Button(new Rect(120, 480, 160, 44), "再玩一次", sGhost)) StartGame();
                        if (GUI.Button(new Rect(120, 534, 160, 44), "回到主選單", sGhost)) ToMenu();
                    }
                    else
                    {
                        if (GUI.Button(new Rect(100, 420, 200, 56), "再玩一次", sBtn)) StartGame();
                        if (GUI.Button(new Rect(120, 490, 160, 44), "回到主選單", sGhost)) ToMenu();
                    }
                    break;
            }
        }

        readonly Dictionary<int, GUIStyle> sized = new Dictionary<int, GUIStyle>();
        GUIStyle Base2(int size)
        {
            if (!sized.TryGetValue(size, out var s))
            {
                s = new GUIStyle(sTitle) { fontSize = size };
                sized[size] = s;
            }
            return s;
        }

        void DrawMenu(Color orange)
        {
            Shadowed(new Rect(0, 40, W, 120), "奶蛙\n踩雲朵", sTitle, orange);
            GUI.Label(new Rect(0, 160, W, 26), "幫圓滾滾的奶蛙一路跳到終點！", sText);

            GUI.Box(new Rect(40, 196, 320, 268), GUIContent.none, sCard);
            GUI.Label(new Rect(40, 206, 320, 24), "選擇難度", sCenter);
                        for (int i = 0; i < Diffs.Length; i++)
            {
                var d = Diffs[i];
                var rr = new Rect(56, 238 + i * 62, 288, 54);
                if (GUI.Button(rr, $"{i + 1}. {d.Name}  <size=13>終點 {d.Goal} m</size>", i == diffIndex ? sDiffSel : sDiff))
                { SelectDiff(i); }
                float bt = PlayerPrefs.GetFloat("time_" + d.Key, 0f);
                int bh = PlayerPrefs.GetInt("best_" + d.Key, 0);
                string rec = bt > 0 ? $"最快 {FormatTime(bt)}" : $"最高 {bh} m";
                GUI.Label(new Rect(rr.x, rr.y + 6, rr.width - 14, 20), d.Desc, sSmall);
                GUI.Label(new Rect(rr.x, rr.y + 26, rr.width - 14, 20), rec, sSmall);
            }
            GUI.Label(new Rect(40, 420, 320, 40), "<size=12>白雲：一般　藍雲：會移動　灰雲：易碎\n蒼蠅：超級跳　金色雲：終點</size>", sCenter);

            if (GUI.Button(new Rect(100, 484, 200, 58), "開始遊戲", sBtn)) StartGame();
            if (GUI.Button(new Rect(150, 552, 100, 36), "離開", sGhost)) Application.Quit();

            GUI.Label(new Rect(20, 598, W - 40, 80),
                "<size=13>鍵盤：← → 或 A D 移動　P 暫停　M 靜音　F11 全螢幕\n滑鼠 / 觸控：按住畫面左半邊或右半邊移動</size>", sText);
        }

        void DrawHud()
        {
            GUI.Label(new Rect(16, 12, 220, 40), $"{score} m", sHud);
            GUI.Label(new Rect(18, 48, 220, 22), $"<size=13>{D.Name}　終點 {D.Goal} m　時間 {FormatTime(playTime)}</size>", new GUIStyle(sText) { alignment = TextAnchor.UpperLeft });

            if (GUI.Button(new Rect(W - 96, 14, 38, 38), sfx.Muted ? "靜" : "♪", sIcon)) sfx.Muted = !sfx.Muted;
            if (state == State.Play && GUI.Button(new Rect(W - 52, 14, 38, 38), "II", sIcon)) state = State.Pause;

            // 右側進度條
            var bar = new Rect(W - 16, 90, 7, 520);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, .35f);
            GUI.DrawTexture(bar, Art.Pixel);
            float pr = Mathf.Clamp01(score / (float)D.Goal);
            GUI.color = Painter.Hex("#f6c33c");
            GUI.DrawTexture(new Rect(bar.x, bar.yMax - bar.height * pr, bar.width, bar.height * pr), Art.Pixel);
            GUI.color = old;
            GUI.Label(new Rect(W - 50, 64, 50, 24), "<size=12>終點</size>", sText);

            if (state == State.Play)
            {
                var pad = new GUIStyle(sIcon) { fontSize = 22 };
                GUI.Label(new Rect(16, H - 78, 64, 64), "◀", pad);
                GUI.Label(new Rect(W - 80, H - 78, 64, 64), "▶", pad);
            }
        }
    }
}
