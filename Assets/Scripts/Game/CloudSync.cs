using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Wujin.Sim;

namespace Wujin
{
    /// <summary>云存档双向同步服务 + 微信云开发战区排行榜服务。</summary>
    public sealed class CloudSync : MonoBehaviour
    {
        [Serializable]
        sealed class SyncMeta
        {
            public long updatedAt;
            public long baseRemote;
            public bool dirty;
        }

        static CloudSync _it;
        SyncMeta _m = new SyncMeta();
        bool _ready;
        bool _syncing;
        float _pushAt = -1f;

        public static event Action Imported;

        static CloudSync It
        {
            get
            {
                if (_it != null) return _it;
                var go = new GameObject("CloudSync");
                DontDestroyOnLoad(go);
                _it = go.AddComponent<CloudSync>();
                _it.LoadMeta();
                return _it;
            }
        }

        public static void Startup(Action onDone) => It.StartCoroutine(It.RunStartup(onDone));

        public static void Touch()
        {
            if (_it == null) return;
            _it._m.updatedAt = Math.Max(Backend.NowMs(), _it._m.updatedAt + 1);
            _it._m.dirty = true;
            _it.SaveMeta();
            _it._pushAt = Time.realtimeSinceStartup + CloudConfig.Debounce;
        }

        void LoadMeta()
        {
            var raw = PlayerPrefs.GetString(CloudConfig.SyncMetaKey, "");
            if (!string.IsNullOrEmpty(raw))
            {
                try { _m = JsonUtility.FromJson<SyncMeta>(raw) ?? new SyncMeta(); } catch { _m = new SyncMeta(); }
            }
        }

        void SaveMeta()
        {
            PlayerPrefs.SetString(CloudConfig.SyncMetaKey, JsonUtility.ToJson(_m));
            PlayerPrefs.Save();
        }

        IEnumerator RunStartup(Action onDone)
        {
            bool finished = false;
            StartCoroutine(PullRoutine(() => finished = true));
            float until = Time.realtimeSinceStartup + CloudConfig.StartupTimeout;
            while (!finished && Time.realtimeSinceStartup < until) yield return null;
            onDone?.Invoke();
        }

        IEnumerator PullRoutine(Action done)
        {
            string err = null;
            yield return Backend.EnsureToken(e => err = e);
            if (err != null) { done(); yield break; }

            CloudReply rep = null;
            yield return Backend.Call(CloudConfig.PullPath, "{}", (_, r, e) => { rep = r; err = e; });
            _ready = err == null && rep != null && rep.ok;
            if (_ready && rep.data != null && rep.data.exists && rep.data.payload != null)
            {
                if (rep.data.updatedAt > _m.updatedAt && Profile.ApplyCloud(rep.data.payload.save))
                {
                    _m.updatedAt = rep.data.updatedAt;
                    _m.baseRemote = rep.data.updatedAt;
                    _m.dirty = false;
                    SaveMeta();
                    Imported?.Invoke();
                }
            }
            done();
        }

        void Update()
        {
            if (_ready && !_syncing && _m.dirty && _pushAt > 0f && Time.realtimeSinceStartup >= _pushAt)
            {
                _pushAt = -1f;
                StartCoroutine(PushRoutine());
            }
        }

        IEnumerator PushRoutine()
        {
            _syncing = true;
            var body = new PushBody
            {
                schemaVersion = CloudConfig.SchemaVersion,
                updatedAt = _m.updatedAt,
                baseRemoteUpdatedAt = _m.baseRemote,
                clientFingerprint = Backend.GetAnonId(),
                payload = new CloudPayload { save = Profile.Raw }
            };
            yield return Backend.Call(CloudConfig.PushPath, JsonUtility.ToJson(body), (status, rep, err) =>
            {
                if (err == null && rep != null && rep.ok)
                {
                    _m.baseRemote = rep.data != null ? rep.data.updatedAt : _m.updatedAt;
                    _m.dirty = false;
                    SaveMeta();
                }
                else if (status == 409 && rep?.data?.remote?.payload != null)
                {
                    if (Profile.ApplyCloud(rep.data.remote.payload.save))
                    {
                        _m.updatedAt = rep.data.remote.updatedAt;
                        _m.baseRemote = rep.data.remote.updatedAt;
                        _m.dirty = false;
                        SaveMeta();
                        Imported?.Invoke();
                    }
                }
            });
            _syncing = false;
        }
    }

    public static class RankService
    {
        [Serializable]
        public sealed class RankRow
        {
            public string userId;
            public string name;
            public int cleared;
            public int stars;
            public int power;
            public int likes;
            public bool me;
        }

        [Serializable] sealed class ListData { public RankRow[] top; public int rank; }
        [Serializable] sealed class ListReply { public bool ok; public ListData data; }
        [Serializable]
        sealed class SubmitReq
        {
            public string name;
            public int cleared;
            public int stars;
            public int power;
            public int hero;
        }

        public static List<RankRow> CachedRows = new List<RankRow>();
        public static int MyRank = 1;

        public static IEnumerator SubmitAndFetch(MonoBehaviour host, string board, Action onDone)
        {
            var s = Profile.S;
            var sub = new SubmitReq
            {
                name = string.IsNullOrEmpty(s.PlayerName) ? "纹章统帅" : s.PlayerName,
                cleared = SrpgMeta.TotalClearedChapters(s),
                stars = SrpgMeta.TotalStarsEarned(s),
                power = SrpgMeta.CalcTotalPower(s),
                hero = s.Squad.Count > 0 ? s.Squad[0] : 0
            };
            yield return Backend.CallRaw(CloudConfig.RankSubmitPath, JsonUtility.ToJson(sub), (_, __, ___) => { });

            string raw = null;
            yield return Backend.CallRaw(CloudConfig.RankListPath, "{\"board\":\"" + board + "\"}", (_, txt, err) =>
            {
                if (err == null) raw = txt;
            });

            CachedRows.Clear();
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    var parsed = JsonUtility.FromJson<ListReply>(raw);
                    if (parsed != null && parsed.ok && parsed.data != null && parsed.data.top != null)
                    {
                        CachedRows.AddRange(parsed.data.top);
                        MyRank = parsed.data.rank > 0 ? parsed.data.rank : 1;
                    }
                }
                catch { }
            }

            if (CachedRows.Count == 0)
            {
                CachedRows.Add(new RankRow
                {
                    userId = "local",
                    name = sub.name,
                    cleared = sub.cleared,
                    stars = sub.stars,
                    power = sub.power,
                    likes = 0,
                    me = true
                });
                MyRank = 1;
            }
            onDone?.Invoke();
        }
    }
}
