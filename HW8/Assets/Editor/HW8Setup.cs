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

    static HW8Setup()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(GameScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[HW8] 第一次打開專案，自動建立場景、Prefab 與動畫…");
                Build();
            }
        };
    }

    [MenuItem("HW8/重新建立場景與動畫")]
    public static void BuildMenu()
    {
        if (EditorUtility.DisplayDialog("HW8", "要重新建立 GameScene、ClearScene、雲朵 Prefab 和動畫嗎？\n（會覆蓋原本的檔案）", "建立", "取消"))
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
        SetupSprite("background", 100, true);
        SetupSprite("clear", 156, true);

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
        cam.transform.position = new Vector3(0, -3.5f, -10);

        var bg = new GameObject("background");
        var bgsr = bg.AddComponent<SpriteRenderer>();
        bgsr.sprite = S("background");
        bgsr.sortingOrder = -10;
        bg.transform.position = new Vector3(0, 16f, 0);       // 6 x 48 單位，涵蓋 y = -8 ~ 40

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

        // 雲朵關卡（9-7-2 用 Prefab 排出關卡）
        Vector2[] clouds =
        {
            new Vector2(0.0f, -4.3f),
            new Vector2(-1.1f, -2.5f), new Vector2(0.9f, -0.7f), new Vector2(-0.6f, 1.1f), new Vector2(1.3f, 2.9f),
            new Vector2(0.0f, 4.7f), new Vector2(-1.4f, 6.5f), new Vector2(-0.1f, 8.3f), new Vector2(1.4f, 10.1f),
            new Vector2(0.3f, 11.9f), new Vector2(-1.3f, 13.7f), new Vector2(0.2f, 15.5f), new Vector2(1.5f, 17.3f),
            new Vector2(0.2f, 19.1f), new Vector2(-1.3f, 20.9f), new Vector2(-0.1f, 22.7f), new Vector2(1.3f, 24.5f),
            new Vector2(0.1f, 26.3f), new Vector2(-1.4f, 28.1f), new Vector2(-0.3f, 29.9f), new Vector2(1.1f, 31.7f),
            new Vector2(0.0f, 33.5f),
        };
        var cloudsParent = new GameObject("clouds");
        foreach (var p in clouds)
        {
            var c = (GameObject)PrefabUtility.InstantiatePrefab(cloudPrefab, game);
            c.transform.position = new Vector3(p.x, p.y, 0);
            c.transform.SetParent(cloudsParent.transform, true);
        }

        // 終點旗（9-7-3、9-9-2 Trigger 模式）
        var flag = new GameObject("flag");
        var fsr = flag.AddComponent<SpriteRenderer>();
        fsr.sprite = S("flag");
        fsr.sortingOrder = 1;
        var fcol = flag.AddComponent<BoxCollider2D>();
        fcol.size = new Vector2(0.7f, 1.3f);
        fcol.isTrigger = true;
        flag.transform.position = new Vector3(0.25f, 34.35f, 0);

        EditorSceneManager.SaveScene(game, GameScenePath);

        // ---------- ClearScene ----------
        var clear = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeCamera(new Color(0.11f, 0.12f, 0.37f)).transform.position = new Vector3(0, 0, -10);
        var cl = new GameObject("clear");
        cl.AddComponent<SpriteRenderer>().sprite = S("clear");
        var dir = new GameObject("ClearDirector");             // 9-10-3 建立空物件並附加導演腳本
        dir.AddComponent<ClearDirector>();
        EditorSceneManager.SaveScene(clear, ClearScenePath);

        // ---------- 9-10-4 登錄場景 ----------
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(GameScenePath, true),
            new EditorBuildSettingsScene(ClearScenePath, true),
        };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(GameScenePath);
        Debug.Log("[HW8] 完成！已開啟 GameScene，按 Play 就能玩。");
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

    static void SetupSprite(string name, float ppu, bool big = false)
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
