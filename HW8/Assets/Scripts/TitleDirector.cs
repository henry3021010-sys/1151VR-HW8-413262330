using UnityEngine;
using UnityEngine.SceneManagement;

// 開始介面的導演：用鍵盤 1/2/3 或 ↑↓ + Enter 選難度（滑鼠點按鈕由 DifficultyButton 處理）
public class TitleDirector : MonoBehaviour
{
    public DifficultyButton[] buttons;
    int cursor;

    void Start()
    {
        cursor = GameSettings.Selected;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) StartGame(0);
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) StartGame(1);
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) StartGame(2);
        if (Input.GetKeyDown(KeyCode.UpArrow)) cursor = Mathf.Max(0, cursor - 1);
        if (Input.GetKeyDown(KeyCode.DownArrow)) cursor = Mathf.Min(2, cursor + 1);
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) StartGame(cursor);

        // 目前游標所在的按鈕放大一點
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            float s = (i == cursor) ? 1.06f + Mathf.Sin(Time.time * 6f) * 0.02f : 1f;
            buttons[i].transform.localScale = new Vector3(s, s, 1);
        }
    }

    public void Hover(int level)
    {
        cursor = level;
    }

    public static void StartGame(int level)
    {
        GameSettings.Selected = level;
        SceneManager.LoadScene("GameScene");
    }
}
