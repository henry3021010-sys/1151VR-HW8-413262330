using UnityEngine;
using UnityEngine.SceneManagement;

// 遊戲場景的導演：依照選擇的難度，用雲朵 Prefab 排出關卡、放終點旗和左右邊界牆，並更新高度顯示
public class GameDirector : MonoBehaviour
{
    public GameObject cloudPrefab;
    public Sprite flagSprite, wallSprite, starSprite, moonSprite, sunSprite, groundSprite, cloudSprite;
    public TextMesh heightText;
    public Transform player;

    const float WallX = 2.7f;      // 左右邊界牆的位置

    void Awake()
    {
        var d = GameSettings.Current;
        float goalY = GameSettings.GoalY;
        Random.InitState(20261218 + GameSettings.Selected);   // 每個難度的關卡固定

        // ---------- 雲朵關卡 ----------
        var parent = new GameObject("clouds").transform;
        MakeCloud(parent, 0f, GameSettings.StartY - 0.8f, 1.25f, 0f);   // 角色腳下的第一朵
        float y = GameSettings.StartY - 0.8f;
        float x = 0f;
        float limit = WallX - 0.3f - 0.65f * d.CloudScale;       // 雲朵不要卡進牆裡
        while (true)
        {
            float ny = y + Random.Range(d.GapMin, d.GapMax);
            if (goalY - ny < d.GapMin) break;
            y = ny;
            x = NextX(x, d.Spread, limit);
            float speed = Random.value < d.MoveRate ? d.MoveSpeed : 0f;
            MakeCloud(parent, x, y, d.CloudScale, speed);
        }
        // 最後一朵離終點太遠就在中間補一朵，保證跳得上去
        if (goalY - y > d.GapMax)
        {
            y += (goalY - y) / 2f;
            x = NextX(x, d.Spread, limit);
            MakeCloud(parent, x, y, d.CloudScale, 0f);
        }

        // ---------- 終點：金色大雲 + 終點旗（Trigger）----------
        var goalCloud = MakeCloud(parent, 0f, goalY, 3.0f, 0f);
        goalCloud.name = "goal_cloud";
        goalCloud.GetComponent<SpriteRenderer>().color = new Color(1f, 0.88f, 0.45f);

        var flag = new GameObject("flag");
        var fsr = flag.AddComponent<SpriteRenderer>();
        fsr.sprite = flagSprite;
        fsr.sortingOrder = 1;
        var fcol = flag.AddComponent<BoxCollider2D>();
        fcol.isTrigger = true;
        fcol.size = new Vector2(0.7f, 1.3f);
        flag.transform.position = new Vector3(0.6f, goalY + 0.86f, 0);
        MakeLabel("GOAL", new Vector3(0.6f, goalY + 2.0f, 0), 0.09f, new Color(1f, 0.85f, 0.3f));

        // ---------- 左右邊界牆 ----------
        float top = goalY + 12f, bottom = GameSettings.StartY - 8f;
        var noFriction = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
        for (int side = -1; side <= 1; side += 2)
        {
            var wall = new GameObject(side < 0 ? "wall_left" : "wall_right");
            var wsr = wall.AddComponent<SpriteRenderer>();
            wsr.sprite = wallSprite;
            wsr.drawMode = SpriteDrawMode.Tiled;
            wsr.size = new Vector2(0.6f, top - bottom);
            wsr.sortingOrder = 3;
            var wcol = wall.AddComponent<BoxCollider2D>();
            wcol.size = new Vector2(0.5f, top - bottom);
            wcol.sharedMaterial = noFriction;
            wall.transform.position = new Vector3(side * WallX, (top + bottom) / 2f, 0);
        }

        // ---------- 地面 ----------
        var ground = new GameObject("ground");
        var gsr = ground.AddComponent<SpriteRenderer>();
        gsr.sprite = groundSprite;
        gsr.drawMode = SpriteDrawMode.Tiled;
        gsr.size = new Vector2(16f, 1.6f);
        gsr.sortingOrder = -4;
        var gcol = ground.AddComponent<BoxCollider2D>();
        gcol.size = new Vector2(2 * WallX, 1.0f);
        gcol.offset = new Vector2(0, -0.1f);
        ground.transform.position = new Vector3(0, GameSettings.StartY - 2.0f, 0);

        // ---------- 背景裝飾：太陽、遠方雲、星星、月亮 ----------
        Deco("sun", sunSprite, new Vector3(1.6f, GameSettings.StartY + 2.5f, 0), 1f, -8, Color.white);
        Deco("moon", moonSprite, new Vector3(-1.3f, goalY + 3.0f, 0), 1.2f, -8, Color.white);
        for (int i = 0; i < 16; i++)
        {
            float py = Mathf.Lerp(GameSettings.StartY, goalY * 0.6f, Random.value);
            Deco("bg_cloud", cloudSprite, new Vector3(Random.Range(-3f, 3f), py, 0), Random.Range(0.5f, 0.9f), -6, new Color(1, 1, 1, 0.3f));
        }
        for (int i = 0; i < 90; i++)
        {
            float py = Mathf.Lerp(Mathf.Lerp(GameSettings.StartY, goalY, 0.55f), goalY + 8f, Random.value);
            float a = Mathf.InverseLerp(goalY * 0.45f, goalY, py);
            Deco("star", starSprite, new Vector3(Random.Range(-6f, 6f), py, 0), Random.Range(0.3f, 0.8f), -7, new Color(1, 1, 1, Mathf.Clamp01(a)));
        }
    }

    float NextX(float x, float spread, float limit)
    {
        float dx = Random.Range(0.6f, spread) * (Random.value < 0.5f ? -1 : 1);
        if (Mathf.Abs(x + dx) > limit) dx = -dx;
        return Mathf.Clamp(x + dx, -limit, limit);
    }

    GameObject MakeCloud(Transform parent, float x, float y, float scale, float moveSpeed)
    {
        var c = Instantiate(cloudPrefab, new Vector3(x, y, 0), Quaternion.identity, parent);
        c.name = "cloud";
        c.transform.localScale = new Vector3(scale, 1f, 1f);
        if (moveSpeed > 0f)
        {
            var mover = c.AddComponent<CloudMover>();
            mover.speed = moveSpeed;
            mover.range = Mathf.Max(0.2f, (WallX - 0.3f - 0.65f * scale) - Mathf.Abs(x));
            mover.range = Mathf.Min(mover.range, 1.0f);
            c.GetComponent<SpriteRenderer>().color = new Color(0.8f, 0.92f, 1f);
        }
        return c;
    }

    void Deco(string name, Sprite sp, Vector3 pos, float scale, int order, Color color)
    {
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = order;
        sr.color = color;
        go.transform.position = pos;
        go.transform.localScale = new Vector3(scale, scale, 1);
    }

    void MakeLabel(string text, Vector3 pos, float size, Color color)
    {
        var go = new GameObject("label_" + text);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = color;
        if (heightText != null)
        {
            tm.font = heightText.font;
            go.GetComponent<MeshRenderer>().sharedMaterial = heightText.GetComponent<MeshRenderer>().sharedMaterial;
        }
        go.GetComponent<MeshRenderer>().sortingOrder = 4;
        go.transform.position = pos;
    }

    void Update()
    {
        // 高度顯示（1 單位 = 10 公尺）
        var d = GameSettings.Current;
        int meters = Mathf.Clamp(Mathf.FloorToInt((player.position.y - GameSettings.StartY) * 10f), 0, d.GoalMeters);
        if (heightText != null)
        {
            heightText.text = d.Name + "   " + meters + " m / " + d.GoalMeters + " m\nTIME " + GameSettings.FormatTime(Time.timeSinceLevelLoad);
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SceneManager.LoadScene("TitleScene");
        }
    }
}
