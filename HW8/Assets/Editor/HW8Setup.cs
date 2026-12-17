using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 照 CH09 簡報步驟，自動建立：
///  - 圖片設定成 Sprite
///  - Walk / Jump 的 Animation Clip 與 Animator Controller（9-6）
///  - 雲朵 Prefab（Rigidbody2D Kinematic + Box Collider 2D）（9-3、9-4、9-7）
///  - GameScene：角色、雲朵關卡、終點旗、背景、跟隨相機（9-2 ~ 9-9）
///  - ClearScene：過關畫面 + ClearDirector（9-10）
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
    const string Version = "2";   // 改了場景內容就把版本號加 1，打開專案時會自動重建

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
        SetupSprite("clear", 156, true);
        SetupSprite("title", 200);
        SetupSprite("help", 200);
        SetupSprite("btn_easy", 200); SetupSprite("btn_normal", 200); SetupSprite("btn_hard", 200);
        SetupSprite("wall", 200, false, true);
        SetupSprite("ground", 100, false, true);
        SetupSprite("star", 100);
        SetupSprite("sun", 100);
        SetupSprite("moon", 100);
        if (File.Exists(ImgDir + "/background.png")) AssetDatabase.DeleteAsset(ImgDir + "/background.png");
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

        // 畫面上方的高度顯示（掛在相機底下，跟著相機移動）
        var hud = MakeText("HeightText", font, "NORMAL   0 m / 500 m", new Vector3(0, 4.55f, 10), 0.045f, TextAnchor.UpperCenter, Color.white);
        hud.transform.SetParent(cam.transform, false);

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

        // 導演：依難度用雲朵 Prefab 排出關卡、終點旗、邊界牆（9-7）
        var director = new GameObject("GameDirector").AddComponent<GameDirector>();
        director.cloudPrefab = cloudPrefab;
        director.flagSprite = S("flag");
        director.wallSprite = S("wall");
        director.starSprite = S("star");
        director.moonSprite = S("moon");
        director.sunSprite = S("sun");
        director.groundSprite = S("ground");
        director.cloudSprite = S("cloud");
        director.heightText = hud;
        director.player = player.transform;

        EditorSceneManager.SaveScene(game, GameScenePath);

        // ---------- TitleScene（開始介面＋難度選擇）----------
        var titleScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeCamera(new Color(0.62f, 0.84f, 1f)).transform.position = new Vector3(0, 0, -10);
        Sprite2("title", S("title"), new Vector3(0, 3.3f, 0), 0.9f, 5);
        Sprite2("sun", S("sun"), new Vector3(1.9f, 4.0f, 0), 1f, -8);
        for (int i = 0; i < 5; i++)
            Sprite2("bg_cloud", S("cloud"), new Vector3(-2.6f + i * 1.4f, -4.6f + (i % 2) * 0.3f, 0), 1.3f, -2);
        var heroGo = Sprite2("naiwa", walk1, new Vector3(-1.75f, -3.6f, 0), 1.1f, 6);
        var heroAnim = heroGo.AddComponent<Animator>();
        heroAnim.runtimeAnimatorController = ctrl;
        var titleDirector = new GameObject("TitleDirector").AddComponent<TitleDirector>();
        string[] btnNames = { "btn_easy", "btn_normal", "btn_hard" };
        titleDirector.buttons = new DifficultyButton[3];
        for (int i = 0; i < 3; i++)
        {
            var b = Sprite2(btnNames[i], S(btnNames[i]), new Vector3(0.25f, 1.15f - i * 1.15f, 0), 0.85f, 5);
            var bc = b.AddComponent<BoxCollider2D>();               // 讓滑鼠點得到
            var db = b.AddComponent<DifficultyButton>();
            db.level = i;
            var rec = MakeText("Record", font, "NOT CLEARED", new Vector3(0.55f, -0.3f, 0), 0.022f, TextAnchor.MiddleCenter, Color.white);
            rec.transform.SetParent(b.transform, false);
            db.recordText = rec;
            titleDirector.buttons[i] = db;
        }
        Sprite2("help", S("help"), new Vector3(0.2f, -2.45f, 0), 0.6f, 5);
        EditorSceneManager.SaveScene(titleScene, TitleScenePath);

        // ---------- ClearScene ----------
        var clear = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeCamera(new Color(0.11f, 0.12f, 0.37f)).transform.position = new Vector3(0, 0, -10);
        var cl = new GameObject("clear");
        cl.AddComponent<SpriteRenderer>().sprite = S("clear");
        var dir = new GameObject("ClearDirector");             // 9-10-3 建立空物件並附加導演腳本
        var cd = dir.AddComponent<ClearDirector>();
        cd.resultText = MakeText("ResultText", font, "NORMAL  500 m", new Vector3(0, 1.7f, 0), 0.04f, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.7f));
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

    static TextMesh MakeText(string name, Font font, string text, Vector3 pos, float size, TextAnchor anchor, Color color)
    {
        var go = new GameObject(name);
        var tm = go.AddComponent<TextMesh>();
        tm.font = font;
        tm.text = text;
        tm.fontSize = 96;
        tm.characterSize = size;
        tm.anchor = anchor;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = color;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = font.material;
        mr.sortingOrder = 50;
        go.transform.localPosition = pos;
        return tm;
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
