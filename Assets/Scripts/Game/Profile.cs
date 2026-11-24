#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR
#define WUJIN_WX_AD
#endif
using System;
using System.Collections.Generic;
using UnityEngine;
using Wujin.Sim;
#if WUJIN_WX_AD
using WeChatWASM;
#endif

namespace Wujin
{
    /// <summary>玩家存档持久化、云同步对接与微信激励视频统一入口。</summary>
    public static class Profile
    {
        const string SaveKey = "wujin_srpg_save_v2";
        const string BalanceResPath = "BalanceConfig";

        static SaveData _s;
        public static SaveData S
        {
            get
            {
                if (_s == null) Load();
                return _s;
            }
            private set => _s = value;
        }
        public static event Action Changed;

        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static int Today => (int)(DateTime.Now.Date - new DateTime(2026, 1, 1)).TotalDays;
        public static bool HasLocal => PlayerPrefs.HasKey(SaveKey);
        public static string Raw => PlayerPrefs.GetString(SaveKey, "");

        public static void LoadBalanceJson()
        {
            var ta = Resources.Load<TextAsset>(BalanceResPath);
            if (ta != null && !string.IsNullOrEmpty(ta.text))
            {
                try
                {
                    var cfg = JsonUtility.FromJson<SrpgBalanceConfig>(ta.text);
                    if (cfg != null) SrpgBalance.Apply(cfg);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Balance] 解析失败，使用默认数值：" + e.Message);
                }
            }
        }

        public static void Load()
        {
            LoadBalanceJson();
            string json = PlayerPrefs.GetString(SaveKey, "");
            SaveData loaded = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { loaded = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception e) { Debug.LogWarning("[Profile] 读档异常，初始化新档：" + e.Message); }
            }
            S = loaded ?? SrpgMeta.NewSave(Now);
            SrpgMeta.Normalize(S);
            Tick();
            WriteLocal();
        }

        public static bool ApplyCloud(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            try
            {
                var cloud = JsonUtility.FromJson<SaveData>(json);
                if (cloud == null) return false;
                S = cloud;
                SrpgMeta.Normalize(S);
                Tick();
                WriteLocal();
                return true;
            }
            catch { return false; }
        }

        public static void Tick()
        {
            if (S == null) return;
            SrpgMeta.RollDay(S, Today);
            SrpgMeta.RegenStamina(S, Now);
        }

        public static void Save()
        {
            WriteLocal();
            CloudSync.Touch();
        }

        static void WriteLocal()
        {
            if (S == null) return;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(S));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void ResetSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            S = SrpgMeta.NewSave(Now);
            WriteLocal();
        }

#if WUJIN_WX_AD
        static readonly Dictionary<string, WXRewardedVideoAd> _rewardedAds = new Dictionary<string, WXRewardedVideoAd>();
        static bool _adShowing;
#endif

        /// <summary>按场景播放对应原版广告位的微信激励视频（multiton 多实例模式，对齐原版 AdManager.ts）。</summary>
        public static void WatchRewardedAd(string placement, Action onRewarded)
        {
#if WUJIN_WX_AD
            string unitId = CloudConfig.GetRewardedAdUnitId(placement);
            if (!string.IsNullOrEmpty(unitId))
            {
                if (_adShowing) return;
                try
                {
                    if (!_rewardedAds.TryGetValue(unitId, out var ad) || ad == null)
                    {
                        ad = WX.CreateRewardedVideoAd(new WXCreateRewardedVideoAdParam
                        {
                            adUnitId = unitId,
                            multiton = true
                        });
                        _rewardedAds[unitId] = ad;
                    }

                    _adShowing = true;
                    Action<WXRewardedVideoAdOnCloseResponse> onClose = null;
                    Action<WXADErrorResponse> onErr = null;

                    onClose = res =>
                    {
                        _adShowing = false;
                        ad.OffClose(onClose);
                        ad.OffError(onErr);
                        if (res != null && res.isEnded)
                        {
                            SrpgAudio.Play("sfx_soul_gain");
                            onRewarded?.Invoke();
                        }
                        else
                        {
                            UiKit.Toast("需完整观看视频方可领取奖励");
                        }
                    };

                    onErr = err =>
                    {
                        Debug.LogWarning($"[Ad] rewarded error ({unitId}): {err?.errMsg}");
                    };

                    ad.OnClose(onClose);
                    ad.OnError(onErr);
                    ad.Show(null, _ =>
                    {
                        ad.Load(_2 => ad.Show(null, _3 =>
                        {
                            _adShowing = false;
                            ad.OffClose(onClose);
                            ad.OffError(onErr);
                            UiKit.Toast("广告暂未就绪，请稍后再试");
                        }), _2 =>
                        {
                            _adShowing = false;
                            ad.OffClose(onClose);
                            ad.OffError(onErr);
                            UiKit.Toast("广告拉取失败，请检查网络后重试");
                        });
                    });
                    return;
                }
                catch (Exception e)
                {
                    _adShowing = false;
                    Debug.LogWarning("[Ad] CreateRewardedVideoAd exception: " + e.Message);
                }
            }
#endif
            SrpgAudio.Play("sfx_soul_gain");
            onRewarded?.Invoke();
        }

        public static void ShareWithFriend(string placement, Action onShared)
        {
#if WUJIN_WX_AD
            try
            {
                WX.ShareAppMessage(new ShareAppMessageOption
                {
                    title = "《无尽纹章》正统棋盘战棋·开始出征！"
                });
            }
            catch { }
#endif
            SrpgAudio.Play("sfx_soul_gain");
            onShared?.Invoke();
        }
    }
}
