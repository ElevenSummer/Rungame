using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoinRushVR
{
    /// <summary>
    /// 本局流程与成绩：统计距离（成绩口径 = 跑动米数，向下取整）、金币数量与用时，
    /// 处理撞障碍结算与重开。金币仅用于展示，不计入成绩。
    /// 结算或重开时把成绩提交给本地排行榜（LeaderboardStore），
    /// 刷新最高米数时同时记录破纪录时间。
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }

        public bool IsRunning { get; private set; }
        public int Coins { get; private set; }
        public float DistanceMeters { get; private set; }

        /// <summary>本局已跑时间（秒），结算时随米数一起计入排行榜。</summary>
        public float RunTimeSeconds { get; private set; }

        /// <summary>成绩口径：本局跑动距离，向下取整的米数。</summary>
        public int FinalDistanceMeters => Mathf.FloorToInt(DistanceMeters);

        public event Action OnRunEnded;
        public event Action<int> OnCoinChanged;

        private PlayerController player;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            // 登录成功后先进「开始游戏」页，玩家点击才开始本局
            AuthState.RunStartRequested += HandleStartRun;
        }

        private void OnDestroy()
        {
            AuthState.RunStartRequested -= HandleStartRun;
        }

        private void HandleStartRun()
        {
            if (!AuthState.IsLoggedIn) return;
            BeginRun();
        }

        private void Update()
        {
            if (IsRunning)
            {
                RunTimeSeconds += Time.deltaTime;
                if (player != null)
                {
                    DistanceMeters = Mathf.Max(DistanceMeters, player.DistanceMeters);
                }
            }

            // 灰盒阶段用 R 键快速重开，验证用；真机阶段由 UI 按钮调用 Restart()
            if (AuthState.IsLoggedIn && Input.GetKeyDown(KeyCode.R))
            {
                Restart();
            }
        }

        /// <summary>
        /// 灰盒调试 HUD：金币/结算提示等辅助信息。跑动米数已由 DistanceHud 固定在左上角，
        /// 这里不再重复绘制；正式 UI 完成后可把 showDebugHud 设为 false。
        /// </summary>
        public bool showDebugHud = true;

        private void OnGUI()
        {
            // 死亡后由排行榜结算页接管展示，这里不再画调试文字，避免盖在 UI 上
            if (!showDebugHud || !AuthState.IsLoggedIn || !IsRunning) return;

            GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 22 };
            style.normal.textColor = Color.white;

            // 左上角留给 DistanceHud，其余调试信息顺延，避免遮挡。
            GUI.Label(new Rect(20, 116, 420, 40), "金币: " + Coins, style);
        }

        public void BeginRun()
        {
            Coins = 0;
            DistanceMeters = 0f;
            RunTimeSeconds = 0f;
            // 复位角色与赛道，支持死亡后不重载场景直接开新局
            if (player != null) player.ResetForNewRun();
            TrackGenerator generator = FindFirstObjectByType<TrackGenerator>();
            if (generator != null) generator.ResetForNewRun();
            IsRunning = true;
            OnCoinChanged?.Invoke(0);
        }

        /// <summary>增加金币数：普通金币加 1，特殊金币加 5。</summary>
        public void AddCoin(int amount = 1)
        {
            if (!IsRunning) return;
            Coins += amount;
            OnCoinChanged?.Invoke(Coins);
        }

        /// <summary>由 Obstacle 触发：结束本局并停止角色移动。</summary>
        public void HitObstacle()
        {
            if (!IsRunning) return;
            IsRunning = false;
            if (player != null) player.Hit();
            SubmitScoreToLeaderboard();
            OnRunEnded?.Invoke();
            Debug.Log("[GameFlow] 本局结束，成绩(米)=" + FinalDistanceMeters + "，用时=" +
                      RunTimeSeconds.ToString("F1") + "s，金币=" + Coins);
        }

        /// <summary>重开一局：重载当前场景。灰盒阶段够用，后续可改为原地复位。</summary>
        public void Restart()
        {
            // 主动重开也保留当前成绩，避免跑了很远却没撞障碍时丢失记录
            SubmitScoreToLeaderboard();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>把当前成绩计入排行榜：每个学号只保留最高米数。</summary>
        private void SubmitScoreToLeaderboard()
        {
            string sid = AuthState.CurrentStudentId;
            if (string.IsNullOrEmpty(sid)) return;
            LeaderboardStore.Submit(sid, FinalDistanceMeters, RunTimeSeconds);
            Debug.Log("[GameFlow] 成绩已计入排行榜: " + sid + " / " + FinalDistanceMeters + " m / " +
                      RunTimeSeconds.ToString("F1") + " s");
        }
    }
}
