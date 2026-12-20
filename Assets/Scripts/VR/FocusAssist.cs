using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 射线预瞄：右手射线（无手柄时取屏幕中心）指向前方障碍时，提前给出"跳/滑/变道"提示。
    /// 只对玩家当前车道正前方一定距离内的障碍生效，避免误报。
    /// 提示走 GameFlow.NotifyReward → HUD 显示。
    /// </summary>
    public class FocusAssist : MonoBehaviour
    {
        [Header("预瞄距离（米）")]
        public float previewDistance = 14f;
        [Header("两次提示最小间隔（秒）")]
        public float hintInterval = 1.2f;

        private float cooldown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (FindFirstObjectByType<FocusAssist>() != null) return;
            new GameObject("FocusAssist").AddComponent<FocusAssist>();
        }

        private void Update()
        {
            GameFlow f = GameFlow.Instance;
            if (f == null || !f.IsRunning) return;
            if (cooldown > 0f) { cooldown -= Time.deltaTime; return; }

            PlayerController player = FindFirstObjectByType<PlayerController>();
            VRInput v = VRInput.Instance;
            if (player == null || v == null) return;

            // 只检查玩家当前车道正前方最近的障碍
            Vector3 origin = player.transform.position;
            Vector3 dir = Vector3.forward;
            Obstacle nearest = null;
            float best = previewDistance;
            Obstacle[] all = FindObjectsByType<Obstacle>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Obstacle o = all[i];
                if (!o.gameObject.activeInHierarchy) continue;
                float dz = o.transform.position.z - origin.z;
                if (dz <= 0f || dz > best) continue;
                if (Mathf.Abs(o.transform.position.x - origin.x) > 1.2f) continue; // 非本车道
                best = dz;
                nearest = o;
            }

            if (nearest == null) return;

            string hint;
            switch (nearest.kind)
            {
                case ObstacleKind.Low:  hint = "前方障碍：跳跃（左手柄上 / W）"; break;
                case ObstacleKind.High: hint = "前方障碍：滑铲（左手柄下 / S）"; break;
                default:                hint = "前方来人：变道（右手柄左右 / A、D）"; break;
            }
            f.NotifyReward(hint);
            cooldown = hintInterval;
        }
    }
}
