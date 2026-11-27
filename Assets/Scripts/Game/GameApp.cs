#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR
#define WUJIN_WX_RUNTIME
#endif
using System.Collections;
using UnityEngine;
using Wujin.Sim;
#if WUJIN_WX_RUNTIME
using WeChatWASM;
#endif

namespace Wujin
{
    /// <summary>《无尽纹章》全局启动器与场景路由（Tuanjie 1.11.1 · 空场景自动挂载，无需序列化依赖）。</summary>
    public sealed class GameApp : MonoBehaviour
    {
        public static GameApp Instance { get; private set; }
        public static Camera MainCam { get; private set; }

        HubScreen _hub;
        BattleStageView _battleView;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (Instance != null) return;
            var go = new GameObject("WujinGameApp");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameApp>();
        }

        void OnEnable()
        {
            if (Instance == null) Instance = this;
        }

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
#if UNITY_EDITOR
            Application.runInBackground = true;
#endif
            Input.multiTouchEnabled = false;

            foreach (var oldListener in FindObjectsOfType<AudioListener>())
            {
                if (oldListener != null && oldListener.transform.root != transform)
                    oldListener.enabled = false;
            }
            foreach (var oldCam in FindObjectsOfType<Camera>())
            {
                if (oldCam != null && oldCam.transform.root != transform && oldCam.targetTexture == null)
                    oldCam.enabled = false;
            }

            var camGo = new GameObject("MainCamera");
            camGo.transform.SetParent(transform, false);
            camGo.tag = "MainCamera";
            MainCam = camGo.AddComponent<Camera>();
            MainCam.orthographic = true;
            MainCam.clearFlags = CameraClearFlags.SolidColor;
            MainCam.backgroundColor = Theme.PanelDark;
            camGo.AddComponent<AudioListener>();

            UiKit.Init(transform);
            SrpgAudio.Init(gameObject);
            Profile.Load();

            if (Application.isBatchMode)
            {
                EnterHub();
                return;
            }

            StartCoroutine(BootSequence());
        }

        IEnumerator BootSequence()
        {
            var loading = LoadingView.Show();
            bool cloudDone = false;
            CloudSync.Imported += () =>
            {
                if (_hub != null) _hub.Rebuild();
            };
            CloudSync.Startup(() => cloudDone = true);

            float t = 0f;
            while (t < 1.35f || (!cloudDone && t < 3.2f))
            {
                t += Time.unscaledDeltaTime;
                loading.SetProgress(Mathf.Clamp01(t / 1.4f), "正在展开纹章战棋沙盘...");
                yield return null;
            }
            loading.SetProgress(1f, "欢迎来到无尽纹章");
            yield return new WaitForSecondsRealtime(0.15f);

            EnterHub();
            loading.Close();
#if WUJIN_WX_RUNTIME
            try { WX.HideLoadingPage(); } catch { }
#endif
        }

        public void EnterHub() => EnterHubAtTab(2, 0);

        public void NotifyViewportChanged()
        {
            if (_hub != null) _hub.Rebuild();
        }

        public void EnterHubAtTab(int tabIdx, int subIdx = 0)
        {
            if (_battleView != null) { Destroy(_battleView.gameObject); _battleView = null; }
            if (_hub != null) { Destroy(_hub.gameObject); _hub = null; }
            UiKit.Clear(UiKit.ModalRoot);
            UiKit.Clear(UiKit.Root);
            _hub = HubScreen.Open(UiKit.Root, EnterCampaignBattle, EnterTrialBattle);
            if (tabIdx != 2 || subIdx != 0)
                _hub.JumpToTab(tabIdx, subIdx);
        }

        public void EnterCampaignBattle()
        {
            if (_hub != null) { Destroy(_hub.gameObject); _hub = null; }
            if (_battleView != null) { Destroy(_battleView.gameObject); _battleView = null; }
            UiKit.Clear(UiKit.ModalRoot);
            UiKit.Clear(UiKit.Root);
            _battleView = BattleStageView.OpenCampaign(UiKit.Root, EnterHub);
        }

        public void EnterTrialBattle(BattleMode mode)
        {
            if (_hub != null) { Destroy(_hub.gameObject); _hub = null; }
            if (_battleView != null) { Destroy(_battleView.gameObject); _battleView = null; }
            UiKit.Clear(UiKit.ModalRoot);
            UiKit.Clear(UiKit.Root);
            _battleView = BattleStageView.OpenTrial(UiKit.Root, mode, EnterHub);
        }
    }
}
