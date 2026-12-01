using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 固定第三人称跟随相机。
    /// x 固定在赛道中心：变道时角色在画面内左右移动，相机不跟随横移，降低晕动；
    /// y 固定高度：跳跃时画面不随角色上下晃动（舒适模式基础）。
    /// </summary>
    public class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public float height = 3.5f;         // 相机高度
        public float backDistance = 6f;     // 相机在角色后方距离
        public float followDamping = 0.15f; // 前后跟随阻尼

        private float zVelocity;

        private void Awake()
        {
            if (target == null)
            {
                var player = FindFirstObjectByType<PlayerController>();
                if (player != null) target = player.transform;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float desiredZ = target.position.z - backDistance;
            float newZ = Mathf.SmoothDamp(transform.position.z, desiredZ, ref zVelocity, followDamping);
            transform.position = new Vector3(0f, height, newZ);
            transform.LookAt(new Vector3(0f, 1.2f, target.position.z + 6f));
        }
    }
}
