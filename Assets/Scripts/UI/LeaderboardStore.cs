using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 本地排行榜数据：用 PlayerPrefs 持久化。
    /// 每个学号只保留最好成绩（米数最高；米数相同则用时更短），并记录刷新纪录的时刻，
    /// 按米数降序展示。排行榜第四列显示的是「破纪录时间」，不是跑步用时。
    /// </summary>
    public static class LeaderboardStore
    {
        private const string UserListKey = "RunGame_Users";
        private const string ScorePrefix = "RunGame_Score_";
        private const string NamePrefix = "RunGame_Name_";
        private const char Sep = ',';

        // 从后端 MySQL 拉取的排行榜缓存（仅用于展示，数据源在服务端）
        private static List<Entry> cachedEntries = new List<Entry>();

        /// <summary>用后端返回的数据刷新本地展示缓存。</summary>
        public static void SetCachedEntries(List<Entry> list)
        {
            cachedEntries = list ?? new List<Entry>();
        }

        /// <summary>返回后端排行榜缓存。若尚未拉取过，回退到本地 PlayerPrefs 记录（兼容离线查看）。</summary>
        public static List<Entry> GetAll()
        {
            if (cachedEntries != null && cachedEntries.Count > 0)
            {
                var copy = new List<Entry>(cachedEntries);
                copy.Sort(delegate (Entry a, Entry b)
                {
                    int c = b.Meters.CompareTo(a.Meters);
                    return c != 0 ? c : a.Seconds.CompareTo(b.Seconds);
                });
                return copy;
            }
            return GetAllLocal();
        }

        [Serializable]
        public class Entry
        {
            public string StudentId;
            public string UserName;
            public int Meters;
            public float Seconds;

            /// <summary>最近一次刷新个人最高米数的时刻。</summary>
            public string RecordTime;
        }

        /// <summary>保存学号对应的用户名，供排行榜展示。</summary>
        public static void SetUserName(string studentId, string userName)
        {
            if (string.IsNullOrEmpty(studentId) || string.IsNullOrEmpty(userName)) return;
            PlayerPrefs.SetString(NamePrefix + studentId, userName);
            PlayerPrefs.Save();
        }

        /// <summary>读取学号对应的用户名；旧账号没有用户名时回退为学号。</summary>
        public static string GetUserName(string studentId)
        {
            if (string.IsNullOrEmpty(studentId)) return "";
            return PlayerPrefs.GetString(NamePrefix + studentId, studentId);
        }

        /// <summary>把学号登记进用户列表（排行榜只遍历已登记学号）。</summary>
        public static void EnsureUser(string studentId)
        {
            if (string.IsNullOrEmpty(studentId)) return;
            string raw = PlayerPrefs.GetString(UserListKey, "");
            if (string.IsNullOrEmpty(raw))
            {
                PlayerPrefs.SetString(UserListKey, studentId);
                PlayerPrefs.Save();
                return;
            }

            var ids = new List<string>(raw.Split(Sep));
            if (ids.Contains(studentId)) return;
            ids.Add(studentId);
            PlayerPrefs.SetString(UserListKey, string.Join(Sep.ToString(), ids.ToArray()));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 提交一局成绩：仅当刷新个人最高米数（或同米数更快）时才覆盖，
        /// 同时把当前系统时间记为「破纪录时间」。
        /// </summary>
        public static void Submit(string studentId, int meters, float seconds)
        {
            if (string.IsNullOrEmpty(studentId)) return;
            EnsureUser(studentId);

            string key = ScorePrefix + studentId;
            Entry best = ReadEntry(key);
            if (best == null || meters > best.Meters || (meters == best.Meters && seconds < best.Seconds))
            {
                WriteEntry(key, new Entry
                {
                    StudentId = studentId,
                    Meters = meters,
                    Seconds = seconds,
                    RecordTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                });
            }
        }

        /// <summary>本地 PlayerPrefs 兜底：按米数降序、同米数按用时升序返回所有有成绩的学号。</summary>
        private static List<Entry> GetAllLocal()
        {
            var result = new List<Entry>();
            string raw = PlayerPrefs.GetString(UserListKey, "");
            if (string.IsNullOrEmpty(raw)) return result;

            string[] ids = raw.Split(Sep);
            for (int i = 0; i < ids.Length; i++)
            {
                if (string.IsNullOrEmpty(ids[i])) continue;
                Entry e = ReadEntry(ScorePrefix + ids[i]);
                if (e != null) result.Add(e);
            }

            result.Sort(delegate (Entry a, Entry b)
            {
                int c = b.Meters.CompareTo(a.Meters);
                return c != 0 ? c : a.Seconds.CompareTo(b.Seconds);
            });
            return result;
        }

        /// <summary>把秒数格式化为 mm:ss.s，方便排行榜展示。</summary>
        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int m = Mathf.FloorToInt(seconds / 60f);
            float s = seconds - m * 60f;
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00.0}", m, s);
        }

        private static Entry ReadEntry(string key)
        {
            if (!PlayerPrefs.HasKey(key)) return null;
            string raw = PlayerPrefs.GetString(key, "");
            string[] parts = raw.Split('|');
            if (parts.Length < 2) return null;

            int meters;
            float seconds;
            if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out meters)) return null;
            if (!float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds)) return null;

            // 兼容旧格式（只有 米数|秒数）：破纪录时间留空，等下次刷新纪录时补上
            string recordTime = parts.Length >= 3 ? parts[2] : "";
            string id = key.Substring(ScorePrefix.Length);

            return new Entry
            {
                StudentId = id,
                // 旧账号没有用户名时回退显示学号
                UserName = PlayerPrefs.GetString(NamePrefix + id, id),
                Meters = meters,
                Seconds = seconds,
                RecordTime = recordTime
            };
        }

        private static void WriteEntry(string key, Entry e)
        {
            PlayerPrefs.SetString(key,
                e.Meters.ToString(CultureInfo.InvariantCulture) + "|" +
                e.Seconds.ToString("F2", CultureInfo.InvariantCulture) + "|" +
                (e.RecordTime ?? ""));
            PlayerPrefs.Save();
        }
    }
}
