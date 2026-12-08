using UnityEngine;

namespace CoinRushVR
{
    public enum PlayerState { Run, Jump, Slide, Hit }

    /// <summary>
    /// 第三人称自动跑酷角色控制：自动前进 + 三车道缓动变道 + 跳跃 + 滑铲。
    /// 灰盒原型阶段用 CharacterController 运动学移动；障碍碰撞与 GameFlow 结束本局在下一步接入。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("移动参数（真机验手感后锁定，锁定前不要按参数改场景尺寸）")]
        public float forwardSpeed = 8f;      // 自动前进速度 m/s
        public float laneWidth = 2f;         // 车道间距 m
        public float laneChangeTime = 0.15f; // 变道缓动时间 s
        public float jumpHeight = 1.6f;      // 跳跃高度 m
        public float gravity = 20f;          // 重力加速度
        public float slideDuration = 0.8f;   // 滑铲时长 s

        private CharacterController controller;
        private InputManager input;
        private PlayerState state = PlayerState.Run;
        private int laneIndex = 1;           // 0 左 / 1 中 / 2 右
        private float verticalVelocity;
        private float slideTimer;
        private float xVelocity;
        private float standHeight;
        private float standCenterY;

        public PlayerState State => state;
        public int LaneIndex => laneIndex;
        public float DistanceMeters => Mathf.Max(0f, transform.position.z);

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            standHeight = controller.height;
            standCenterY = controller.center.y;
        }

        private void OnEnable()
        {
            input = FindFirstObjectByType<InputManager>();
            if (input == null)
            {
                input = new GameObject("InputManager").AddComponent<InputManager>();
            }
            input.OnMoveLane += HandleMoveLane;
            input.OnJump += HandleJump;
            input.OnSlide += HandleSlide;
        }

        private void OnDisable()
        {
            if (input != null)
            {
                input.OnMoveLane -= HandleMoveLane;
                input.OnJump -= HandleJump;
                input.OnSlide -= HandleSlide;
            }
        }

        private void Update()
        {
            // 登录成功前角色不前进（GameFlow 在登录回调里才 BeginRun）
            if (GameFlow.Instance == null || !GameFlow.Instance.IsRunning) return;
            if (state == PlayerState.Hit) return;

            if (state == PlayerState.Slide)
            {
                slideTimer -= Time.deltaTime;
                if (slideTimer <= 0f) EndSlide();
            }

            float targetX = (laneIndex - 1) * laneWidth;
            float newX = Mathf.SmoothDamp(transform.position.x, targetX, ref xVelocity, laneChangeTime);

            if (state == PlayerState.Jump)
            {
                verticalVelocity -= gravity * Time.deltaTime;
            }
            else if (controller.isGrounded)
            {
                verticalVelocity = -1f;
            }

            Vector3 motion = new Vector3(
                newX - transform.position.x,
                verticalVelocity * Time.deltaTime,
                forwardSpeed * Time.deltaTime);
            controller.Move(motion);

            if (state == PlayerState.Jump && controller.isGrounded && verticalVelocity < 0f)
            {
                state = PlayerState.Run;
            }
        }

        private void HandleMoveLane(int dir)
        {
            if (GameFlow.Instance == null || !GameFlow.Instance.IsRunning) return;
            if (state == PlayerState.Hit) return;
            laneIndex = Mathf.Clamp(laneIndex + dir, 0, 2);
        }

        private void HandleJump()
        {
            if (GameFlow.Instance == null || !GameFlow.Instance.IsRunning) return;
            if (state == PlayerState.Hit) return;
            if (state == PlayerState.Slide) EndSlide();
            if (controller.isGrounded)
            {
                state = PlayerState.Jump;
                verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
            }
        }

        private void HandleSlide()
        {
            if (GameFlow.Instance == null || !GameFlow.Instance.IsRunning) return;
            if (state == PlayerState.Hit || state == PlayerState.Jump) return;
            if (!controller.isGrounded) return;
            state = PlayerState.Slide;
            slideTimer = slideDuration;
            controller.height = standHeight * 0.5f;
            controller.center = new Vector3(0f, standCenterY - standHeight * 0.25f, 0f);
        }

        private void EndSlide()
        {
            controller.height = standHeight;
            controller.center = new Vector3(0f, standCenterY, 0f);
            if (state == PlayerState.Slide) state = PlayerState.Run;
        }

        /// <summary>由 GameFlow 在障碍碰撞时调用，结束本局。</summary>
        public void Hit()
        {
            if (state != PlayerState.Hit) state = PlayerState.Hit;
        }

        /// <summary>开新局时复位角色：位置、车道、状态、碰撞体高度全部还原。</summary>
        public void ResetForNewRun()
        {
            controller.enabled = false;
            transform.position = new Vector3(0f, transform.position.y, 0f);
            controller.enabled = true;
            laneIndex = 1;
            state = PlayerState.Run;
            verticalVelocity = 0f;
            slideTimer = 0f;
            xVelocity = 0f;
            EndSlide(); // 若上一局停在滑铲，恢复站立碰撞体
        }
    }
}
