using UnityEngine;

// 三種難度的設定，以及在場景之間傳遞的資料（選了哪個難度、過關時間）
public class Difficulty
{
    public string Name;        // 顯示用（英文，TextMesh 內建字型才能顯示）
    public int GoalMeters;     // 終點高度（公尺）。1 個 Unity 單位 = 10 公尺
    public float GapMin;       // 雲朵上下間距
    public float GapMax;
    public float Spread;       // 雲朵左右最多偏移
    public float CloudScale;   // 雲朵大小
    public float MoveRate;     // 會左右移動的雲朵比例
    public float MoveSpeed;
}

public static class GameSettings
{
    public static readonly Difficulty[] Levels =
    {
        new Difficulty { Name = "EASY",   GoalMeters = 300, GapMin = 1.4f, GapMax = 1.9f, Spread = 1.4f, CloudScale = 1.25f, MoveRate = 0.00f, MoveSpeed = 0.0f },
        new Difficulty { Name = "NORMAL", GoalMeters = 500, GapMin = 1.7f, GapMax = 2.3f, Spread = 1.7f, CloudScale = 1.00f, MoveRate = 0.20f, MoveSpeed = 0.8f },
        new Difficulty { Name = "HARD",   GoalMeters = 800, GapMin = 2.0f, GapMax = 2.6f, Spread = 1.9f, CloudScale = 0.85f, MoveRate = 0.35f, MoveSpeed = 1.2f },
    };

    public static int Selected = 1;
    public static Difficulty Current => Levels[Selected];

    public const float StartY = -3.5f;          // 角色起點的高度
    public static float GoalY => StartY + Current.GoalMeters / 10f;

    public static float LastTime;               // 這次過關花的秒數
    public static bool NewRecord;

    public static float BestTime(int level) => PlayerPrefs.GetFloat("best_time_" + level, 0f);

    public static void SaveClear(float seconds)
    {
        LastTime = seconds;
        float best = BestTime(Selected);
        NewRecord = best <= 0f || seconds < best;
        if (NewRecord)
        {
            PlayerPrefs.SetFloat("best_time_" + Selected, seconds);
            PlayerPrefs.Save();
        }
    }

    public static string FormatTime(float s)
    {
        int m = (int)(s / 60);
        return m + ":" + (s - m * 60).ToString("00.0");
    }
}
