using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// 9-5 用輸入控制角色動作 / 9-6 動畫 / 9-9 碰撞偵測 / 9-10 切換場景 / 9-11 手機操作
public class PlayerController : MonoBehaviour
{
    Rigidbody2D rigid2D;
    Animator animator;
    float jumpForce = 680.0f;     // 跳躍的力量
    float walkForce = 30.0f;      // 左右移動的力量
    float maxWalkSpeed = 2.0f;    // 最高移動速度
    float threshold = 0.2f;       // 手機傾斜的門檻值
    public const float GoalStaySeconds = 2.0f;  // 要在終點停留的秒數
    public float goalTimer = -1f; // 在終點停留了幾秒（-1 = 不在終點）

    void Start()
    {
        Application.targetFrameRate = 60;
        this.rigid2D = GetComponent<Rigidbody2D>();
        this.animator = GetComponent<Animator>();
    }

    void Update()
    {
        // 跳躍：按空白鍵（或點擊畫面），而且 Y 方向速度為 0（站在雲上）時才能跳
        bool tap = Input.GetMouseButtonDown(0) &&
                   !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());  // 點到「回主頁」按鈕時不跳
        if ((Input.GetKeyDown(KeyCode.Space) || tap) &&
            Mathf.Abs(this.rigid2D.linearVelocity.y) < 0.001f)
        {
            this.animator.SetTrigger("JumpTrigger");
            this.rigid2D.AddForce(transform.up * this.jumpForce);
        }

        // 左右移動：方向鍵，或手機左右傾斜
        int key = 0;
        if (Input.GetKey(KeyCode.RightArrow)) key = 1;
        if (Input.GetKey(KeyCode.LeftArrow)) key = -1;
        if (Input.acceleration.x > this.threshold) key = 1;
        if (Input.acceleration.x < -this.threshold) key = -1;

        // 角色的速度
        float speedx = Mathf.Abs(this.rigid2D.linearVelocity.x);

        // 限制速度
        if (speedx < this.maxWalkSpeed)
        {
            this.rigid2D.AddForce(transform.right * key * this.walkForce);
        }

        // 依照移動方向翻轉角色
        if (key != 0)
        {
            transform.localScale = new Vector3(key, 1, 1);
        }

        // 讓動畫速度跟移動速度成正比（跳躍中用正常速度）
        if (Mathf.Abs(this.rigid2D.linearVelocity.y) < 0.001f)
        {
            this.animator.speed = speedx / 2.0f;
        }
        else
        {
            this.animator.speed = 1.0f;
        }

        // 掉下去不會重來：會落在下面的雲或地面上，可以繼續往上跳

        // 在終點停留 2 秒才算過關
        if (this.goalTimer >= 0f)
        {
            this.goalTimer += Time.deltaTime;
            if (this.goalTimer >= GoalStaySeconds)
            {
                GameSettings.SaveClear(Time.timeSinceLevelLoad);
                SceneManager.LoadScene("ClearScene");
            }
        }
    }

    // 進入終點區（終點旗所在的金色雲上方，Trigger）開始計時
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.name != "goal_zone") return;
        Debug.Log("抵達終點，停留 2 秒過關");
        this.goalTimer = 0f;
    }

    // 離開終點區就重新計時
    void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.name != "goal_zone") return;
        this.goalTimer = -1f;
    }
}
