# The Forgotten Village

一位村民在夜裡失蹤，隔天卻沒有人記得發生了什麼。玩家走訪五間房屋，透過小遊戲喚回居民的記憶，再讓相機辨識現實中的物件，拼湊出通往第六間廢屋的線索。

本專案結合 Unity 桌面與 VR 操作、Raspberry Pi 相機和物件辨識服務。

## 開始前準備

| 目的 | 需要的設備與軟體 |
| --- | --- |
| 查看主選單、探索村莊 | Unity Hub、Unity **6000.0.80f1**、鍵盤與滑鼠 |
| 完成實物辨識 | Raspberry Pi 4 或 5、64 位元 Raspberry Pi OS Bookworm、CSI 或 USB 相機、同一區域網路 |
| 在 Quest 上執行獨立版 | 另需 Unity Android Build Support、頭戴裝置與控制器 |

## 從 Unity 開始

1. 在 Unity Hub 加入包含 `Assets`、`Packages`、`ProjectSettings` 的專案根目錄，等待第一次匯入完成。
2. 開啟 [村莊入口場景](Assets/Scenes/rpgpp_lt_scene_1.0.unity)，按 **Play**。建置時也請讓這個場景排在啟用清單首位，並保留六間房屋。
3. 開始遊戲後，先在村莊和 Elder 完成開場對話。接下來五間房屋可以自由選擇順序。

### 操作方式

| 移動 | 視角 | 互動 | 日誌 | 物品欄 | 暫停 |
| --- | --- | --- | --- | --- | --- |
| WASD | 滑鼠 | E | J | I | Esc |

VR 模式使用控制器移動、轉向及射線選取。若執行獨立 APK，請讓頭戴裝置本身連上能存取 Pi 的網路。

## 五條線索

| 居民 | 挑戰與調查 | 給相機看的物件 |
| --- | --- | --- |
| Elder | 回擊十球，對話後檢視照片 | 鍵盤 |
| Alchemist | 駕駛飛機避障，醒來後檢視夢境紀錄 | 打開的筆電 |
| Carpenter | 在 Quick Hands 擊中標靶並躲避工具 | 滑鼠 |
| Technician | 在 [Planetary Defence](PLANETARY_DEFENCE.md) 保護星球 | 手機 |
| Clockmaker | 在 [Rhythm Repair](CLOCK_RHYTHM.md) 跟著節奏敲鐘 | 時鐘 |

完成挑戰與相關對話後，將指定物件穩定放在相機前。看到 **Camera verified** 後，回調查頁按 **Collect clue** 才會取得線索。若逾時，按 **Start verification** 重試。集齊五條線索後前往廢屋。

## 啟動相機服務

先依[完整安裝與遊玩指南](RASPBERRY_PI_SETUP_AND_PLAY_GUIDE.md)準備相機及本機 `.env`。在 Pi 的專案根目錄依序執行以下指令，每一步成功後再繼續。

```bash
cd raspberry_pi
bash scripts/install.sh
bash scripts/download_model.sh
bash scripts/check_camera.sh
bash scripts/start_server.sh
```

在遊戲的 **Camera settings** 填入 Pi 的服務網址和相同的 token。若無法連線，先確認相機測試能拍照，再檢查網段與設定。請勿提交 `.env`、權重或相機影像。

詳見[服務說明](raspberry_pi/README.md)、[API 協定](raspberry_pi/API.md)與[模型設定](raspberry_pi/models/README.md)。

## 專案導覽

- [Unity 腳本](Assets/TheForgottenVillage/Scripts)涵蓋遊戲進度、房屋切換、小遊戲、UI 與硬體通訊。可從 [HouseTransitions.cs](Assets/TheForgottenVillage/Scripts/Core/HouseTransitions.cs) 查看六間房屋的載入順序。
- [Python 服務](raspberry_pi/app)負責相機、推論與辨識結果。[物件清單](raspberry_pi/app/catalog.py)列出模型需要支援的類別。
- 設計與分工請見[劇本](Game_Script.md)、[類別圖](The_Forgotten_Village_Class_Diagrams_Exact_Format.md)與[團隊分工](team_division.md)。

## 驗證方式

在 Windows 上用 Unity 匯入專案後，可從根目錄執行 `powershell -File .\Verification\Compile.ps1` 檢查 C# 編譯。場景連接請在 Unity Test Runner 的 Edit Mode 執行 [RecognitionSceneTests](Assets/TheForgottenVillage/Tests/Editor/RecognitionSceneTests.cs)。

在已啟用的 Python 虛擬環境中，從專案根目錄執行以下指令。

```bash
cd raspberry_pi
python -m pip install -r requirements-dev.txt
python -m pytest tests -q
```

自動測試無法確認實體相機、頭戴裝置或整段遊戲流程。展示前請依[硬體驗收清單](Verification/raspberry-pi-hardware-acceptance.md)實測。既有結果整理在[驗證紀錄索引](Verification/README.md)。
