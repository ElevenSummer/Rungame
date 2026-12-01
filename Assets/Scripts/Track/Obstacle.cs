using UnityEngine;

namespace CoinRushVR
{
    public enum ObstacleKind
    {
        Low,  // 矮栏：需要跳跃越过
        High  // 高栏：需要滑铲穿过
    }

    /// <summary>
    /// 障碍：赛道上唯一的危险物。
    /// 进入触发区时检查玩家状态——矮栏要求 Jump，高栏要求 Slide，
    /// 状态不对则判定撞击，由 GameFlow 结束本局。
    /// 状态判定与几何高度一致：站立高 2m 会撞高栏，滑铲后约 1m 可通过。
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Obstacle : MonoBehaviour
    {
        public ObstacleKind kind = ObstacleKind.Low;

        private void OnTriggerEnter(Collider other)
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null || player.State == PlayerState.Hit) return;

            bool safe = kind == ObstacleKind.Low
                ? player.State == PlayerState.Jump
                : player.State == PlayerState.Slide;

            if (!safe)
            {
                GameFlow.Instance?.HitObstacle();
            }
        }
    }
}
