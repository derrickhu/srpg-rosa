using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Wujin.Sim;

namespace Wujin.EditorTools
{
    /// <summary>《无尽纹章》可视化战棋数值管理中心（菜单：无尽纹章 / 战棋数值中心）。</summary>
    public sealed class SrpgBalanceWindow : EditorWindow
    {
        public const string JsonAssetPath = "Assets/Resources/BalanceConfig.json";

        SrpgBalanceConfig _cfg;
        int _tab;
        Vector2 _scroll;
        int _simChapter = 1;
        int _simDiff = 0;
        int _simSaveMode = 0; // 0=标准养成, 1=纯新档, 2=落后2章养成
        int _simTrials = 8;
        string _simReport = "点击「运行章节战棋推演」，自动模拟整章 7 个节点的战前布阵、地形券铺设、行动条交锋与纹章构筑胜率。";

        [MenuItem("无尽纹章/战棋数值中心", false, 10)]
        public static void Open()
        {
            var w = GetWindow<SrpgBalanceWindow>("战棋数值中心");
            w.minSize = new Vector2(860f, 620f);
            w.LoadOrInit();
            w.Show();
        }

        public static void SyncDefaultJson()
        {
            var cfg = SrpgBalance.CreateDefault();
            SrpgBalance.Apply(cfg);
            SaveJson(cfg);
            Debug.Log("[战棋数值中心] 已导出默认数值配置至 " + JsonAssetPath);
        }

        static void SaveJson(SrpgBalanceConfig cfg)
        {
            Directory.CreateDirectory("Assets/Resources");
            string json = JsonUtility.ToJson(cfg, true);
            File.WriteAllText(JsonAssetPath, json + "\n", new UTF8Encoding(false));
            AssetDatabase.ImportAsset(JsonAssetPath);
        }

        void LoadOrInit()
        {
            if (File.Exists(JsonAssetPath))
            {
                try
                {
                    var txt = File.ReadAllText(JsonAssetPath, Encoding.UTF8);
                    _cfg = JsonUtility.FromJson<SrpgBalanceConfig>(txt);
                }
                catch { }
            }
            if (_cfg == null) _cfg = SrpgBalance.CreateDefault();
            SrpgBalance.Apply(_cfg);
        }

        void OnGUI()
        {
            if (_cfg == null) LoadOrInit();

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("保存至 BalanceConfig.json", EditorStyles.toolbarButton, GUILayout.Width(190)))
            {
                SrpgBalance.Apply(_cfg);
                SaveJson(_cfg);
                ShowNotification(new GUIContent("已保存并热更新内存数值"));
            }
            if (GUILayout.Button("恢复默认数值", EditorStyles.toolbarButton, GUILayout.Width(110)))
            {
                _cfg = SrpgBalance.CreateDefault();
                SrpgBalance.Apply(_cfg);
                SaveJson(_cfg);
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label(JsonAssetPath, EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();

            _tab = GUILayout.Toolbar(_tab, new[] { "1. 战棋空间与克制乘区", "2. 养成与章节难度曲线", "3. 20英雄与32魔物速览", "4. 整章节点对局沙盘" }, GUILayout.Height(28));
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            switch (_tab)
            {
                case 0: DrawTacticalTab(); break;
                case 1: DrawProgressionTab(); break;
                case 2: DrawRosterTab(); break;
                case 3: DrawSimulatorTab(); break;
            }
            EditorGUILayout.EndScrollView();
        }

        void DrawTacticalTab()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("克制三角、地形单动词与战棋空间协同", EditorStyles.boldLabel);
            _cfg.CounterStrongMul = EditorGUILayout.Slider("骑→剑→弓 克制倍率", _cfg.CounterStrongMul, 1.10f, 1.80f);
            _cfg.CounterWeakMul = EditorGUILayout.Slider("被克制折减倍率", _cfg.CounterWeakMul, 0.50f, 0.95f);
            _cfg.MageVsShieldMul = EditorGUILayout.Slider("法师破盾倍率", _cfg.MageVsShieldMul, 1.05f, 1.75f);
            _cfg.HighGroundAtkMul = EditorGUILayout.Slider("高地增伤倍率", _cfg.HighGroundAtkMul, 1.10f, 1.60f);
            _cfg.ForestDamageTakenMul = EditorGUILayout.Slider("森林承伤倍率", _cfg.ForestDamageTakenMul, 0.50f, 0.90f);
            _cfg.FlankDmgBonus = EditorGUILayout.Slider("双人夹击增伤", _cfg.FlankDmgBonus, 0.10f, 0.60f);
            _cfg.CavalryChargePerCell = EditorGUILayout.Slider("骑兵每移动1格增伤", _cfg.CavalryChargePerCell, 0.03f, 0.20f);
            _cfg.ShieldCoverReduce = EditorGUILayout.Slider("盾卫邻格援护减伤", _cfg.ShieldCoverReduce, 0.15f, 0.55f);
            _cfg.ArcherAssistCoef = EditorGUILayout.Slider("弓手同袍协战系数", _cfg.ArcherAssistCoef, 0.25f, 0.85f);
            _cfg.CollisionBonusCoef = EditorGUILayout.Slider("击退撞墙崩裂系数", _cfg.CollisionBonusCoef, 0.20f, 0.85f);
            EditorGUILayout.EndVertical();
        }

        void DrawProgressionTab()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("英雄成长与 8 章 × 3 难度梯度", EditorStyles.boldLabel);
            _cfg.HeroLevelHpGrowth = EditorGUILayout.Slider("英雄每级生命涨幅", _cfg.HeroLevelHpGrowth, 0.04f, 0.16f);
            _cfg.HeroLevelAtkGrowth = EditorGUILayout.Slider("英雄每级攻击涨幅", _cfg.HeroLevelAtkGrowth, 0.04f, 0.16f);
            _cfg.EliteDifficultyMul = EditorGUILayout.Slider("精英模式倍率", _cfg.EliteDifficultyMul, 1.2f, 2.2f);
            _cfg.NightmareDifficultyMul = EditorGUILayout.Slider("噩梦模式倍率", _cfg.NightmareDifficultyMul, 1.5f, 3.2f);
            for (int i = 0; i < 8; i++)
                _cfg.ChapterEnemyScale[i] = EditorGUILayout.FloatField($"第 {i + 1} 章基础难度倍率", _cfg.ChapterEnemyScale[i]);
            EditorGUILayout.EndVertical();
        }

        void DrawRosterTab()
        {
            EditorGUILayout.LabelField("20 位战棋英雄基础面板与战技/奥义", EditorStyles.boldLabel);
            foreach (var h in SrpgCatalog.Heroes)
                EditorGUILayout.LabelField($"[{SrpgCatalog.ClassName(h.Class)}·{h.Rarity}] {h.Name} ({h.Title}) | HP:{h.BaseHp} ATK:{h.BaseAtk} SPD:{h.BaseSpd} MOV:{h.BaseMov} RNG:{h.BaseRng} | 技:{h.SkillName} / 奥义:{h.UltName}");
        }

        void DrawSimulatorTab()
        {
            EditorGUILayout.BeginVertical("box");
            _simChapter = EditorGUILayout.IntSlider("测试章节 (1~8)", _simChapter, 1, 8);
            _simDiff = EditorGUILayout.Popup("难度模式", _simDiff, new[] { "普通模式", "精英模式", "噩梦模式" });
            _simSaveMode = EditorGUILayout.Popup("养成档位", _simSaveMode, new[] { "标准同步养成 ExpectedSave", "纯 1 级新档 NewSave", "落后 2 章养成" });
            _simTrials = EditorGUILayout.IntSlider("模拟局数", _simTrials, 1, 16);

            if (GUILayout.Button("运行章节战棋推演", GUILayout.Height(34)))
            {
                SrpgBalance.Apply(_cfg);
                var diff = (Difficulty)_simDiff;
                var save = _simSaveMode == 1 ? SrpgMeta.NewSave(1000)
                    : SrpgMeta.ExpectedSaveForChapter(_simSaveMode == 2 ? Mathf.Max(1, _simChapter - 2) : _simChapter, diff);

                int wins = 0, sumRounds = 0, sumDeaths = 0;
                for (int seed = 1; seed <= _simTrials; seed++)
                {
                    var r = SrpgMeta.SimulateChapterRun(seed * 17, save, _simChapter, diff, true);
                    if (r.Cleared) wins++;
                    sumRounds += r.Rounds;
                    sumDeaths += r.Deaths;
                }
                _simReport = $"=== 第 {_simChapter} 章 ({SrpgCatalog.Chapter(_simChapter).Name}) [{(Difficulty)_simDiff}] ===\n" +
                             $"整章通关胜率：{wins} / {_simTrials} ({100f * wins / _simTrials:0.0}%)\n" +
                             $"军团战力：{SrpgMeta.CalcTotalPower(save)}  |  局均总回合：{sumRounds / (float)_simTrials:0.1}  |  局均总阵亡：{sumDeaths / (float)_simTrials:0.2}";
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.TextArea(_simReport, GUILayout.MinHeight(160));
        }
    }
}
