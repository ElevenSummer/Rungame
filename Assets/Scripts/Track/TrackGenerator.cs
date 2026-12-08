using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 赛道生成器：维护固定数量的赛道段，用对象池循环复用。
    /// 玩家前进时，把身后的段搬到最前方重新布置，实现无限跑酷。
    /// 难度随累计距离线性提升，在中段之后封顶。
    /// </summary>
    public class TrackGenerator : MonoBehaviour
    {
        [Header("赛道尺寸（与 PlayerController 手感参数一致）")]
        public float segmentLength = 30f;
        public float laneWidth = 2f;

        [Header("生成与难度")]
        public int poolSize = 6;                 // 池中段数量（覆盖前方约 180m）
        public float recycleBehind = 30f;        // 落后玩家多少米后回收
        public float warmupDistance = 30f;       // 起跑热身距离，期间无障碍
        public float fullDifficultyDistance = 300f; // 达到最高难度的距离

        [Header("随机种子")]
        public bool randomSeedEachRun = true;    // 每次重开换一套障碍/金币布局
        public int fixedSeed = 20261201;         // 关闭随机时使用的固定种子

        private readonly List<TrackSegment> segments = new List<TrackSegment>();
        private PlayerController player;
        private System.Random rng;
        private float farthestZ;

        private void Start()
        {
            // 默认每局随机种子，保证每次重开障碍与金币位置都不同；
            // 需要答辩/录屏复现时把 randomSeedEachRun 关掉即可用 fixedSeed。
            int seed = randomSeedEachRun ? Guid.NewGuid().GetHashCode() : fixedSeed;
            rng = new System.Random(seed);
            Debug.Log("[TrackGenerator] 本局随机种子: " + seed);
            player = FindFirstObjectByType<PlayerController>();

            for (int i = 0; i < poolSize; i++)
            {
                CreateSegment();
            }
        }

        private void CreateSegment()
        {
            GameObject go = new GameObject("TrackSegment_" + segments.Count);
            go.transform.SetParent(transform, false);

            TrackSegment seg = go.AddComponent<TrackSegment>();
            seg.length = segmentLength;
            seg.laneWidth = laneWidth;
            seg.Init();

            float difficulty = DifficultyAt(farthestZ);
            seg.Build(farthestZ, difficulty, rng);
            segments.Add(seg);
            farthestZ += segmentLength;
        }

        /// <summary>开新局时把赛道段全部搬回起点并重新随机布置（配合玩家复位，不重载场景）。</summary>
        public void ResetForNewRun()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            int seed = randomSeedEachRun ? Guid.NewGuid().GetHashCode() : fixedSeed;
            rng = new System.Random(seed);
            farthestZ = 0f;
            for (int i = 0; i < segments.Count; i++)
            {
                float difficulty = DifficultyAt(farthestZ);
                segments[i].Build(farthestZ, difficulty, rng);
                farthestZ += segmentLength;
            }
            Debug.Log("[TrackGenerator] 新局随机种子: " + seed);
        }

        private void Update()
        {
            if (player == null) return;
            float playerZ = player.transform.position.z;

            // 把落到身后的段搬到最前方重新布置（对象池复用，不销毁重建）
            for (int i = 0; i < segments.Count; i++)
            {
                TrackSegment seg = segments[i];
                if (seg.transform.position.z + seg.length < playerZ - recycleBehind)
                {
                    float difficulty = DifficultyAt(farthestZ);
                    seg.Build(farthestZ, difficulty, rng);
                    farthestZ += segmentLength;
                }
            }
        }

        private float DifficultyAt(float z)
        {
            if (z <= warmupDistance) return 0f;
            return Mathf.Clamp01((z - warmupDistance) / (fullDifficultyDistance - warmupDistance));
        }

        /// <summary>供 HUD/答辩演示读取当前段数，验证对象池确实在复用。</summary>
        public int ActiveSegmentCount => segments.Count;
    }
}
