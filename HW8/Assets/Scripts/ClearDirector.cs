using UnityEngine;
using UnityEngine.SceneManagement;

// 9-10 過關場景的導演：點一下畫面就回到遊戲場景
public class ClearDirector : MonoBehaviour
{
    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            SceneManager.LoadScene("GameScene");
        }
    }
}
