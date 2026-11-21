using System;
using System.Collections;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Wujin
{
    [Serializable] public sealed class CloudPayload { public string save; }
    [Serializable] public sealed class CloudRemote { public long updatedAt; public CloudPayload payload; }
    [Serializable]
    public sealed class CloudData
    {
        public string token;
        public string userId;
        public string platform;
        public long expiresAt;
        public bool exists;
        public long updatedAt;
        public CloudPayload payload;
        public CloudRemote remote;
    }
    [Serializable]
    public sealed class CloudReply
    {
        public bool ok;
        public string code;
        public string error;
        public CloudData data;
    }
    [Serializable]
    public sealed class PushBody
    {
        public int schemaVersion;
        public long updatedAt;
        public long baseRemoteUpdatedAt;
        public string clientFingerprint;
        public CloudPayload payload;
    }

    public static class Backend
    {
        [Serializable] sealed class LoginBody { public string platform; public string code; public string anonId; }
        [Serializable] sealed class StoredToken { public string token; public string userId; public string platform; public long expiresAt; }

        static StoredToken _tok;
        public static string UserId => _tok != null ? _tok.userId : "";
        static bool UseWx => !Application.isEditor && WxType() != null;
        static string PlatformCode => UseWx ? "wx" : "anon";

        public static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public static IEnumerator EnsureToken(Action<string> done)
        {
            long now = NowMs();
            if (_tok != null && _tok.expiresAt - now > 60000L) { done(null); yield break; }
            var raw = PlayerPrefs.GetString(CloudConfig.TokenKey, "");
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    var cached = JsonUtility.FromJson<StoredToken>(raw);
                    if (cached != null && !string.IsNullOrEmpty(cached.token) && cached.expiresAt - now > 60000L)
                    {
                        _tok = cached;
                        done(null);
                        yield break;
                    }
                }
                catch { }
            }

            var body = new LoginBody { platform = PlatformCode };
            if (UseWx)
            {
                string code = null, fail = null;
                bool back = false;
                WxLogin(c => { code = c; back = true; }, e => { fail = e; back = true; });
                float until = Time.realtimeSinceStartup + CloudConfig.RequestTimeoutSec;
                while (!back && Time.realtimeSinceStartup < until) yield return null;
                if (string.IsNullOrEmpty(code)) { done("wx.login failed: " + (fail ?? "timeout")); yield break; }
                body.code = code;
            }
            else body.anonId = GetAnonId();

            long status = 0;
            CloudReply reply = null;
            yield return Post(CloudConfig.LoginPath, JsonUtility.ToJson(body), null, (s, r) => { status = s; reply = r; });
            if (status != 200 || reply == null || !reply.ok || reply.data == null || string.IsNullOrEmpty(reply.data.token))
            {
                done("login status=" + status);
                yield break;
            }
            _tok = new StoredToken
            {
                token = reply.data.token,
                userId = reply.data.userId ?? "",
                platform = body.platform,
                expiresAt = reply.data.expiresAt
            };
            PlayerPrefs.SetString(CloudConfig.TokenKey, JsonUtility.ToJson(_tok));
            PlayerPrefs.Save();
            done(null);
        }

        public static IEnumerator Call(string path, string json, Action<long, CloudReply, string> done)
        {
            string err = null;
            yield return EnsureToken(e => err = e);
            if (err != null) { done(0, null, err); yield break; }
            long status = 0;
            CloudReply reply = null;
            yield return Post(path, json, _tok.token, (s, r) => { status = s; reply = r; });
            if (status == 401)
            {
                _tok = null;
                PlayerPrefs.DeleteKey(CloudConfig.TokenKey);
                yield return EnsureToken(e => err = e);
                if (err != null) { done(401, reply, err); yield break; }
                yield return Post(path, json, _tok.token, (s, r) => { status = s; reply = r; });
            }
            bool ok = status == 200 && reply != null && reply.ok;
            done(status, reply, ok ? null : ("http " + status));
        }

        public static IEnumerator CallRaw(string path, string json, Action<long, string, string> done)
        {
            string err = null;
            yield return EnsureToken(e => err = e);
            if (err != null) { done(0, null, err); yield break; }
            using (var req = BuildReq(path, json, _tok.token))
            {
                yield return req.SendWebRequest();
                long st = req.responseCode;
                string txt = req.downloadHandler != null ? req.downloadHandler.text : "";
                done(st, txt, req.result == UnityWebRequest.Result.Success ? null : req.error);
            }
        }

        static IEnumerator Post(string path, string json, string bearer, Action<long, CloudReply> done)
        {
            using (var req = BuildReq(path, json, bearer))
            {
                yield return req.SendWebRequest();
                CloudReply r = null;
                if (req.downloadHandler != null && !string.IsNullOrEmpty(req.downloadHandler.text))
                {
                    try { r = JsonUtility.FromJson<CloudReply>(req.downloadHandler.text); } catch { }
                }
                done(req.responseCode, r);
            }
        }

        static UnityWebRequest BuildReq(string path, string json, string bearer)
        {
            var bytes = Encoding.UTF8.GetBytes(string.IsNullOrEmpty(json) ? "{}" : json);
            var req = new UnityWebRequest(CloudConfig.BaseUrl + path, "POST")
            {
                uploadHandler = new UploadHandlerRaw(bytes),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = CloudConfig.RequestTimeoutSec
            };
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(bearer)) req.SetRequestHeader("Authorization", "Bearer " + bearer);
            return req;
        }

        public static string GetAnonId()
        {
            string id = PlayerPrefs.GetString(CloudConfig.AnonKey, "");
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(CloudConfig.AnonKey, id);
                PlayerPrefs.Save();
            }
            return id;
        }

        static Type WxType() => Type.GetType("WeChatWASM.WX, wx-runtime") ?? Type.GetType("WeChatWASM.WX");

        static void WxLogin(Action<string> ok, Action<string> fail)
        {
            try
            {
                var wx = WxType();
                var optType = wx?.Assembly.GetType("WeChatWASM.LoginOption");
                var resType = wx?.Assembly.GetType("WeChatWASM.LoginSuccessCallbackResult");
                var errType = wx?.Assembly.GetType("WeChatWASM.RequestFailCallbackErr");
                var login = wx?.GetMethod("Login", BindingFlags.Public | BindingFlags.Static);
                if (optType == null || resType == null || login == null) { fail("no wx.login"); return; }
                var opt = Activator.CreateInstance(optType);
                var codeField = resType.GetField("code");
                Action<object> onOk = obj => ok(codeField?.GetValue(obj) as string);
                var delType = typeof(Action<>).MakeGenericType(resType);
                var succField = optType.GetField("success");
                succField?.SetValue(opt, Delegate.CreateDelegate(delType, onOk.Target, onOk.Method));
                if (errType != null)
                {
                    Action<object> onFail = _ => fail("wx.login error");
                    var fDel = typeof(Action<>).MakeGenericType(errType);
                    optType.GetField("fail")?.SetValue(opt, Delegate.CreateDelegate(fDel, onFail.Target, onFail.Method));
                }
                login.Invoke(null, new[] { opt });
            }
            catch (Exception e) { fail(e.Message); }
        }
    }
}
