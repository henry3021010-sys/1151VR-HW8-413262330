# 1151VR-HW8-413262330

作業八：雲朵跳躍小遊戲（CH09 Physics 與動畫）

自己設計的角色「**奶蛙**」（頭上頂著葉子的圓胖黃色青蛙）踩著雲朵一路往上跳，到達最上面插著終點旗的金色雲，**停留 2 秒**就會切換到過關畫面（彈出「過關！」，奶蛙在終點一直開心地跳），點一下過關畫面會回到遊戲。

**遊戲流程：** 選擇難度 → 遊戲 → 過關畫面（遊戲與過關畫面右上角都有「回主頁」按鈕）

| 難度 | 終點高度 | 雲朵 |
|---|---|---|
| 簡單 | 300 m | 大朵、間距小、不會動 |
| 普通 | 500 m | 間距較大，部分雲會左右移動 |
| 困難 | 800 m | 小朵、間距最大，很多會移動的雲 |

畫面固定為手機直式（9:16），左上顯示目前高度、終點高度和時間；畫面左右邊緣是看不見的空氣牆。越往上天空會從白天變黃昏、再變成星空。

## 操作

| 動作 | 電腦 | 手機 |
|---|---|---|
| 左右移動 | ← → 方向鍵 | 左右傾斜手機 |
| 跳躍 | 空白鍵（或滑鼠左鍵） | 點擊畫面 |
| 選難度 | 點按鈕，或按 1 / 2 / 3（也可以 ↑ ↓ + Enter） | 點按鈕 |
| 回主頁（選擇難度） | 右上角「回主頁」按鈕或 Esc | 點「回主頁」 |
| 過關畫面回到遊戲 | 滑鼠左鍵點一下 | 點一下 |

掉下去不會死亡重來，會落在下面的雲或地面上，可以繼續往上跳。

## 用 GitHub Desktop 抓下來、用 Unity 打開遊玩

1. 在 GitHub Desktop 選 **File → Clone repository → URL**，貼上
   `https://github.com/henry3021010-sys/1151VR-HW8-413262330`，按 **Clone**
2. 打開 Unity Hub → **Projects → Add → Add project from disk**，選抓下來的資料夾裡面的 **`HW8`** 資料夾
3. 用 **Unity 6000.3.11f1** 打開（其他 Unity 6 版本也可以）
4. 第一次打開時會自動建立場景（Console 出現 `[HW8] 完成！`），接著在 **Project** 視窗打開 `Assets/Scenes/TitleScene`，按 ▶ **Play**
5. Game 視窗建議選直式比例（例如 1125x2436 Portrait）

## 作業要求對照

| 要求 | 做法 |
|---|---|
| 玩家角色可左右移動與跳躍（Physics） | `naiwa` 有 **Rigidbody2D**（Gravity Scale = 3、凍結旋轉）＋ **Circle Collider 2D**（貼合腳邊）；`PlayerController.cs` 用 **AddForce** 跳躍與左右移動 |
| 雲朵平台可踩住並跳起 | `cloud` Prefab：**Rigidbody2D（Kinematic，不受重力）＋ Box Collider 2D**；另外加上 Platform Effector 2D，從下面往上跳可以穿過。`GameDirector.cs` 依難度用 Prefab 排出關卡 |
| Space 鍵跳躍（AddForce） | Y 方向速度為 0（站在雲上）時才能跳，避免連續跳 |
| 左右方向鍵移動、依方向翻轉 | `transform.localScale = new Vector3(key, 1, 1)`，速度上限 2 |
| 走路動畫 | `naiwa_walk1 ~ naiwa_walk3` → **Walk** Animation Clip（循環）；動畫速度跟移動速度成正比 |
| 跳躍動畫 | `naiwa_jump1 ~ naiwa_jump3` → **Jump** Animation Clip；Animator Controller 用 **JumpTrigger** 從 Walk 切到 Jump |
| Camera 跟隨角色 | `CameraController.cs`：相機 y 座標同步角色 |
| 終點旗 Trigger → 切換場景 | 終點旗所在的金色雲上方有 `goal_zone`（Box Collider 2D **Is Trigger**）；`PlayerController` 的 `OnTriggerEnter2D` 開始計時、`OnTriggerExit2D` 重新計時，停留 2 秒後載入 **ClearScene**（畫面左上會顯示倒數） |
| 點過關畫面回到遊戲 | `ClearScene` 的空物件 `ClearDirector` 掛 `ClearDirector.cs`，點擊後載入 **GameScene**；過關畫面彈出「過關！」（`PopIn.cs`），奶蛙在終點雲上一直開心跳（`HappyJumper.cs`，Rigidbody2D + AddForce + Jump 動畫） |
| 場景登錄 | Build Settings：TitleScene (0)、GameScene (1)、ClearScene (2) |
| 選擇難度 | `TitleScene`：白底黑字的 UI Button，OnClick 呼叫 `TitleDirector.StartLevel`；難度設定在 `GameSettings.cs` |
| 邊界 | 畫面左右看不見的空氣牆（Box Collider 2D，無摩擦材質）；`PortraitCamera.cs` 把畫面固定成 9:16 直式 |
| 手機操作 | `Input.acceleration.x` 傾斜移動、點擊跳躍 |

## 專案結構

```
HW8/
  Assets/
    Scenes/TitleScene.unity      選擇難度（主頁）
    Scenes/GameScene.unity       遊戲場景
    Scenes/ClearScene.unity      過關場景
    Scripts/PlayerController.cs  角色控制（移動、跳躍、翻轉、動畫、碰撞、切換場景）
    Scripts/CameraController.cs  相機跟隨
    Scripts/GameDirector.cs      依難度排出雲朵關卡、終點旗、空氣牆、高度顯示、回主頁
    Scripts/CloudMover.cs        會移動的雲
    Scripts/SkyController.cs     天空顏色隨高度變化
    Scripts/TitleDirector.cs     選擇難度
    Scripts/GameSettings.cs      三種難度的設定
    Scripts/PortraitCamera.cs    固定手機直式畫面
    Scripts/HappyJumper.cs       過關畫面奶蛙開心跳
    Scripts/PopIn.cs             「過關！」彈出效果
    Scripts/ClearDirector.cs     過關畫面導演
    Prefabs/cloud.prefab         雲朵
    Animations/Walk.anim, Jump.anim, naiwa.controller
    Images/                      自己設計的角色與素材
    Editor/HW8Setup.cs           自動建立場景；選單「HW8 > 重新建立場景與動畫」也可以手動重建
  Packages/
  ProjectSettings/
```
