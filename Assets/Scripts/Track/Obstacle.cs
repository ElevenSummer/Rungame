using UnityEngine;

namespace CoinRushVR
{
    public enum ObstacleKind
    {
        Low,  // 矮栏：校园物品（快递箱/路障锥/自行车），需要跳跃越过
        High, // 高栏：校门横幅/门洞/晾晒杆，需要滑铲穿过
        Move  // 行走师生：背书包学生/老师/骑车同学，只能变道躲避，跳/滑无效
    }

    /// <summary>
    /// 障碍：赛道上唯一的危险物，随「燕子快跑」浙大宁理校园主题分为三类（共 18 种造型）。
    /// 进入触发区时按类型检查玩家：
    ///   Low  - 必须处于 Jump 状态；
    ///   High - 必须处于 Slide 状态；
    ///   Move - 跳/滑都无效，必须提前变道到别的车道（碰撞盒只占一条车道）。
    /// Move 类型会在自己车道内沿 z 轴迎面小幅走动，制造"行人走动"的观感，
    /// 但始终只占一条车道，保证任意时刻至少两条车道可通行。
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Obstacle : MonoBehaviour
    {
        public ObstacleKind kind = ObstacleKind.Low;

        [Header("行走师生（Move）参数")]
        public bool wander = false;        // 是否迎面走动
        public float wanderRange = 2f;     // 绕基准 z 的往返幅度（米）
        public float wanderSpeed = 1.2f;   // 往返角速度
        public float baseLocalZ;           // 由 TrackSegment 布置时写入

        private void Update()
        {
            if (kind != ObstacleKind.Move || !wander) return;
            Vector3 p = transform.localPosition;
            p.z = baseLocalZ + Mathf.Sin(Time.time * wanderSpeed) * wanderRange;
            transform.localPosition = p;
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null || player.State == PlayerState.Hit) return;

            bool safe;
            switch (kind)
            {
                case ObstacleKind.Low:  safe = player.State == PlayerState.Jump;  break;
                case ObstacleKind.High: safe = player.State == PlayerState.Slide; break;
                default:                safe = false; // 行走师生只能靠变道躲避
                    break; // CS8070：switch 末尾标签必须有显式跳出
            }

            if (!safe) GameFlow.Instance?.HitObstacle();
            else enteredSafely = true; // 记录：玩家以正确姿态进入（可判定完美闪避）
        }

        private bool enteredSafely;

        private void OnTriggerExit(Collider other)
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) return;
            // 安全穿过障碍且本局仍在进行 → 完美闪避（擦身而过的爽感）
            if (enteredSafely && player.State != PlayerState.Hit &&
                GameFlow.Instance != null && GameFlow.Instance.IsRunning)
            {
                GameFlow.Instance.PerfectDodge();
            }
            enteredSafely = false;
        }
    }
}
