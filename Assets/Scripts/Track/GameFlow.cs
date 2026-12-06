using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoinRushVR
{
    /// <summary>
    /// 本局流程与成绩：统计距离（成绩口径 = 跑动米数，向下取整）、金币数量，
    /// 处理撞障碍结算与重开。金币仅用于展示，不计入成绩。
    /// 排行榜上传由后端部分（成员 C）在结算时调用本类的 FinalDistanceMeters。
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }

        public bool IsRunning { get; private set; }
        public int Coins { get; private set; }
        public float DistanceMeters { get; private set; }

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
            BeginRun();
        }

        private void Update()
        {
            if (IsRunning && player != null)
            {
                DistanceMeters = Mathf.Max(DistanceMeters, player.DistanceMeters);
            }

            // 灰盒阶段用 R 键快速重开，验证用；真机阶段由 UI 按钮调用 Restart()
            if (Input.GetKeyDown(KeyCode.R))
            {
                Restart();
            }
        }

        /// <summary>
        /// 灰盒调试 HUD：直接把成绩（米）画在屏幕上，方便 PC 键盘验证。
        /// 正式 UI（成员 B 负责）完成后可把 showDebugHud 设为 false。
        /// </summary>
        public bool showDebugHud = true;

        private void OnGUI()
        {
            if (!showDebugHud) return;

            GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 22 };
            style.normal.textColor = Color.white;

            GUI.Label(new Rect(20, 20, 460, 40), "燕子快跑 · 成绩(距离): " + FinalDistanceMeters + " m", style);
            GUI.Label(new Rect(20, 52, 420, 40), "金币: " + Coins, style);

            if (!IsRunning)
            {
                GUI.Label(new Rect(20, 110, 600, 40), "本局结束 — 成绩 " + FinalDistanceMeters + " m", style);
                GUI.Label(new Rect(20, 142, 600, 40), "按 R 重新开始", style);
            }
            else
            {
                GUI.Label(new Rect(20, Screen.height - 62, 780, 40),
                    "A/D 变道 · W/空格 跳(校园物品) · S/Ctrl 滑铲(校门横幅) · 行走师生靠变道躲 · R 重开", style);
                GUI.Label(new Rect(20, Screen.height - 34, 500, 40),
                    "浙大宁波理工学院 · 燕子快跑（灰盒演示）", style);
            }
        }

        public void BeginRun()
        {
            Coins = 0;
            DistanceMeters = 0f;
            IsRunning = true;
            OnCoinChanged?.Invoke(0);
        }

        public void AddCoin()
        {
            if (!IsRunning) return;
            Coins++;
            OnCoinChanged?.Invoke(Coins);
        }

        /// <summary>由 Obstacle 触发：结束本局并停止角色移动。</summary>
        public void HitObstacle()
        {
            if (!IsRunning) return;
            IsRunning = false;
            if (player != null) player.Hit();
            OnRunEnded?.Invoke();
            Debug.Log("[GameFlow] 本局结束，成绩(米)=" + FinalDistanceMeters + "，金币=" + Coins);
        }

        /// <summary>重开一局：重载当前场景。灰盒阶段够用，后续可改为原地复位。</summary>
        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
