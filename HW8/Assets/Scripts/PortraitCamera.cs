using UnityEngine;

// 把畫面固定成手機直式（9:16），不論視窗多寬，兩旁都用黑色填滿，不會多出延伸空間
[RequireComponent(typeof(Camera))]
public class PortraitCamera : MonoBehaviour
{
    const float Aspect = 9f / 16f;
    Camera cam;
    static Camera bars;

    void Awake()
    {
        this.cam = GetComponent<Camera>();
        if (bars == null)
        {
            var go = new GameObject("LetterboxBars");
            bars = go.AddComponent<Camera>();
            bars.depth = -100;
            bars.cullingMask = 0;
            bars.clearFlags = CameraClearFlags.SolidColor;
            bars.backgroundColor = Color.black;
        }
        Apply();
    }

    void Update()
    {
        Apply();
    }

    void Apply()
    {
        float screen = (float)Screen.width / Screen.height;
        if (screen > Aspect)
        {
            float w = Aspect / screen;
            this.cam.rect = new Rect((1f - w) / 2f, 0f, w, 1f);
        }
        else
        {
            float h = screen / Aspect;
            this.cam.rect = new Rect(0f, (1f - h) / 2f, 1f, h);
        }
    }
}
