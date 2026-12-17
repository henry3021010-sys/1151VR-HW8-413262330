# 1151VR-HW8-413262330

作業八：雲朵跳躍小遊戲（CH09 Physics 與動畫）

自己設計的角色「**奶蛙**」（頭上頂著葉子的圓胖黃色青蛙）踩著雲朵一路往上跳，碰到最上面的終點旗就會切換到過關畫面，點一下過關畫面會回到遊戲。

## 操作

| 動作 | 電腦 | 手機 |
|---|---|---|
| 左右移動 | ← → 方向鍵 | 左右傾斜手機 |
| 跳躍 | 空白鍵（或滑鼠左鍵） | 點擊畫面 |
| 過關畫面回到遊戲 | 滑鼠左鍵點一下 | 點一下 |

掉出畫面（y < -10）會自動重新開始。

## 用 GitHub Desktop 抓下來、用 Unity 打開遊玩

1. 在 GitHub Desktop 選 **File → Clone repository → URL**，貼上
   `https://github.com/henry3021010-sys/1151VR-HW8-413262330`，按 **Clone**
2. 打開 Unity Hub → **Projects → Add → Add project from disk**，選抓下來的資料夾裡面的 **`HW8`** 資料夾
3. 用 **Unity 6000.3.11f1** 打開（其他 Unity 6 版本也可以）
4. 在 **Project** 視窗打開 `Assets/Scenes/GameScene`，按 ▶ **Play**
5. Game 視窗建議選直式比例（例如 1125x2436 Portrait）

## 作業要求對照

| 要求 | 做法 |
|---|---|
| 玩家角色可左右移動與跳躍（Physics） | `naiwa` 有 **Rigidbody2D**（Gravity Scale = 3、凍結旋轉）＋ **Circle Collider 2D**（貼合腳邊）；`PlayerController.cs` 用 **AddForce** 跳躍與左右移動 |
| 雲朵平台可踩住並跳起 | `cloud` Prefab：**Rigidbody2D（Kinematic，不受重力）＋ Box Collider 2D**；另外加上 Platform Effector 2D，從下面往上跳可以穿過 |
| Space 鍵跳躍（AddForce） | Y 方向速度為 0（站在雲上）時才能跳，避免連續跳 |
| 左右方向鍵移動、依方向翻轉 | `transform.localScale = new Vector3(key, 1, 1)`，速度上限 2 |
| 走路動畫 | `naiwa_walk1 ~ naiwa_walk3` → **Walk** Animation Clip（循環）；動畫速度跟移動速度成正比 |
| 跳躍動畫 | `naiwa_jump1 ~ naiwa_jump3` → **Jump** Animation Clip；Animator Controller 用 **JumpTrigger** 從 Walk 切到 Jump |
| Camera 跟隨角色 | `CameraController.cs`：相機 y 座標同步角色 |
| 終點旗 Trigger → 切換場景 | `flag` 的 Box Collider 2D 勾選 **Is Trigger**；`PlayerController` 的 `OnTriggerEnter2D` 載入 **ClearScene** |
| 點過關畫面回到遊戲 | `ClearScene` 的空物件 `ClearDirector` 掛 `ClearDirector.cs`，點擊後載入 **GameScene** |
| 場景登錄 | Build Settings：GameScene (0)、ClearScene (1) |
| 手機操作 | `Input.acceleration.x` 傾斜移動、點擊跳躍 |

## 專案結構

```
HW8/
  Assets/
    Scenes/GameScene.unity       遊戲場景
    Scenes/ClearScene.unity      過關場景
    Scripts/PlayerController.cs  角色控制（移動、跳躍、翻轉、動畫、碰撞、切換場景）
    Scripts/CameraController.cs  相機跟隨
    Scripts/ClearDirector.cs     過關畫面導演
    Prefabs/cloud.prefab         雲朵
    Animations/Walk.anim, Jump.anim, naiwa.controller
    Images/                      自己設計的角色與素材（naiwa_walk1~3、naiwa_jump1~3、cloud、flag、background、clear）
    Editor/HW8Setup.cs           選單「HW8 > 重新建立場景與動畫」可重新產生場景
  Packages/
  ProjectSettings/
```
