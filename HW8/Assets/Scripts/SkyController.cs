using UnityEngine;

// 天空顏色：越接近終點越暗，從白天 → 黃昏 → 夜晚
public class SkyController : MonoBehaviour
{
    static readonly Color[] Stops =
    {
        new Color(0.75f, 0.90f, 1.00f),   // 白天
        new Color(0.49f, 0.77f, 1.00f),
        new Color(1.00f, 0.70f, 0.54f),   // 黃昏
        new Color(0.48f, 0.36f, 0.71f),
        new Color(0.10f, 0.11f, 0.30f),   // 夜晚
    };

    Camera cam;

    void Start()
    {
        this.cam = GetComponent<Camera>();
    }

    void Update()
    {
        float p = Mathf.InverseLerp(GameSettings.StartY, GameSettings.GoalY, transform.position.y);
        float k = Mathf.Clamp01(p) * (Stops.Length - 1);
        int i = Mathf.Min(Mathf.FloorToInt(k), Stops.Length - 2);
        this.cam.backgroundColor = Color.Lerp(Stops[i], Stops[i + 1], k - i);
    }
}
