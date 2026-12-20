using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace CoinRushVR
{
    /// <summary>
    /// 手柄输入抽象层：统一封装 PICO 左右手柄的摇杆、扳机、握把、挥手、射线与震动。
    /// 用 Unity 标准 XR API（UnityEngine.XR），不依赖 PICO 专有 SDK；
    /// 未接真机时用键盘/鼠标兜底，保证编辑器里也能演示全部玩法。
    /// 手柄分工（老师要求）：
    ///   上下运动（跳/滑）→ 仅【左手柄】摇杆 Y
    ///   左右运动（变道） → 仅【右手柄】摇杆 X
    ///   击掌/打卡/冲刺等互动 → 左右手柄都可以
    ///   扳机 → 鼠标左键；握把 → 左 Shift；挥手击掌 → F 键；射线 → 屏幕中心
    /// </summary>
    public class VRInput : MonoBehaviour
    {
        public static VRInput Instance { get; private set; }

        [Header("挥手击掌速度阈值 (m/s)")]
        public float highFiveSpeed = 1.6f;

        private InputDevice leftDevice;
        private InputDevice rightDevice;
        private bool leftTriggerPrev;
        private bool rightTriggerPrev;
        private float highFiveCooldown;

        // 本帧边沿（供其他脚本读取）
        public bool LeftTriggerDown { get; private set; }
        public bool RightTriggerDown { get; private set; }
        public bool GripHeld { get; private set; }
        public bool HighFiveSwipe { get; private set; }

        // 左手柄摇杆 Y（上/下运动：跳/滑）；右手柄摇杆 X（左/右运动：变道）
        // 均为 -1..1，摇杆回中时归零；键盘兜底见注释。
        public float LeftStickY { get; private set; }
        public float RightStickX { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (FindFirstObjectByType<VRInput>() != null) return;
            var go = new GameObject("VRInput");
            go.AddComponent<VRInput>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Update()
        {
            RefreshDevices();

            bool lt = false, rt = false, gripL = false, gripR = false, swipe = false;
            float leftSpeed = 0f, rightSpeed = 0f;
            float ly = 0f, rx = 0f;

            if (rightDevice.isValid)
            {
                bool t;
                if (rightDevice.TryGetFeatureValue(CommonUsages.triggerButton, out t)) rt = t;
                float g;
                if (rightDevice.TryGetFeatureValue(CommonUsages.grip, out g)) gripR = g > 0.5f;
                Vector3 v;
                if (rightDevice.TryGetFeatureValue(CommonUsages.deviceVelocity, out v)) rightSpeed = v.magnitude;
                Vector2 stick;
                if (rightDevice.TryGetFeatureValue(CommonUsages.primary2DAxis, out stick)) rx = stick.x;
            }
            if (leftDevice.isValid)
            {
                bool t;
                if (leftDevice.TryGetFeatureValue(CommonUsages.triggerButton, out t)) lt = t;
                float g;
                if (leftDevice.TryGetFeatureValue(CommonUsages.grip, out g)) gripL = g > 0.5f;
                Vector3 v;
                if (leftDevice.TryGetFeatureValue(CommonUsages.deviceVelocity, out v)) leftSpeed = v.magnitude;
                Vector2 stick;
                if (leftDevice.TryGetFeatureValue(CommonUsages.primary2DAxis, out stick)) ly = stick.y;
            }

            // 键盘兜底：扳机=鼠标左键，握把=左Shift，挥手=F（空格留给跳跃，不再当扳机）
            if (Input.GetMouseButton(0)) rt = true;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) gripR = true;
            if (Input.GetKeyDown(KeyCode.F)) swipe = true;
            // 键盘移动（W/S/A/D/方向键）由 InputManager 统一处理，这里不重复映射摇杆值。

            // 击掌：左右手柄任一快速挥动都可以（老师要求"互动左右手都可用"）
            if (Mathf.Max(leftSpeed, rightSpeed) >= highFiveSpeed) swipe = true;

            // 挥手冷却，避免一次挥动连续触发
            if (highFiveCooldown > 0f) highFiveCooldown -= Time.deltaTime;
            if (swipe && highFiveCooldown <= 0f)
            {
                HighFiveSwipe = true;
                highFiveCooldown = 1.0f;
            }
            else
            {
                HighFiveSwipe = false;
            }

            LeftTriggerDown = lt && !leftTriggerPrev;
            RightTriggerDown = rt && !rightTriggerPrev;
            leftTriggerPrev = lt;
            rightTriggerPrev = rt;
            // 握把冲刺：左右手柄任一握把都可以
            GripHeld = gripL || gripR;

            // 摇杆原始值（带死区，避免漂移）；左手柄 Y=上下，右手柄 X=左右
            LeftStickY = Mathf.Abs(ly) < 0.2f ? 0f : ly;
            RightStickX = Mathf.Abs(rx) < 0.2f ? 0f : rx;
        }

        private void RefreshDevices()
        {
            var lefts = new List<InputDevice>();
            var rights = new List<InputDevice>();
            InputDevices.GetDevicesWithCharacteristics(
                InputDeviceCharacteristics.Left | InputDeviceCharacteristics.Controller, lefts);
            InputDevices.GetDevicesWithCharacteristics(
                InputDeviceCharacteristics.Right | InputDeviceCharacteristics.Controller, rights);
            if (lefts.Count > 0) leftDevice = lefts[0];
            if (rights.Count > 0) rightDevice = rights[0];
        }

        /// <summary>右手射线起点；无手柄时用相机位置。</summary>
        public Vector3 RayOrigin()
        {
            Vector3 p;
            if (rightDevice.isValid && rightDevice.TryGetFeatureValue(CommonUsages.devicePosition, out p)) return p;
            Camera cam = Camera.main;
            return cam != null ? cam.transform.position : Vector3.zero;
        }

        /// <summary>右手射线方向；无手柄时用相机前向（屏幕中心）。</summary>
        public Vector3 RayDirection()
        {
            Quaternion r;
            if (rightDevice.isValid && rightDevice.TryGetFeatureValue(CommonUsages.deviceRotation, out r)) return r * Vector3.forward;
            Camera cam = Camera.main;
            return cam != null ? cam.transform.forward : Vector3.forward;
        }

        /// <summary>手柄震动；无手柄时静默。</summary>
        public void Vibrate(float amplitude = 0.5f, float duration = 0.12f)
        {
            if (rightDevice.isValid)
                rightDevice.SendHapticImpulse(0u, Mathf.Clamp01(amplitude), duration);
            if (leftDevice.isValid)
                leftDevice.SendHapticImpulse(0u, Mathf.Clamp01(amplitude), duration);
        }
    }
}
