using UnityEngine;

// 難度按鈕：圖片 + Box Collider 2D，滑鼠點擊就開始遊戲
public class DifficultyButton : MonoBehaviour
{
    public int level;
    public TextMesh recordText;   // 顯示最快紀錄

    void Start()
    {
        if (recordText != null)
        {
            float best = GameSettings.BestTime(level);
            recordText.text = best > 0f ? "BEST " + GameSettings.FormatTime(best) : "NOT CLEARED";
        }
    }

    void OnMouseEnter()
    {
        var director = FindFirstObjectByType<TitleDirector>();
        if (director != null) director.Hover(level);
    }

    void OnMouseDown()
    {
        TitleDirector.StartGame(level);
    }
}
