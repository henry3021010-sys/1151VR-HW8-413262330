using UnityEngine;

// 會左右移動的雲（普通、困難才有）。雲是 Kinematic，用 MovePosition 移動，站在上面的角色會被帶著走
public class CloudMover : MonoBehaviour
{
    public float speed = 1f;
    public float range = 0.8f;
    Rigidbody2D rigid2D;
    Vector2 start;
    float phase;

    void Start()
    {
        this.rigid2D = GetComponent<Rigidbody2D>();
        this.start = transform.position;
        this.phase = Random.value * 6f;
    }

    void FixedUpdate()
    {
        float x = this.start.x + Mathf.Sin(Time.time * this.speed + this.phase) * this.range;
        this.rigid2D.MovePosition(new Vector2(x, this.start.y));
    }
}
