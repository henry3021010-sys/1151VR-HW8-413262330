using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEditor.Events;

/// <summary>
/// 照 CH09 簡報步驟，自動建立：
///  - 圖片設定成 Sprite
///  - Walk / Jump 的 Animation Clip 與 Animator Controller（9-6）
///  - 雲朵 Prefab（Rigidbody2D Kinematic + Box Collider 2D）（9-3、9-4、9-7）
///  - GameScene：角色、雲朵關卡、終點旗、背景、跟隨相機（9-2 ~ 9-9）
///  - TitleScene：選擇難度（白底黑字按鈕）
///  - ClearScene：彈出「過關！」＋奶蛙在終點一直開心跳 + ClearDirector（9-10）
///  - Build Settings 註冊場景（9-10-4）
/// 專案第一次打開時如果還沒有 GameScene 會自動執行；也可以從選單「HW8 > 重新建立場景與動畫」手動執行。
/// </summary>
[InitializeOnLoad]
public static class HW8Setup
{
    const string ImgDir = "Assets/Images";
    const string AnimDir = "Assets/Animations";
    const string PrefabDir = "Assets/Prefabs";
    const string SceneDir = "Assets/Scenes";
    const string GameScenePath = SceneDir + "/GameScene.unity";
    const string ClearScenePath = SceneDir + "/ClearScene.unity";
    const string TitleScenePath = SceneDir + "/TitleScene.unity";
    const string VersionFile = "ProjectSettings/HW8SetupVersion.txt";
    const string Version = "3";   // 改了場景內容就把版本號加 1，打開專案時會自動重建

    static HW8Setup()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            string have = File.Exists(VersionFile) ? File.ReadAllText(VersionFile).Trim() : "";
            if (have != Version || !File.Exists(GameScenePath) || !File.Exists(TitleScenePath))
            {
                Debug.Log("[HW8] 自動建立場景、Prefab 與動畫（版本 " + Version + "）…");
                Build();
            }
        };
    }

    [MenuItem("HW8/重新建立場景與動畫")]
    public static void BuildMenu()
    {
        if (EditorUtility.DisplayDialog("HW8", "要重新建立 TitleScene、GameScene、ClearScene、雲朵 Prefab 和動畫嗎？\n（會覆蓋原本的檔案）", "建立", "取消"))
            Build();
    }

    public static void Build()
    {
        EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
        PlayerSettings.companyName = "HW8";
        PlayerSettings.productName = "奶蛙踩雲朵";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

        Directory.CreateDirectory(AnimDir);
        Directory.CreateDirectory(PrefabDir);
        Directory.CreateDirectory(SceneDir);

        // ---------- 圖片 → Sprite ----------
        SetupSprite("naiwa_walk1", 250); SetupSprite("naiwa_walk2", 250); SetupSprite("naiwa_walk3", 250);
        SetupSprite("naiwa_jump1", 250); SetupSprite("naiwa_jump2", 250); SetupSprite("naiwa_jump3", 250);
        SetupSprite("cloud", 200);
        SetupSprite("flag", 200);
        SetupSprite("btn_easy", 100); SetupSprite("btn_normal", 100); SetupSprite("btn_hard", 100);
        SetupSprite("btn_home", 100);
        SetupSprite("clear_text", 100);
        SetupSprite("hint", 100);
        SetupSprite("help", 100);
        SetupSprite("ground", 100, false, true);
        SetupSprite("star", 100);
        SetupSprite("sun", 100);
        SetupSprite("moon", 100);
        foreach (var old in new[] { "background", "title", "wall", "clear" })
            if (File.Exists(ImgDir + "/" + old + ".png")) AssetDatabase.DeleteAsset(ImgDir + "/" + old + ".png");
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Sprite walk1 = S("naiwa_walk1"), walk2 = S("naiwa_walk2"), walk3 = S("naiwa_walk3");
        Sprite jump1 = S("naiwa_jump1"), jump2 = S("naiwa_jump2"), jump3 = S("naiwa_jump3");

        // ---------- 9-6 動畫 ----------
        var walkClip = MakeClip("Walk", true,
            (0.00f, walk1), (0.12f, walk2), (0.24f, walk3), (0.36f, walk2), (0.48f, walk1));
        var jumpClip = MakeClip("Jump", false,
            (0.00f, jump1), (0.08f, jump2), (0.30f, jump3), (0.60f, jump3));

        string ctrlPath = AnimDir + "/naiwa.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("JumpTrigger", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;
        var walkState = sm.AddState("Walk", new Vector3(300, 100, 0));
        walkState.motion = walkClip;
        var jumpState = sm.AddState("Jump", new Vector3(300, 220, 0));
        jumpState.motion = jumpClip;
        sm.defaultState = walkState;
        // Walk → Jump：JumpTrigger 觸發時立刻切換
        var toJump = walkState.AddTransition(jumpState);
        toJump.AddCondition(AnimatorConditionMode.If, 0, "JumpTrigger");
        toJump.hasExitTime = false;
        toJump.duration = 0;
        // Jump → Walk：播完自動回到 Walk
        var toWalk = jumpState.AddTransition(walkState);
        toWalk.hasExitTime = true;
        toWalk.exitTime = 1f;
        toWalk.duration = 0;
        EditorUtility.SetDirty(ctrl);

        // ---------- 9-7 雲朵 Prefab ----------
        var cloudGo = new GameObject("cloud");
        var csr = cloudGo.AddComponent<SpriteRenderer>();
        csr.sprite = S("cloud");
        var crb = cloudGo.AddComponent<Rigidbody2D>();
        crb.bodyType = RigidbodyType2D.Kinematic;          // 9-3-5 雲朵不受重力影響
        var cbox = cloudGo.AddComponent<BoxCollider2D>();   // 9-4-3 調整雲朵的碰撞體
        cbox.size = new Vector2(1.25f, 0.36f);
        cbox.offset = new Vector2(0f, 0.02f);
        cbox.usedByEffector = true;                         // 從下面往上跳可以穿過，落下時踩得住
        var eff = cloudGo.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true;
        eff.surfaceArc = 160f;
        string cloudPrefabPath = PrefabDir + "/cloud.prefab";
        var cloudPrefab = PrefabUtility.SaveAsPrefabAsset(cloudGo, cloudPrefabPath);
        Object.DestroyImmediate(cloudGo);

        // ---------- GameScene ----------
        var game = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cam = MakeCamera(new Color(0.75f, 0.9f, 1f));
        cam.gameObject.AddComponent<CameraController>();    // 9-8 相機跟隨
        cam.gameObject.AddComponent<SkyController>();       // 越高天空越暗
        cam.transform.position = new Vector3(0, -3.5f, -10);

        // 角色（9-3-2 Physics 設定）
        var player = new GameObject("naiwa");
        var psr = player.AddComponent<SpriteRenderer>();
        psr.sprite = walk1;
        psr.sortingOrder = 5;
        var prb = player.AddComponent<Rigidbody2D>();
        prb.gravityScale = 3f;                                // 9-5-3 Gravity Scale = 3
        prb.constraints = RigidbodyConstraints2D.FreezeRotation; // 9-4-2 防止角色轉動
        prb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var pcol = player.AddComponent<CircleCollider2D>();   // 9-4-2 碰撞體貼合腳邊
        pcol.radius = 0.3f;
        pcol.offset = new Vector2(0f, -0.26f);
        var anim = player.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        player.AddComponent<PlayerController>();
        player.transform.position = new Vector3(0, -3.5f, 0);

        // 導演：依難度用雲朵 Prefab 排出關卡、終點旗、空氣牆（9-7）
        var director = new GameObject("GameDirector").AddComponent<GameDirector>();
        director.cloudPrefab = cloudPrefab;
        director.flagSprite = S("flag");
        director.starSprite = S("star");
        director.moonSprite = S("moon");
        director.sunSprite = S("sun");
        director.groundSprite = S("ground");
        director.cloudSprite = S("cloud");
        director.player = player.transform;

        // UI：左上高度、右上「回主頁」
        var gameCanvas = MakeCanvas(cam);
        var hud = MakeText(gameCanvas, "HeightText", font, "0 m / 500 m", 64, new Vector2(0, 1), new Vector2(40, -40), new Vector2(700, 200));
        director.heightText = hud;
        var home = MakeButton(gameCanvas, "HomeButton", S("btn_home"), new Vector2(1, 1), new Vector2(-30, -36), 300);
        UnityEventTools.AddPersistentListener(home.onClick, director.GoHome);
        MakeEventSystem();

        EditorSceneManager.SaveScene(game, GameScenePath);

        // ---------- TitleScene（選擇難度）----------
        var titleScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var tcam = MakeCamera(new Color(0.62f, 0.84f, 1f));
        tcam.transform.position = new Vector3(0, 0, -10);
        Sprite2("sun", S("sun"), new Vector3(1.6f, 3.7f, 0), 0.9f, -8);
        for (int i = 0; i < 5; i++)
            Sprite2("bg_cloud", S("cloud"), new Vector3(-2.6f + i * 1.3f, -4.7f + (i % 2) * 0.3f, 0), 1.2f, -2);
        var heroGo = Sprite2("naiwa", walk1, new Vector3(-1.5f, -3.55f, 0), 1.1f, 6);
        heroGo.AddComponent<Animator>().runtimeAnimatorController = ctrl;

        var titleDirector = new GameObject("TitleDirector").AddComponent<TitleDirector>();
        var tcanvas = MakeCanvas(tcam);
        string[] btnNames = { "btn_easy", "btn_normal", "btn_hard" };
        titleDirector.buttons = new RectTransform[3];
        for (int i = 0; i < 3; i++)
        {
            var b = MakeButton(tcanvas, btnNames[i], S(btnNames[i]), new Vector2(0.5f, 0.5f), new Vector2(0, 380 - i * 250), 720);
            UnityEventTools.AddIntPersistentListener(b.onClick, titleDirector.StartLevel, i);
            titleDirector.buttons[i] = (RectTransform)b.transform;
        }
        MakeImage(tcanvas, "help", S("help"), new Vector2(0.5f, 0.5f), new Vector2(0, -360), 720);
        MakeEventSystem();
        EditorSceneManager.SaveScene(titleScene, TitleScenePath);

        // ---------- ClearScene（彈出「過關！」＋奶蛙在終點一直開心跳）----------
        var clear = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var ccam = MakeCamera(new Color(0.10f, 0.11f, 0.30f));   // 終點的夜空
        ccam.transform.position = new Vector3(0, 0, -10);
        var rnd = new System.Random(5);
        for (int i = 0; i < 60; i++)
        {
            var st = Sprite2("star", S("star"), new Vector3((float)rnd.NextDouble() * 5.6f - 2.8f, (float)rnd.NextDouble() * 10f - 5f, 0), 0.3f + (float)rnd.NextDouble() * 0.5f, -7);
            st.GetComponent<SpriteRenderer>().color = new Color(1, 1, 1, 0.5f + (float)rnd.NextDouble() * 0.5f);
        }
        Sprite2("moon", S("moon"), new Vector3(-1.4f, 3.3f, 0), 1.2f, -8);
        var goalCloud = (GameObject)PrefabUtility.InstantiatePrefab(cloudPrefab, clear);
        goalCloud.name = "goal_cloud";
        goalCloud.transform.position = new Vector3(0, -2.2f, 0);
        goalCloud.transform.localScale = new Vector3(3.0f, 1f, 1f);
        goalCloud.GetComponent<SpriteRenderer>().color = new Color(1f, 0.88f, 0.45f);
        Sprite2("flag", S("flag"), new Vector3(1.2f, -1.34f, 0), 1f, 1);

        var happy = new GameObject("naiwa");
        var hsr = happy.AddComponent<SpriteRenderer>();
        hsr.sprite = jump3;
        hsr.sortingOrder = 5;
        var hrb = happy.AddComponent<Rigidbody2D>();
        hrb.gravityScale = 3f;
        hrb.constraints = RigidbodyConstraints2D.FreezeRotation;
        var hcol = happy.AddComponent<CircleCollider2D>();
        hcol.radius = 0.3f;
        hcol.offset = new Vector2(0f, -0.26f);
        happy.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        happy.AddComponent<HappyJumper>();
        happy.transform.position = new Vector3(-0.3f, -1.4f, 0);

        var cd = new GameObject("ClearDirector").AddComponent<ClearDirector>();   // 9-10-3 空物件 + 導演腳本
        var ccanvas = MakeCanvas(ccam);
        var title = MakeImage(ccanvas, "ClearText", S("clear_text"), new Vector2(0.5f, 0.5f), new Vector2(0, 430), 820);
        title.gameObject.AddComponent<PopIn>();
        var hint = MakeImage(ccanvas, "Hint", S("hint"), new Vector2(0.5f, 0f), new Vector2(0, 170), 760);
        hint.gameObject.AddComponent<PopIn>().delay = 0.7f;
        var chome = MakeButton(ccanvas, "HomeButton", S("btn_home"), new Vector2(1, 1), new Vector2(-30, -36), 300);
        UnityEventTools.AddPersistentListener(chome.onClick, cd.GoHome);
        MakeEventSystem();
        EditorSceneManager.SaveScene(clear, ClearScenePath);

        // ---------- 9-10-4 登錄場景 ----------
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(TitleScenePath, true),
            new EditorBuildSettingsScene(GameScenePath, true),
            new EditorBuildSettingsScene(ClearScenePath, true),
        };

        File.WriteAllText(VersionFile, Version);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(TitleScenePath);
        Debug.Log("[HW8] 完成！已開啟 TitleScene，按 Play 就能玩。");
    }

    static Camera MakeCamera(Color bg)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        go.AddComponent<AudioListener>();
        return cam;
    }

    static GameObject Sprite2(string name, Sprite sp, Vector3 pos, float scale, int order)
    {
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = order;
        go.transform.position = pos;
        go.transform.localScale = new Vector3(scale, scale, 1);
        return go;
    }

    // ---------- UI（Canvas 跟著相機，畫面一律是 1080 x 1920 直式）----------
    static Canvas MakeCanvas(Camera cam)
    {
        cam.gameObject.AddComponent<PortraitCamera>();          // 固定手機直式比例
        var go = new GameObject("Canvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1f;
        canvas.sortingOrder = 100;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static void MakeEventSystem()
    {
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }

    static RectTransform Place(GameObject go, Canvas canvas, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        go.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static Image MakeImage(Canvas canvas, string name, Sprite sp, Vector2 anchor, Vector2 pos, float width)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var img = go.AddComponent<Image>();
        img.sprite = sp;
        img.raycastTarget = false;
        float h = width * sp.rect.height / sp.rect.width;
        Place(go, canvas, anchor, pos, new Vector2(width, h));
        return img;
    }

    static Button MakeButton(Canvas canvas, string name, Sprite sp, Vector2 anchor, Vector2 pos, float width)
    {
        var img = MakeImage(canvas, name, sp, anchor, pos, width);
        img.raycastTarget = true;
        var btn = img.gameObject.AddComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        btn.colors = colors;
        return btn;
    }

    static Text MakeText(Canvas canvas, string name, Font font, string text, int size, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var t = go.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.UpperLeft;
        t.raycastTarget = false;
        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0.2f, 0.25f, 0.45f, 0.9f);
        outline.effectDistance = new Vector2(3, -3);
        Place(go, canvas, anchor, pos, box);
        return t;
    }

    static void SetupSprite(string name, float ppu, bool big = false, bool tiled = false)
    {
        string path = ImgDir + "/" + name + ".png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti == null) { Debug.LogError("[HW8] 找不到圖片 " + path); return; }
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = ppu;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.filterMode = FilterMode.Bilinear;
        ti.maxTextureSize = big ? 8192 : 2048;
        ti.textureCompression = big ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
        if (tiled)
        {
            var st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;   // Tiled 繪製模式需要 Full Rect
            ti.SetTextureSettings(st);
            ti.wrapMode = TextureWrapMode.Repeat;
        }
        ti.SaveAndReimport();
    }

    static Sprite S(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ImgDir + "/" + name + ".png");

    static AnimationClip MakeClip(string name, bool loop, params (float t, Sprite s)[] keys)
    {
        string path = AnimDir + "/" + name + ".anim";
        AssetDatabase.DeleteAsset(path);
        var clip = new AnimationClip { frameRate = 25 };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var frames = new ObjectReferenceKeyframe[keys.Length];
        for (int i = 0; i < keys.Length; i++)
            frames[i] = new ObjectReferenceKeyframe { time = keys[i].t, value = keys[i].s };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }
}
