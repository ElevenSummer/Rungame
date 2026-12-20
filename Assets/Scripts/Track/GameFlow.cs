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

        // ---- 击掌奖励状态（由 HighFiveController 驱动）----
        /// <summary>护盾：激活时可抵挡一次撞击而不死，持续 10 秒后自动失效。</summary>
        public bool ShieldActive { get; private set; }
        /// <summary>加速倍率：击掌加速时大于 1，影响 PlayerController 前进速度。</summary>
        public float SpeedMultiplier { get; private set; } = 1f;
        private float boostTimer;
        private float shieldTimer;

        public event Action OnRunEnded;
        public event Action<int> OnCoinChanged;
        public event Action<string> OnRewardChanged; // 护盾/加速状态变化，供 HUD 提示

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

                if (dodgeCooldown > 0f) dodgeCooldown -= Time.deltaTime;

                // 击掌加速倒计时
                if (boostTimer > 0f)
                {
                    boostTimer -= Time.deltaTime;
                    if (boostTimer <= 0f)
                    {
                        boostTimer = 0f;
                        SpeedMultiplier = 1f;
                        OnRewardChanged?.Invoke("加速结束");
                    }
                }

                // 击掌护盾倒计时
                if (ShieldActive && shieldTimer > 0f)
                {
                    shieldTimer -= Time.deltaTime;
                    if (shieldTimer <= 0f)
                    {
                        shieldTimer = 0f;
                        ShieldActive = false;
                        OnRewardChanged?.Invoke("护盾结束");
                    }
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

            // 握把冲刺体力条
            if (player != null)
            {
                GUIStyle st = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                st.normal.textColor = player.IsSprinting
                    ? new Color(1f, 0.75f, 0.30f) : new Color(0.75f, 0.85f, 0.70f);
                GUI.Label(new Rect(20, 92, 300, 30),
                    (player.IsSprinting ? "冲刺中 " : "体力 ") + Mathf.RoundToInt(player.Stamina * 100f) + "%", st);
            }

            // 击掌状态提示（护盾/加速/门槛不足）
            if (ShieldActive)
            {
                GUIStyle shield = new GUIStyle(GUI.skin.label) { fontSize = 20 };
                shield.normal.textColor = new Color(0.40f, 0.85f, 1f);
                GUI.Label(new Rect(20, 156, 420, 40), "护盾就位 · 可抵挡一次撞击", shield);
            }
            if (HighFiveController.HintTime > 0f && !string.IsNullOrEmpty(HighFiveController.HudHint))
            {
                // 击掌/选择提示是核心交互，居中大字突出显示
                GUIStyle hint = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 26,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };
                hint.normal.textColor = new Color(1f, 0.94f, 0.55f);
                float bw = Mathf.Min(720f, Screen.width - 80f);
                GUI.Box(new Rect((Screen.width - bw) * 0.5f, Screen.height * 0.22f, bw, 66f),
                    HighFiveController.HudHint, hint);
            }
        }

        /// <summary>击掌奖励：加速一段时间。</summary>
        public void ActivateBoost(float multiplier, float duration)
        {
            SpeedMultiplier = Mathf.Max(1f, multiplier);
            boostTimer = Mathf.Max(boostTimer, duration);
            OnRewardChanged?.Invoke("击掌加速 x" + SpeedMultiplier.ToString("F1"));
        }

        /// <summary>击掌奖励：获得护盾，持续 duration 秒后自动失效。</summary>
        public void ActivateShield(float duration = 10f)
        {
            ShieldActive = true;
            shieldTimer = Mathf.Max(0f, duration);
            OnRewardChanged?.Invoke("击掌护盾已就位（" + duration.ToString("0") + " 秒）");
        }

        /// <summary>通用奖励提示（打卡等系统调用），转发给 HUD。</summary>
        public void NotifyReward(string msg)
        {
            OnRewardChanged?.Invoke(msg);
        }

        private float dodgeCooldown;

        /// <summary>完美闪避：贴着障碍擦身而过时给短暂加速 + 震动，带冷却避免刷屏。</summary>
        public void PerfectDodge()
        {
            if (!IsRunning || dodgeCooldown > 0f) return;
            dodgeCooldown = 2.5f;
            ActivateBoost(1.35f, 1f);
            VRInput v = VRInput.Instance;
            if (v != null) v.Vibrate(0.4f, 0.1f);
            NotifyReward("完美闪避！+加速");
        }

        public void BeginRun()
        {
            Coins = 0;
            DistanceMeters = 0f;
            RunTimeSeconds = 0f;
            ShieldActive = false;
            SpeedMultiplier = 1f;
            boostTimer = 0f;
            shieldTimer = 0f;
            LandmarkCheckin lcCheckin = LandmarkCheckin.Instance;
            if (lcCheckin != null) lcCheckin.ResetRun();
            HighFiveController highFive = HighFiveController.Instance;
            if (highFive != null) highFive.ResetRun();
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

        /// <summary>由 Obstacle 触发：若有护盾则抵挡一次，否则结束本局。</summary>
        public void HitObstacle()
        {
            if (!IsRunning) return;
            if (ShieldActive)
            {
                ShieldActive = false;
                shieldTimer = 0f;
                OnRewardChanged?.Invoke("护盾抵挡了撞击！");
                VRInput v = VRInput.Instance;
                if (v != null) v.Vibrate(0.8f, 0.25f);
                Debug.Log("[GameFlow] 护盾抵挡一次撞击");
                return;
            }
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

        /// <summary>把当前成绩计入排行榜：优先上报后端 MySQL，本地 PlayerPrefs 作为即时兜底。</summary>
        private void SubmitScoreToLeaderboard()
        {
            string sid = AuthState.CurrentStudentId;
            if (string.IsNullOrEmpty(sid)) return;

            // 本地即时写入，保证断网时结算页也有成绩显示
            LeaderboardStore.Submit(sid, FinalDistanceMeters, RunTimeSeconds);

            // 上报后端（数据权威源在 MySQL），生成唯一对局 ID 防重复提交
            NetworkClient net = NetworkClient.Instance;
            if (net != null)
            {
                string runId = net.NewRunId();
                net.Submit(sid, FinalDistanceMeters, RunTimeSeconds, runId, resp => {
                    if (resp == null || !resp.ok)
                        Debug.LogWarning("[GameFlow] 成绩上报后端失败: " + (resp != null ? resp.msg : "无响应"));
                    else
                        Debug.Log("[GameFlow] 成绩已上报后端: " + sid + " / " + FinalDistanceMeters + " m");
                });
            }
            Debug.Log("[GameFlow] 本局成绩: " + sid + " / " + FinalDistanceMeters + " m / " +
                      RunTimeSeconds.ToString("F1") + " s");
        }
    }
}
