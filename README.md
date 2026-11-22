# 无尽纹章（Wujin Wenzhang）— 团结引擎 2D 奇幻战棋版

基于 **团结引擎 `1.11.1`（Tuanjie `2022.3.62t18`）** 重构的《无尽纹章》微信小游戏项目（`wx66bc130bc0543621` / CloudBase `rosa-env-d7grf78r5dbd37323`）。

> 原 PixiJS 版本已完整保留在本地分支 `legacy-pixi`；`main` 分支为全新团结引擎正统 2D 战棋主工程。

## 核心设计亮点

- **传承原作灵魂的精修 2D 战棋美术（`mvpTheme 2.0` + 2D 程序化木偶动效）**
  - **场景与棋盘**：严守 `90°` 纯正俯视清透战棋盘面（中央战斗格区域零杂物干扰，岩石、野花、篝火与遗迹收束在四周画框边缘），覆盖 **8 大奇幻章节地图**（晨曦草原、微风林道、断崖要塞、腐骨沼泽、龙骨荒原、血月祭坛、迷雾王城、寂静王座）与 **12 种单句规则地形砖**。
  - **角色与魔物**：继承原作粗墨线（`#1A1410`）平涂赛璐璐二头身战棋棋子基因、极简椭圆豆豆眼、鲜明职业主题色与夸张单主武器剪影，全量重绘 **20 位英雄**、**24 种章节魔物**与 **8 位巨型首领**；由 `SrpgPuppet` 驱动抛物线跳步、挤压回弹、脚底尘烟、蓄力扑击、`45ms` 顿帧、击退撞墙震屏与觉醒奥义横幅特写。
  - **清透 UI 规范**：沿用奶油宣纸底（`#FCFCF6`）、冷灰蓝顶栏（`#465470`）与微立体按钮视觉语言，搭配合规 `12+` 适龄提示与《健康游戏忠告》竖屏闪屏。

- **正统棋盘战棋玩法（战前布阵 + 地形改造 + CTB 速度条轻操作交锋）**
  - **章节 7 节点推进（`A1`）**：每章包含 `前哨交锋 → 纹章圣坛（三选一） → 行军营地商队 → 精英阻击 → 圣泉奇遇 → 王座决战（7×9 首领棋盘）`，支持 **普通 / 精英 / 噩梦** 三档难度、章节中途断点续战与三星扫荡。
  - **战前沙盘布阵**：在 `6×8` / `7×9` 棋盘自由拖拽布阵、互换站位、铺设 **地形改造券**（高地 / 森林 / 拒马石墙 / 血泉 / 迷雾），实时预览兵种克制三角与敌军首轮威胁范围。
  - **CTB 交锋与战棋空间博弈**：
    - 经典克制与职责：**骑克剑、剑克弓、弓克骑与飞骑（×1.30 / ×0.78）**、**法师破重甲盾卫（×1.35）**。
    - 深度空间交互：盾卫十字邻格**护卫挡刀**、双友军贴身**夹击加成**、弓手跨格**同袍协战**、骑兵移动距离**冲锋增伤**、飞骑无视山川地形切后排、伶人**绯羽再舞（立即再动）**、**击退撞墙崩裂眩晕**、**火焰点燃森林化为燃烧格**、**踩踏机关开启闭合闸门**。
    - 战中三大轻操作：**🎯 集火令切换**、**⚡ 觉醒奥义手/自动施放**、**🧪 战术秘药即时支援**。

- **战棋化多维长线养成与副玩法矩阵**
  - **英雄养成**：20 位稀有 / 史诗 / 传说英雄（1~30 级成长、★1→★5 机制质变升星、5/10/15/20 级四阶战棋天赋、**100% 免费无损重置**）。
  - **圣殿祈愿**：新手 **15 抽必出首名传说英雄**、50 抽常规保底、心愿单定向 UP、祈愿积分半价兑换英雄纹章碎片。
  - **统帅深度构筑**：**6 部位统帅战备锻造**（开箱对比 / 自动熔炼换锻造石）、**24 孔纹章圣印矩阵**（4 象限 × 6 孔、五合一升品与词条重铸）、**誓约战旗锁定洗炼**（含战棋专属乘区与免死庇护）、**王立战术学院**（含军团编制扩编，上阵上限从 `3` 人逐步扩至 `6` 人）。
  - **外围挑战与商业化闭环**：无尽试炼塔、魔物悬赏、首领讨伐、8 小时挂机巡逻、7 日嘉年华、每日军令、全图鉴（英雄 / 魔物 / 地形）与微信云开发战区排行榜（`cloudfunctions/wujin-wenzhang-api`）。

## 目录结构

- `Assets/Scripts/Sim/`（`Wujin.Sim` 纯逻辑程序集）：`SrpgTypes.cs`、`SrpgBalance.cs`、`SrpgCatalog.cs`、`SrpgGridEngine.cs`、`SrpgMeta.cs`
- `Assets/Scripts/Game/`（`Wujin.Game` 表现与平台层）：`Theme.cs`、`UiKit.cs`、`SrpgPuppet.cs`、`BattleStageView.cs`、`HubScreen.cs`、`HubModals.cs`、`LoadingView.cs`、`Profile.cs`、`Backend.cs`、`CloudSync.cs`、`GameApp.cs`
- `Assets/Editor/`（`Wujin.Editor` 工具链）：`SrpgBalanceWindow.cs`、`ArtImporter.cs`、`ProjectSetup.cs`、`PhoneGameView.cs`、`WxMiniGame.cs`
- `Assets/Tests/EditMode/`（`Wujin.Tests` 自动化测试）：`SrpgEngineTests.cs`、`SrpgMetaAndBalanceTests.cs`

## 常用编辑器菜单与命令

- **团结编辑器顶部菜单 `无尽纹章`**
  - `无尽纹章 / 战棋数值中心`：可视化调整经济、祈愿、战棋核心乘区与 8 章难度曲线，内置第 1~8 章期望战力 vs 滞后 3 章战力蒙特卡洛对局模拟，一键导出 `Assets/Resources/BalanceConfig.json`。
  - `无尽纹章 / 初始化主场景`：自动确保 `Assets/Scenes/Main.scene` 存在并写入 BuildSettings。
  - `无尽纹章 / 同步默认战棋数值配置`：同步默认战棋数值 JSON 至 `Assets/Resources/BalanceConfig.json`。
  - `无尽纹章 / 导出微信小游戏`：构建 WebGL / 微信小游戏工程至 `Build/wechat`。
- **子集字体重构建**
  ```bash
  /opt/homebrew/bin/uv run --with fonttools python3 tools/build_font.py
  ```
- **命令行运行 EditMode 自动化测试套件（Tuanjie `1.11.1`）**
  ```bash
  /Applications/Tuanjie/Hub/Editor/2022.3.62t18/Tuanjie.app/Contents/MacOS/Tuanjie \
    -batchmode -nographics \
    -projectPath /Users/rosa/rosa_games/srpg-rosa \
    -runTests -testPlatform EditMode \
    -testResults TestResults.xml -logFile /tmp/tuanjie_srpg_test.log
  ```
