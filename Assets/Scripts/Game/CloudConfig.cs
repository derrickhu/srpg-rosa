namespace Wujin
{
    /// <summary>
    /// 微信小游戏、CloudBase 云开发与流量主广告位全局配置
    /// （100% 复用原版《无尽纹章》legacy-pixi 的 AppId、CDN 桶前缀与各场景激励视频广告位 ID）。
    /// </summary>
    public static class CloudConfig
    {
        public const string GameKey = "wujin_wenzhang";
        public const string GameName = "无尽纹章";
        public const string AppId = "wx66bc130bc0543621";

        // CloudBase 环境与 COS CDN（与原版 config/game.json 完全一致）
        public const string CloudbaseEnv = "rosa-env-d7grf78r5dbd37323";
        public const string CloudbaseBucket = "726f-rosa-env-d7grf78r5dbd37323-1414200063";
        public const string CloudbasePublicBaseUrl = "https://726f-rosa-env-d7grf78r5dbd37323-1414200063.tcb.qcloud.la";
        public const string AssetCdn = CloudbasePublicBaseUrl + "/" + GameKey;

        // 复用原版 legacy-pixi/src/platform/wxPlatform.ts 流量主激励视频广告位 ID
        public const string AdLootRefresh = "adunit-e4b32e99968edcea";      // 三选一重随 / 三选一全收
        public const string AdShopRefresh = "adunit-acf6a35bbf1db91b";      // 补给刷新 / 巡逻双倍 / 秘匣补领
        public const string AdExtraDeploy = "adunit-d38d1888866177c1";      // 战前领地形券 / 补充体力
        public const string AdRevive = "adunit-75d725546bf4aacd";           // 战败满血复活重战
        public const string AdRecruitCharacter = "adunit-fef31ada9aa01c07"; // 招募页视频免费祈愿
        public const string RewardedAdUnitId = AdLootRefresh;

        public static string GetRewardedAdUnitId(string placement)
        {
            switch (placement)
            {
                case "loot_reroll":
                case "loot_take_all":
                    return AdLootRefresh;
                case "patrol_2x":
                case "free_boxes":
                    return AdShopRefresh;
                case "deploy_ticket":
                case "add_stamina":
                    return AdExtraDeploy;
                case "revive_retry":
                    return AdRevive;
                case "free_recruit":
                    return AdRecruitCharacter;
                default:
                    return RewardedAdUnitId;
            }
        }

        // CloudBase HTTP 访问服务（/wujin-wenzhang-api）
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
