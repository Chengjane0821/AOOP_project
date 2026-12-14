# 驗證紀錄索引

這些檔案來自不同開發階段，部分保留修正前的失敗紀錄。請以各報告內的版本與時間為準。重跑方式見[專案說明](../README.md)。

| 項目 | 相關紀錄 |
| --- | --- |
| 場景切換 | [house-transition-geometry.txt](house-transition-geometry.txt)、[house-transition-playmode.txt](house-transition-playmode.txt)、[house-transition-xr-casts.txt](house-transition-xr-casts.txt) |
| 對話與版面 | [dialogue-layout-audit.txt](dialogue-layout-audit.txt)、[dialogue-regression-results.xml](dialogue-regression-results.xml)、[dialogue-position-playmode.txt](dialogue-position-playmode.txt) |
| 村民與房屋配置 | [npc-final-validation.json](npc-final-validation.json)、[npc-audit.txt](npc-audit.txt)、[city-people-validation.txt](city-people-validation.txt) |
| 長老的桌球挑戰 | [elder-tennis-editmode.xml](elder-tennis-editmode.xml)、[elder-tennis-playmode.txt](elder-tennis-playmode.txt)、[elder-tennis-play-preview.png](elder-tennis-play-preview.png) |
| 飛行夢境 | [plane-dream-editmode.xml](plane-dream-editmode.xml)、[plane-dream-playmode.txt](plane-dream-playmode.txt)、[plane-dream-play-preview.png](plane-dream-play-preview.png) |
| 工坊挑戰 | [active-workshop-editmode.xml](active-workshop-editmode.xml)、[active-workshop-playmode.txt](active-workshop-playmode.txt)、[active-workshop-dodge-preview.png](active-workshop-dodge-preview.png) |
| 橋梁運送 | [bridge-delivery-editmode.xml](bridge-delivery-editmode.xml)、[bridge-delivery-playmode.txt](bridge-delivery-playmode.txt)、[bridge-delivery-play-preview.png](bridge-delivery-play-preview.png) |
| 星球防衛 | [planetary-defence-build.txt](planetary-defence-build.txt)、[planetary-defence-play-preview.png](planetary-defence-play-preview.png) |
| 電網挑戰 | [power-grid-editmode.xml](power-grid-editmode.xml)、[power-grid-playmode.txt](power-grid-playmode.txt)、[power-grid-overload-preview.png](power-grid-overload-preview.png) |
| 時鐘節奏 | [clock-rhythm-editmode.xml](clock-rhythm-editmode.xml)、[clock-rhythm-playmode.txt](clock-rhythm-playmode.txt)、[clock-rhythm-play-preview.png](clock-rhythm-play-preview.png) |
| 物件辨識 | [recognition-validation.md](recognition-validation.md)、[recognition-editmode.xml](recognition-editmode.xml)、[recognition-python.xml](recognition-python.xml) |
| 實體相機驗收 | [raspberry-pi-integration-audit.md](raspberry-pi-integration-audit.md)、[raspberry-pi-hardware-acceptance.md](raspberry-pi-hardware-acceptance.md) |
| Quest 建置與診斷 | [quest-build-result.txt](quest-build-result.txt)、[quest-elder-diagnosis.md](quest-elder-diagnosis.md) |
| VR 場景生命週期 | [vr-lifecycle-compile.txt](vr-lifecycle-compile.txt)、[vr-lifecycle-playmode.txt](vr-lifecycle-playmode.txt)、[vr-scene-script-audit.txt](vr-scene-script-audit.txt) |

在專案根目錄執行 `python Verification/check_submission.py`，可檢查建置場景、版本控制中的暫存檔、Pi 腳本換行與文件連結。需要 Python 3 和 Git，不會啟動 Unity。
