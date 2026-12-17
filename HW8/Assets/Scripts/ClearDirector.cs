using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// 9-10 過關場景的導演：點一下畫面就回到遊戲場景；「回主頁」按鈕或 Esc 回到選擇難度
public class ClearDirector : MonoBehaviour
{
    void Update()
    {
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (Input.GetMouseButtonDown(0) && !overUI)
        {
            SceneManager.LoadScene("GameScene");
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
