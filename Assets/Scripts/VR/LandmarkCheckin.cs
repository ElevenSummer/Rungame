using System.Collections.Generic;
using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 校园地标打卡：经过赛道两侧地标时，用右手射线指向侧方并按扳机（鼠标左键/空格）打卡。
    /// 打卡成功：点亮该地标、快门音、手柄震动；本局打卡数 +1。
    /// 8 种地标与 CampusScenery 的 case 顺序一致；点亮状态用 PlayerPrefs 跨局累计持久化。
    /// </summary>
    public class LandmarkCheckin : MonoBehaviour
    {
        // 与 CampusScenery.PickLandmark 的 0~7 顺序一致
        public static readonly string[] LandmarkNames = {
            "图书信息中心", "可珍讲堂", "石麟大楼", "风雨操场",
            "食堂", "教学楼 SN 区", "求是之门", "启新之钟"
        };
        private const string Prefix = "RunGame_Landmark_";
        private const float CheckRange = 20f;   // 地标触发距离（米）
        private const string AnchorToken = "Landmark";

        private readonly HashSet<int> runChecked = new HashSet<int>();
        private float cooldown;

        public static LandmarkCheckin Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (FindFirstObjectByType<LandmarkCheckin>() != null) return;
            new GameObject("LandmarkCheckin").AddComponent<LandmarkCheckin>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            GameFlow f = GameFlow.Instance;
            if (f != null) f.OnRewardChanged += OnReward;
        }

        private void OnDestroy()
        {
            GameFlow f = GameFlow.Instance;
            if (f != null) f.OnRewardChanged -= OnReward;
        }

        private void OnReward(string msg) { /* 提示由 GameFlow HUD 统一显示 */ }

        private void Update()
        {
            GameFlow f = GameFlow.Instance;
            if (f == null || !f.IsRunning) return;
            if (cooldown > 0f) cooldown -= Time.deltaTime;

            VRInput v = VRInput.Instance;
            // 打卡属"互动"，左右手柄扳机都可以；击掌"选择效果"阶段用扳机选效果，此时不打卡避免冲突
            bool trigger = v != null && (v.RightTriggerDown || v.LeftTriggerDown);
            if (!trigger || cooldown > 0f || HighFiveController.IsChoosing) return;

            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;

            // 找最近的地标 anchor（名字含 "#kind"），且在触发距离内
            int kind = -1;
            float best = CheckRange;
            CampusScenery scenery = FindFirstObjectByType<CampusScenery>();
            if (scenery == null) return;

            for (int i = 0; i < scenery.transform.childCount; i++)
            {
                Transform anchor = scenery.transform.GetChild(i);
                if (!anchor.name.StartsWith(AnchorToken)) continue;
                int h = anchor.name.IndexOf('#');
                if (h < 0 || h + 1 >= anchor.name.Length) continue;
                int k;
                if (!int.TryParse(anchor.name.Substring(h + 1), out k)) continue;
                if (k < 0 || k >= LandmarkNames.Length) continue;

                float d = Vector3.Distance(player.transform.position, anchor.position);
                if (d < best) { best = d; kind = k; }
            }

            if (kind < 0) return;
            CheckIn(kind, v);
        }

        private void CheckIn(int kind, VRInput v)
        {
            cooldown = 0.6f;
            bool firstTime = !PlayerPrefs.HasKey(Prefix + kind);
            if (firstTime) PlayerPrefs.SetInt(Prefix + kind, 1);
            PlayerPrefs.Save();
            runChecked.Add(kind);

            // 快门音 + 震动
            SfxAudio shutter = SfxAudio.Instance;
            if (shutter != null) shutter.PlayShutter();
            v.Vibrate(0.5f, 0.1f);

            GameFlow f = GameFlow.Instance;
            if (f != null)
                f.NotifyReward("打卡 " + LandmarkNames[kind] + (firstTime ? "（新点亮）" : ""));
            Debug.Log("[LandmarkCheckin] 打卡: " + LandmarkNames[kind]);
        }

        public int RunCheckedCount => runChecked.Count;
        public int TotalUnlockedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < LandmarkNames.Length; i++)
                    if (PlayerPrefs.HasKey(Prefix + i)) n++;
                return n;
            }
        }
        public bool IsUnlocked(int kind) => PlayerPrefs.HasKey(Prefix + kind);
        public bool IsCheckedThisRun(int kind) => runChecked.Contains(kind);

        public void ResetRun() { runChecked.Clear(); }
    }
}
