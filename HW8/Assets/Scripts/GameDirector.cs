using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 遊戲場景的導演：依照選擇的難度，用雲朵 Prefab 排出關卡、放終點旗和左右空氣牆，並更新高度顯示
public class GameDirector : MonoBehaviour
{
    public GameObject cloudPrefab;
    public Sprite flagSprite, starSprite, moonSprite, sunSprite, groundSprite, cloudSprite;
    public Text heightText;
    public Transform player;
    PlayerController playerController;

    // 直式畫面：相機 Size 5、比例 9:16 → 看得到的寬度是 5.625，左右邊緣在 ±2.8125
    const float EdgeX = 2.8125f;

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
        float limit = EdgeX - 0.1f - 0.65f * d.CloudScale;       // 雲朵整朵都在畫面內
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
        flag.transform.position = new Vector3(0.6f, goalY + 0.86f, 0);

        // 終點區（Trigger）：整朵金色雲的上方，進來後停留 2 秒就過關
        var zone = new GameObject("goal_zone");
        var zcol = zone.AddComponent<BoxCollider2D>();
        zcol.isTrigger = true;
        zcol.size = new Vector2(3.6f, 1.6f);
        zone.transform.position = new Vector3(0f, goalY + 1.0f, 0);

        // ---------- 左右空氣牆（看不見，只有 Collider）----------
        float top = goalY + 12f, bottom = GameSettings.StartY - 8f;
        var noFriction = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
        for (int side = -1; side <= 1; side += 2)
        {
            var wall = new GameObject(side < 0 ? "air_wall_left" : "air_wall_right");
            var wcol = wall.AddComponent<BoxCollider2D>();
            wcol.size = new Vector2(1f, top - bottom);
            wcol.sharedMaterial = noFriction;
            wall.transform.position = new Vector3(side * (EdgeX + 0.5f), (top + bottom) / 2f, 0);
        }

        // ---------- 地面 ----------
        var ground = new GameObject("ground");
        var gsr = ground.AddComponent<SpriteRenderer>();
        gsr.sprite = groundSprite;
        gsr.drawMode = SpriteDrawMode.Tiled;
        gsr.size = new Vector2(16f, 1.6f);
        gsr.sortingOrder = -4;
        var gcol = ground.AddComponent<BoxCollider2D>();
        gcol.size = new Vector2(2 * EdgeX, 1.0f);
        gcol.offset = new Vector2(0, -0.1f);
        ground.transform.position = new Vector3(0, GameSettings.StartY - 2.0f, 0);

        // ---------- 背景裝飾：太陽、遠方雲、星星、月亮 ----------
        Deco("sun", sunSprite, new Vector3(1.5f, GameSettings.StartY + 2.8f, 0), 0.8f, -8, Color.white);
        Deco("moon", moonSprite, new Vector3(-1.3f, goalY + 3.0f, 0), 1.2f, -8, Color.white);
        for (int i = 0; i < 16; i++)
        {
            float py = Mathf.Lerp(GameSettings.StartY, goalY * 0.6f, Random.value);
            Deco("bg_cloud", cloudSprite, new Vector3(Random.Range(-2.8f, 2.8f), py, 0), Random.Range(0.5f, 0.9f), -6, new Color(1, 1, 1, 0.3f));
        }
        for (int i = 0; i < 90; i++)
        {
            float py = Mathf.Lerp(Mathf.Lerp(GameSettings.StartY, goalY, 0.55f), goalY + 8f, Random.value);
            float a = Mathf.InverseLerp(goalY * 0.45f, goalY, py);
            Deco("star", starSprite, new Vector3(Random.Range(-2.8f, 2.8f), py, 0), Random.Range(0.3f, 0.8f), -7, new Color(1, 1, 1, Mathf.Clamp01(a)));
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
            mover.range = Mathf.Max(0.2f, (EdgeX - 0.1f - 0.65f * scale) - Mathf.Abs(x));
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

    void Update()
    {
        // 高度顯示（1 單位 = 10 公尺）
        var d = GameSettings.Current;
        int meters = Mathf.Clamp(Mathf.FloorToInt((player.position.y - GameSettings.StartY) * 10f), 0, d.GoalMeters);
        if (this.playerController == null) this.playerController = player.GetComponent<PlayerController>();
        if (heightText != null)
        {
            heightText.text = meters + " m / " + d.GoalMeters + " m\n" + d.Name + "   " + GameSettings.FormatTime(Time.timeSinceLevelLoad);
            float stay = this.playerController != null ? this.playerController.goalTimer : -1f;
            if (stay >= 0f)
            {
                // 在終點時顯示倒數
                heightText.text += "\nGOAL! HOLD " + Mathf.Max(0f, PlayerController.GoalStaySeconds - stay).ToString("0.0") + " s";
            }
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            GoHome();
        }
    }

    // 「回主頁」按鈕的 OnClick 會呼叫這裡
    public void GoHome()
    {
        SceneManager.LoadScene("TitleScene");
    }
}
