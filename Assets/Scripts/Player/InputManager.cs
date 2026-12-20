using System;
using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 输入抽象层：把"手柄/键盘"的原始输入转成 PlayerController 的事件。
    /// 老师要求的手柄分工（真机）：
    ///   上下运动（跳跃/滑铲）→ 仅【左手柄】摇杆 Y 轴
    ///   左右运动（变道）    → 仅【右手柄】摇杆 X 轴
    ///   击掌/打卡/冲刺等互动 → 左右手柄都可以（在 VRInput 里处理）
    /// 编辑器无手柄时用键盘兜底：W/↑/空格 跳，S/↓/Ctrl 滑，A/← 左移，D/→ 右移。
    /// 事件签名保持不变，PlayerController 无需改动。
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        public event Action<int> OnMoveLane;
        public event Action OnJump;
        public event Action OnSlide;
        public event Action OnPause;

        // 摇杆边沿锁存：摇杆推到底只触发一次，回中后才能再次触发
        private bool leftUpLatched;
        private bool leftDownLatched;
        private bool rightLeftLatched;
        private bool rightRightLatched;

        private VRInput vr;

        private void Start()
        {
            vr = VRInput.Instance;
        }

        private void Update()
        {
            if (vr == null) vr = VRInput.Instance;

            // ---- 上下运动：仅读左手柄摇杆 Y ----
            float ly = vr != null ? vr.LeftStickY : 0f;
            if (ly > 0.6f && !leftUpLatched)
            {
                OnJump?.Invoke();
                leftUpLatched = true;
            }
            else if (ly < 0.25f) leftUpLatched = false;

            if (ly < -0.6f && !leftDownLatched)
            {
                OnSlide?.Invoke();
                leftDownLatched = true;
            }
            else if (ly > -0.25f) leftDownLatched = false;

            // ---- 左右运动：仅读右手柄摇杆 X ----
            float rx = vr != null ? vr.RightStickX : 0f;
            if (rx < -0.6f && !rightLeftLatched)
            {
                OnMoveLane?.Invoke(-1);
                rightLeftLatched = true;
            }
            else if (rx > -0.25f) rightLeftLatched = false;

            if (rx > 0.6f && !rightRightLatched)
            {
                OnMoveLane?.Invoke(1);
                rightRightLatched = true;
            }
            else if (rx < 0.25f) rightRightLatched = false;

            // ---- 键盘兜底（编辑器演示用；语义与手柄分工一致：W/S=上下，A/D=左右）----
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) OnMoveLane?.Invoke(-1);
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) OnMoveLane?.Invoke(1);
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow)) OnJump?.Invoke();
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.DownArrow)) OnSlide?.Invoke();
            if (Input.GetKeyDown(KeyCode.Escape)) OnPause?.Invoke();
        }
    }
}
