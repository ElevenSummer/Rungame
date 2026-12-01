using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 金币：场景里唯一的可拾取物。
    /// 灰盒阶段用 Cylinder 表示，绕自身旋转；被玩家碰到时通知 GameFlow 计数并隐藏，
    /// 所在赛道段被复用时会重新激活。成绩只按距离算，金币不参与成绩。
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Coin : MonoBehaviour
    {
        public float spinSpeed = 120f; // 度/秒

        private void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) return;

            GameFlow.Instance?.AddCoin();
            gameObject.SetActive(false);
        }
    }
}
