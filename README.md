# naiwa-jump--奶蛙踩雲朵

用 Unity 做的直向跳躍小遊戲：控制圓滾滾的黃色奶蛙踩著雲朵一路往上跳，抵達終點的金色雲就過關！

## 🎮 直接下載來玩（Windows）

1. 到右邊的 **[Releases](../../releases/latest)** 下載 `NaiwaJump-Windows.zip`
2. 把整個 zip 解壓縮（要保留整個資料夾，不要只拿出 exe）
3. 雙擊 `NaiwaJump.exe` 就能玩

> 如果 Windows 出現「Windows 已保護您的電腦」，按「其他資訊」→「仍要執行」。

## 🛠 用 GitHub Desktop 抓下來、用 Unity 打開遊玩

1. 安裝 [GitHub Desktop](https://desktop.github.com/)、Unity Hub 和 **Unity 6000.3.11f1**（其他 Unity 6 版本也可以開，會提示升級）
2. 在這個頁面按綠色的 **Code → Open with GitHub Desktop**，或在 GitHub Desktop 選 **File → Clone repository → URL**，貼上
   `https://github.com/henry3021010-sys/naiwa-jump`，選好要存放的位置後按 **Clone**
3. 打開 Unity Hub，按 **Add → Add project from disk**，選剛剛抓下來的資料夾裡面的 **`NaiwaJump`** 資料夾（不是外層的 naiwa-jump）
4. 第一次打開會花幾分鐘匯入，完成後到下方 **Project** 視窗，點兩下 `Assets/Scenes/New Scene`
5. 按上方的 ▶ **Play** 就能直接玩（建議把 Game 視窗的比例設成直向，例如 540x945）

也可以從上方選單 **奶蛙 → 建置 Windows 版** 自己做出 exe（輸出在 `NaiwaJump/Builds/Windows/`）。

## 玩法

| 操作 | 鍵盤 | 滑鼠 / 觸控 |
|---|---|---|
| 左右移動 | ← → 或 A D | 按住畫面左半邊 / 右半邊 |
| 暫停 | P 或 Esc | 右上角 II |
| 靜音 | M | 右上角 ♪ |
| 全螢幕 | F11 | |
| 開始 / 再玩一次 | Enter 或空白鍵 | 按鈕 |

奶蛙踩到雲朵會自動彈起來，你只要控制左右。從畫面一邊走出去會從另一邊出來。

### 難度與終點

| 難度 | 終點高度 | 特色 |
|---|---|---|
| 簡單 | 300 m | 雲朵大又密 |
| 普通 | 500 m | 會有移動的雲 |
| 困難 | 800 m | 雲小、易碎的雲多、移動更快 |

越接近終點，天空會從白天變黃昏、再變成星空。踩上最上面的**金色終點雲**就過關，遊戲會記錄每個難度的最快通關時間。

### 雲朵種類

- **白雲**：一般的雲
- **藍雲**：會左右移動
- **灰色裂開的雲**：踩一次就碎掉
- **雲上的小蒼蠅**：奶蛙吃到會超級跳
- **金色雲 + 旗子**：終點

## 專案結構

```
README.md
.gitignore
NaiwaJump/                      ← Unity 專案（用 Unity Hub 開這個資料夾）
  Assets/
    Scenes/New Scene.unity      ← 遊戲場景，打開它按 Play
    Scripts/NaiwaGame.cs        ← 遊戲主程式（流程、物理、介面）
    Scripts/Art.cs              ← 所有圖片都用程式畫出來（不需要美術檔）
    Scripts/Painter.cs          ← 畫圖用的小工具
    Scripts/Sfx.cs              ← 用程式合成的音效
    Editor/BuildScript.cs       ← 建置 Windows 版
  Packages/
  ProjectSettings/
.github/workflows/build.yml     ← GitHub 自動建置並發佈到 Releases
```

## 🤖 自動建置（給專案擁有者）

每次 push 到 `main`，GitHub Actions 會用 [GameCI](https://game.ci) 建置 Windows 版，並放到 Releases。第一次要先在儲存庫設定 Unity 授權：

1. 安裝 [Unity Hub](https://unity.com/download) 並登入 Unity 帳號（不用裝 Unity 編輯器）
2. Unity Hub → **Preferences（偏好設定）→ Licenses → Add → Get a free personal license**
3. 找到授權檔 `C:\ProgramData\Unity\Unity_lic.ulf`（ProgramData 是隱藏資料夾）
4. 到 GitHub 儲存庫 **Settings → Secrets and variables → Actions → New repository secret**，新增三個：
   - `UNITY_LICENSE`：`Unity_lic.ulf` 的完整內容（用記事本打開、全選複製）
   - `UNITY_EMAIL`：Unity 帳號的 Email
   - `UNITY_PASSWORD`：Unity 帳號的密碼
5. 複製完授權檔後，在 Unity Hub 登出，把授權名額釋放給自動建置用
6. 到 **Actions → 建置 Windows 版並發佈 → Run workflow** 執行一次，大約 10–20 分鐘後 Releases 就會出現 zip

> ⚠️ 不要把 `.ulf` 授權檔直接放進儲存庫（`.gitignore` 已經排除）。
