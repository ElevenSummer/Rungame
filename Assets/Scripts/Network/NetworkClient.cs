using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace CoinRushVR
{
    /// <summary>
    /// 网络客户端：用 UnityWebRequest 与后端 API 通信，玩家数据存 MySQL。
    /// 提供 注册/登录/上报成绩/排行榜 四个异步方法，主线程回调。
    /// 服务器地址见 serverBaseUrl；本机 PC 演示默认 http://127.0.0.1:3000。
    /// 断网时回调 ok=false 并给出中文提示，UI 侧据此显示，游戏不崩溃。
    /// </summary>
    public class NetworkClient : MonoBehaviour
    {
        public static NetworkClient Instance { get; private set; }

        [Header("后端服务器地址（本机演示用默认即可）")]
        public string serverBaseUrl = "http://127.0.0.1:3000";

        [Header("请求超时（秒）")]
        public int timeoutSeconds = 8;

        // ---- JsonUtility 可序列化的数据类（字段名与后端 JSON 一致）----
        [Serializable]
        public class BaseResp { public bool ok; public string msg; }
        [Serializable]
        public class LoginResp : BaseResp { public string userName; public int bestMeters; }
        [Serializable]
        public class SubmitResp : BaseResp { public int bestMeters; public int meters; }
        [Serializable]
        public class BoardEntry { public string studentId; public string userName; public int meters; public float seconds; public string recordTime; }
        [Serializable]
        public class BoardResp : BaseResp { public BoardEntry[] entries; }

        [Serializable]
        private class RegisterBody { public string studentId; public string userName; public string password; }
        [Serializable]
        private class LoginBody { public string studentId; public string password; }
        [Serializable]
        private class SubmitBody { public string studentId; public int meters; public float seconds; public string clientRunId; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (FindFirstObjectByType<NetworkClient>() != null) return;
            var go = new GameObject("NetworkClient");
            go.AddComponent<NetworkClient>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // 生成一次对局 ID，上报成绩时带上，用于服务端去重
        public string NewRunId()
        {
            return Guid.NewGuid().ToString("N");
        }

        public void Register(string studentId, string userName, string password, Action<BaseResp> cb)
        {
            var body = new RegisterBody { studentId = studentId, userName = userName, password = password };
            PostJson("/api/register", JsonUtility.ToJson(body), (json, err) => {
                cb(Parse<BaseResp>(json, err));
            });
        }

        public void Login(string studentId, string password, Action<LoginResp> cb)
        {
            var body = new LoginBody { studentId = studentId, password = password };
            PostJson("/api/login", JsonUtility.ToJson(body), (json, err) => {
                cb(Parse<LoginResp>(json, err));
            });
        }

        public void Submit(string studentId, int meters, float seconds, string clientRunId, Action<SubmitResp> cb)
        {
            var body = new SubmitBody { studentId = studentId, meters = meters, seconds = seconds, clientRunId = clientRunId };
            PostJson("/api/submit", JsonUtility.ToJson(body), (json, err) => {
                cb(Parse<SubmitResp>(json, err));
            });
        }

        public void GetLeaderboard(Action<BoardResp> cb)
        {
            GetJson("/api/leaderboard", (json, err) => {
                cb(Parse<BoardResp>(json, err));
            });
        }

        // 拉取排行榜并转换为本地 Entry 列表（供 LeaderboardStore 缓存展示）
        public void RefreshBoardCache(Action<bool, string> done)
        {
            GetLeaderboard(resp => {
                if (resp == null || !resp.ok)
                {
                    string m = resp != null ? resp.msg : "无法连接服务器，请确认后端已启动且网络正常";
                    done(false, m);
                    return;
                }
                var list = new System.Collections.Generic.List<LeaderboardStore.Entry>();
                if (resp.entries != null)
                {
                    for (int i = 0; i < resp.entries.Length; i++)
                    {
                        var e = resp.entries[i];
                        list.Add(new LeaderboardStore.Entry {
                            StudentId = e.studentId, UserName = e.userName,
                            Meters = e.meters, Seconds = e.seconds,
                            RecordTime = e.recordTime
                        });
                    }
                }
                LeaderboardStore.SetCachedEntries(list);
                done(true, "");
            });
        }

        private void PostJson(string path, string jsonBody, Action<string, string> cb)
        {
            StartCoroutine(RequestUnity(path, jsonBody, true, cb));
        }

        private void GetJson(string path, Action<string, string> cb)
        {
            StartCoroutine(RequestUnity(path, null, false, cb));
        }

        private IEnumerator RequestUnity(string path, string jsonBody, bool isPost, Action<string, string> cb)
        {
            string url = serverBaseUrl.TrimEnd('/') + path;
            UnityWebRequest req;
            if (isPost)
            {
                req = new UnityWebRequest(url, "POST");
                byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
            }
            else
            {
                req = UnityWebRequest.Get(url);
            }
            req.timeout = timeoutSeconds;

            yield return req.SendWebRequest();

#if UNITY_2020_1_OR_NEWER
            bool error = req.result != UnityWebRequest.Result.Success;
#else
            bool error = req.isNetworkError || req.isHttpError;
#endif
            if (error)
            {
                cb(null, "无法连接服务器：" + req.error);
            }
            else
            {
                cb(req.downloadHandler.text, null);
            }
            req.Dispose();
        }

        private static T Parse<T>(string json, string err) where T : BaseResp, new()
        {
            if (err != null)
            {
                return new T { ok = false, msg = err };
            }
            try
            {
                T obj = JsonUtility.FromJson<T>(json);
                if (obj == null) return new T { ok = false, msg = "服务器返回数据异常" };
                return obj;
            }
            catch (Exception)
            {
                return new T { ok = false, msg = "服务器返回数据解析失败" };
            }
        }
    }
}
