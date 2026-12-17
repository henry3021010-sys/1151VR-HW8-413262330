using UnityEngine;

// 過關畫面：奶蛙站在終點的雲上一直開心地跳
public class HappyJumper : MonoBehaviour
{
    Rigidbody2D rigid2D;
    Animator animator;
    float jumpForce = 520.0f;
    float wait;

    void Start()
    {
        this.rigid2D = GetComponent<Rigidbody2D>();
        this.animator = GetComponent<Animator>();
    }

    void Update()
    {
        // 落地後稍等一下就再跳一次（使用 AddForce，和遊戲裡一樣）
        if (Mathf.Abs(this.rigid2D.linearVelocity.y) < 0.001f)
        {
            this.animator.speed = 1.0f;
            this.wait += Time.deltaTime;
            if (this.wait > 0.15f)
            {
                this.wait = 0f;
                this.animator.SetTrigger("JumpTrigger");
                this.rigid2D.AddForce(transform.up * this.jumpForce);
                // 每次跳的時候換個方向，看起來更開心
                transform.localScale = new Vector3(-transform.localScale.x, 1, 1);
            }
        }
    }
}
