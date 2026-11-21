namespace Wujin
{
    /// <summary>微信小游戏与云开发全局配置（AppId 与云函数路径绑定《无尽纹章》wujin_wenzhang）。</summary>
    public static class CloudConfig
    {
        public const string GameKey = "wujin_wenzhang";
        public const string GameName = "无尽纹章";
        public const string AppId = "wx66bc130bc0543621";
        public const string RewardedAdUnitId = "";
        public const string AssetCdn = "https://726f-rosa-env-d7grf78r5dbd37323-1414200063.tcb.qcloud.la/" + GameKey;

        public const string BaseUrl = "https://rosa-env-d7grf78r5dbd37323.service.tcloudbase.com";
        const string Prefix = "/wujin-wenzhang-api";

        public const string LoginPath = Prefix + "/login";
        public const string PullPath = Prefix + "/save/pull";
        public const string PushPath = Prefix + "/save/push";
        public const string RankSubmitPath = Prefix + "/rank/submit";
        public const string RankListPath = Prefix + "/rank/list";
        public const string RankLikePath = Prefix + "/rank/like";

        public const int RequestTimeoutSec = 10;
        public const int SchemaVersion = 2;

        public const string TokenKey = GameKey + "_token";
        public const string AnonKey = GameKey + "_anon_id";
        public const string SyncMetaKey = GameKey + "_cloud_meta";

        public const float StartupTimeout = 5f;
        public const float Debounce = 1.5f;
        public const float BaseDelay = 1.5f;
        public const float MaxBackoff = 30f;
        public const int MaxFail = 5;
        public const float RetryInterval = 60f;
    }
}
