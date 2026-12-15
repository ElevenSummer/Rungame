using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 金币：场景里唯一的可拾取物。
    /// 普通金币计 1 个；特殊金币（放大、发光、呼吸脉动）计 5 个。
    /// 灰盒阶段用 Cylinder 表示，绕自身旋转；被玩家碰到时按 Value 通知 GameFlow 计数并隐藏，
    /// 所在赛道段被复用时会重新 Configure 成普通或特殊状态。成绩只按距离算，金币不参与成绩。
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Coin : MonoBehaviour
    {
        public float spinSpeed = 120f; // 度/秒

        /// <summary>拾取该金币计入的金币数：普通 1，特殊 5。</summary>
        public int Value { get; private set; } = 1;

        /// <summary>是否为放大发光的特殊金币。</summary>
        public bool IsSpecial { get; private set; }

        /// <summary>特殊金币相对普通金币的放大倍率。</summary>
        private const float SpecialScaleMultiplier = 1.8f;

        private Vector3 baseScale;
        private Renderer coinRenderer;
        private bool pulse;

        private void Awake()
        {
            coinRenderer = GetComponent<Renderer>();
            // TrackSegment 创建金币时已设好普通尺寸，这里记录下来作为复位基准
            baseScale = transform.localScale;
        }

        /// <summary>
        /// 配置金币状态，由 TrackSegment 在布置每一行时调用。
        /// special=true 时放大、套用发光材质并计入 5 个；false 时恢复普通外观与 1 个。
        /// </summary>
        public void Configure(bool special, Material normalMat, Material glowMat)
        {
            IsSpecial = special;
            Value = special ? 5 : 1;
            pulse = special;
            if (coinRenderer != null)
            {
                coinRenderer.sharedMaterial = special ? glowMat : normalMat;
            }
            transform.localScale = special ? baseScale * SpecialScaleMultiplier : baseScale;
        }

        private void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            if (pulse)
            {
                // 呼吸脉动让特殊金币更醒目、发光感更强
                float s = 1f + 0.08f * Mathf.Sin(Time.time * 4f);
                transform.localScale = baseScale * SpecialScaleMultiplier * s;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) return;

            GameFlow.Instance?.AddCoin(Value);
            CoinAudio.Play(IsSpecial); // 普通单音"叮"，特殊金币双音"叮叮"
            gameObject.SetActive(false);
        }
    }
}
