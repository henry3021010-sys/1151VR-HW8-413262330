using UnityEngine;
using UnityEngine.SceneManagement;

// 9-10 過關場景的導演：點一下畫面就回到遊戲場景（Esc 回到開始介面）
public class ClearDirector : MonoBehaviour
{
    public TextMesh resultText;

    void Start()
    {
        if (resultText != null)
        {
            var d = GameSettings.Current;
            resultText.text = d.Name + "  " + d.GoalMeters + " m\nTIME " + GameSettings.FormatTime(GameSettings.LastTime)
                + (GameSettings.NewRecord ? "\nNEW RECORD!" : "\nBEST " + GameSettings.FormatTime(GameSettings.BestTime(GameSettings.Selected)));
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            SceneManager.LoadScene("GameScene");
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SceneManager.LoadScene("TitleScene");
        }
    }
}
