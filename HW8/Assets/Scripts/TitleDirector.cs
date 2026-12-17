using UnityEngine;
using UnityEngine.SceneManagement;

// 開始介面的導演：點難度按鈕（UI Button）或按鍵盤 1/2/3、↑↓ + Enter 選擇難度
public class TitleDirector : MonoBehaviour
{
    public RectTransform[] buttons;
    int cursor;

    void Start()
    {
        this.cursor = GameSettings.Selected;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) StartLevel(0);
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) StartLevel(1);
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) StartLevel(2);
        if (Input.GetKeyDown(KeyCode.UpArrow)) this.cursor = Mathf.Max(0, this.cursor - 1);
        if (Input.GetKeyDown(KeyCode.DownArrow)) this.cursor = Mathf.Min(2, this.cursor + 1);
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) StartLevel(this.cursor);

        // 鍵盤游標所在的按鈕稍微放大
        for (int i = 0; i < this.buttons.Length; i++)
        {
            if (this.buttons[i] == null) continue;
            float s = (i == this.cursor) ? 1.05f : 1f;
            this.buttons[i].localScale = new Vector3(s, s, 1);
        }
    }

    // 難度按鈕的 OnClick 會呼叫這裡（0 = 簡單、1 = 普通、2 = 困難）
    public void StartLevel(int level)
    {
        GameSettings.Selected = level;
        SceneManager.LoadScene("GameScene");
    }
}
