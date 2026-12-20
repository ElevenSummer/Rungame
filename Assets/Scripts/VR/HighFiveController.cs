using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 燕子击掌玩法（跑酷过程中互动）：
    ///   1) 金币达门槛（60/120/180…，每次 +60）→ 弹出"可与燕子击掌"提示，停留 5 秒；
    ///   2) 玩家挥手击掌（左右手柄皆可）→ 燕子俯冲迎击；
    ///   3) 弹出效果选择提示（加速 / 护盾），停留 5 秒，玩家在跑酷过程中选择；
    ///   4) 选中后效果持续 10 秒；任一提示 5 秒内无操作则消失。
    ///   选择输入：左手柄扳机/键盘 1 = 加速，右手柄扳机/键盘 2 = 护盾。
    /// 每个门槛只提示一次；本局重开时通过 ResetRun 复位。
    /// </summary>
    public class HighFiveController : MonoBehaviour
    {
        private enum Phase { Idle, Invite, Choose }
        private Phase phase = Phase.Idle;

        [Header("金币门槛基数（第 n 次 = 基数 * n）")]
        public int coinStep = 60;
        [Header("提示停留秒数")]
        public float promptSeconds = 5f;
        [Header("加速倍率")]
        public float boostMultiplier = 1.6f;
        [Header("效果持续秒数")]
        public float effectSeconds = 10f;

        private int highFiveCount;      // 本局已成功击掌次数（决定下一档门槛）
        private int offeredTier = -1;   // 已经提示过的档位；避免同一门槛反复弹窗
        private float phaseTimer;
        private string hintText = "";
        private float genericTimer;     // 效果结束等短提示的显示倒计时
        private string genericText = "";

        public static HighFiveController Instance { get; private set; }
        /// <summary>是否正处于"选择效果"阶段（LandmarkCheckin 用它避免扳机冲突）。</summary>
        public static bool IsChoosing => Instance != null && Instance.phase == Phase.Choose;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (FindFirstObjectByType<HighFiveController>() != null) return;
            new GameObject("HighFiveController").AddComponent<HighFiveController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            GameFlow f = GameFlow.Instance;
            if (f != null) f.OnRewardChanged += OnRewardChanged;
        }

        private void OnDestroy()
        {
            GameFlow f = GameFlow.Instance;
            if (f != null) f.OnRewardChanged -= OnRewardChanged;
            if (Instance == this) Instance = null;
        }

        private void OnRewardChanged(string msg)
        {
            // 记录"加速结束/护盾结束/完美闪避"等短提示；
            // 只有在 Idle 阶段才用它覆盖 hintText（下方统一刷新），不刷掉核心的击掌提示。
            genericText = msg;
            genericTimer = 2f;
        }

        private void Update()
        {
            GameFlow f = GameFlow.Instance;
            if (f == null || !f.IsRunning) { hintText = ""; return; }

            if (phaseTimer > 0f) phaseTimer -= Time.deltaTime;
            if (genericTimer > 0f) genericTimer -= Time.deltaTime;
            VRInput v = VRInput.Instance;

            switch (phase)
            {
                case Phase.Idle:
                    int need = coinStep * (highFiveCount + 1);
                    if (offeredTier != highFiveCount && f.Coins >= need)
                    {
                        offeredTier = highFiveCount;
                        phase = Phase.Invite;
                        phaseTimer = promptSeconds;
                        hintText = ""; // 下方统一刷新
                    }
                    break;

                case Phase.Invite:
                    if (v != null && v.HighFiveSwipe)
                    {
                        // 击掌瞬间：燕子俯冲迎击 + 手柄震动
                        SwallowCompanion swallow = FindFirstObjectByType<SwallowCompanion>();
                        if (swallow != null) swallow.PlayHighFive();
                        if (v != null) v.Vibrate(0.7f, 0.18f);
                        phase = Phase.Choose;
                        phaseTimer = promptSeconds;
                    }
                    else if (phaseTimer <= 0f)
                    {
                        // 5 秒未击掌：提示消失，本档位不再提示（直到下一档金币门槛）
                        phase = Phase.Idle;
                        hintText = "";
                    }
                    break;

                case Phase.Choose:
                    bool chooseBoost = (v != null && v.LeftTriggerDown) || Input.GetKeyDown(KeyCode.Alpha1);
                    bool chooseShield = (v != null && v.RightTriggerDown) || Input.GetKeyDown(KeyCode.Alpha2);
                    if (chooseBoost || chooseShield)
                    {
                        if (chooseBoost)
                        {
                            f.ActivateBoost(boostMultiplier, effectSeconds);
                            hintText = "击掌加速 ×" + boostMultiplier.ToString("F1") + " · " + effectSeconds.ToString("0") + " 秒";
                        }
                        else
                        {
                            f.ActivateShield(effectSeconds);
                            hintText = "击掌护盾 · " + effectSeconds.ToString("0") + " 秒";
                        }
                        highFiveCount++;
                        phase = Phase.Idle;
                        phaseTimer = 0f;
                        genericText = hintText;
                        genericTimer = 2f;
                        Debug.Log("[HighFive] 击掌成功，效果持续 " + effectSeconds.ToString("0") + " 秒，下一门槛 " +
                                  coinStep * (highFiveCount + 1));
                    }
                    else if (phaseTimer <= 0f)
                    {
                        // 5 秒未选择：提示消失；本档位不再提示，金币达下一档时会再弹出
                        phase = Phase.Idle;
                        hintText = "";
                    }
                    break;
            }

            // 统一刷新 HUD 提示（带倒计时）
            if (phase == Phase.Invite)
            {
                hintText = "可与燕子击掌！挥手（左右手柄皆可）· " + Mathf.CeilToInt(Mathf.Max(0f, phaseTimer)) + "s";
            }
            else if (phase == Phase.Choose)
            {
                hintText = "选择效果：左手柄扳机/1=加速 · 右手柄扳机/2=护盾 · " +
                           Mathf.CeilToInt(Mathf.Max(0f, phaseTimer)) + "s";
            }
            else if (genericTimer > 0f)
            {
                hintText = genericText;
            }
        }

        /// <summary>开新局时复位击掌进度。</summary>
        public void ResetRun()
        {
            highFiveCount = 0;
            offeredTier = -1;
            phase = Phase.Idle;
            phaseTimer = 0f;
            hintText = "";
        }

        // 供 GameFlow.OnGUI 读取的临时提示文本
        public static string HudHint => Instance != null ? Instance.hintText : "";
        public static float HintTime => Instance != null
            ? Mathf.Max(Instance.phaseTimer, Instance.genericTimer) : 0f;
    }
}
