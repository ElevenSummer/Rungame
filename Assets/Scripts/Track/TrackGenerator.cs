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

        private readonly List<TrackSegment> segments = new List<TrackSegment>();
        private PlayerController player;
        private System.Random rng;
        private float farthestZ;
        private int seedCounter;

        private void Start()
        {
            rng = new System.Random(20261201); // 固定种子：演示可复现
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
