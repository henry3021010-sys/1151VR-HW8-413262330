using UnityEngine;

// 「過關！」字樣彈出來的效果：由小放大、稍微超過再回彈，之後輕輕上下浮動
public class PopIn : MonoBehaviour
{
    public float delay = 0.2f;
    float t;
    Vector3 basePos;

    void Start()
    {
        this.basePos = transform.localPosition;
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        this.t += Time.deltaTime;
        float k = Mathf.Clamp01((this.t - this.delay) / 0.45f);
        // 回彈曲線（easeOutBack）
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float s = k <= 0f ? 0f : 1f + c3 * Mathf.Pow(k - 1f, 3) + c1 * Mathf.Pow(k - 1f, 2);
        transform.localScale = new Vector3(s, s, 1);
        if (k >= 1f)
        {
            transform.localPosition = this.basePos + new Vector3(0, Mathf.Sin((this.t - this.delay) * 3f) * 12f, 0);
        }
    }
}
