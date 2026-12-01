using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 一段赛道模板：地面 + 三条车道 + 若干金币/障碍。
    /// 由 TrackGenerator 通过对象池循环复用：Build() 布置内容，Reset() 回收。
    /// 灰盒阶段所有几何体由代码生成，不依赖任何 prefab。
    /// 核心约束：每一行障碍至少留一条无障碍车道（无伤通路）。
    /// </summary>
    public class TrackSegment : MonoBehaviour
    {
        public const int LaneCount = 3;
        private const int CoinSlots = 18;
        private const int ObstacleSlots = 12;

        public float length = 30f;
        public float laneWidth = 2f;

        private readonly List<Coin> coins = new List<Coin>();
        private readonly List<Obstacle> obstacles = new List<Obstacle>();
        // 每个障碍槽对应的 6 种主题造型（索引 0-2 为 Low，3-5 为 High）
        private readonly List<GameObject[]> obstacleVariants = new List<GameObject[]>();

        // 材质缓存（共享，避免每段新建材质）
        private static Material matGround;
        private static Material matLaneLine;
        private static Material matCoin;

        /// <summary>创建段内的固定几何体与槽位，只在段首次创建时调用一次。</summary>
        public void Init()
        {
            EnsureMaterials();
            BuildGround();
            BuildLaneLines();
            BuildSlots();
        }

        private static void EnsureMaterials()
        {
            if (matGround != null) return;
            matGround = NewMat(new Color(0.62f, 0.74f, 0.88f)); // 云端浅蓝地面
            matLaneLine = NewMat(new Color(1f, 0.97f, 0.86f));  // 暖白车道线
            matCoin = NewMat(new Color(1f, 0.82f, 0.18f));
        }

        private static Material NewMat(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material m = new Material(shader) { color = color };
            return m;
        }

        private void BuildGround()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(transform, false);
            float width = laneWidth * LaneCount + 1f;
            ground.transform.localScale = new Vector3(width, 0.2f, length);
            ground.transform.localPosition = new Vector3(0f, -0.1f, length * 0.5f);
            ground.GetComponent<Renderer>().sharedMaterial = matGround;
        }

        private void BuildLaneLines()
        {
            for (int i = 1; i < LaneCount; i++)
            {
                GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                line.name = "LaneLine_" + i;
                line.transform.SetParent(transform, false);
                float x = (i - LaneCount * 0.5f) * laneWidth; // -1, +1
                line.transform.localScale = new Vector3(0.06f, 0.02f, length);
                line.transform.localPosition = new Vector3(x, 0.01f, length * 0.5f);
                line.GetComponent<Renderer>().sharedMaterial = matLaneLine;
                // 车道线不参与碰撞
                Collider col = line.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
        }

        private void BuildSlots()
        {
            for (int i = 0; i < CoinSlots; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "CoinSlot_" + i;
                go.transform.SetParent(transform, false);
                go.transform.localScale = new Vector3(0.45f, 0.06f, 0.45f);
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // 立起来，绕 Y 轴自转时可见
                go.GetComponent<Renderer>().sharedMaterial = matCoin;
                Collider col = go.GetComponent<Collider>();
                col.isTrigger = true;
                Coin coin = go.AddComponent<Coin>();
                coins.Add(coin);
                go.SetActive(false);
            }

            for (int i = 0; i < ObstacleSlots; i++)
            {
                // 槽根节点：只承载碰撞盒与判定脚本，不显示几何体
                GameObject go = new GameObject("ObstacleSlot_" + i);
                go.transform.SetParent(transform, false);
                BoxCollider col = go.AddComponent<BoxCollider>();
                col.isTrigger = true;
                Obstacle obs = go.AddComponent<Obstacle>();
                obstacles.Add(obs);

                // 预建 6 种「云端跑道」主题造型，全部默认隐藏
                GameObject[] variants = new GameObject[6];
                variants[0] = ObstacleVisuals.MakeCloudPuff(go.transform);
                variants[1] = ObstacleVisuals.MakeStoneBlock(go.transform);
                variants[2] = ObstacleVisuals.MakeCrystalCluster(go.transform);
                variants[3] = ObstacleVisuals.MakeCloudGate(go.transform);
                variants[4] = ObstacleVisuals.MakeFloatingSlab(go.transform);
                variants[5] = ObstacleVisuals.MakeCloudBand(go.transform);
                for (int v = 0; v < variants.Length; v++) variants[v].SetActive(false);
                obstacleVariants.Add(variants);

                go.SetActive(false);
            }
        }

        /// <summary>
        /// 在 startZ 处布置这一段的内容。
        /// difficulty ∈ [0,1]，随距离提升障碍密度；但无论难度多高都保留至少一条空车道。
        /// </summary>
        public void Build(float startZ, float difficulty, System.Random rng)
        {
            transform.position = new Vector3(0f, 0f, startZ);
            Reset();

            int rows = 6;
            float rowSpacing = length / rows; // 5m
            int coinIdx = 0;
            int obsIdx = 0;

            for (int row = 0; row < rows; row++)
            {
                float z = rowSpacing * (row + 0.5f);
                int safeLane; // 该行保证无障碍的车道

                // 第 0 行永远是纯金币热身行
                bool placeObstacle = row > 0 && rng.NextDouble() < (0.35 + difficulty * 0.55);
                if (!placeObstacle)
                {
                    safeLane = rng.Next(0, LaneCount);
                    PlaceCoinLine(coinIdx++, safeLane, z);
                    continue;
                }

                // 本行障碍占据的车道数：难度高时可能占 2 条，但绝不超过 2 条（留 1 条空）
                int blocked = difficulty > 0.55f && rng.NextDouble() < difficulty ? 2 : 1;
                int firstBlocked = rng.Next(0, LaneCount);
                int secondBlocked = (firstBlocked + 1 + rng.Next(0, LaneCount - 1)) % LaneCount;

                PlaceObstacle(obsIdx++, firstBlocked, z, ref rng);
                if (blocked == 2)
                {
                    PlaceObstacle(obsIdx++, secondBlocked, z, ref rng);
                }

                // 安全车道放金币作为引导
                safeLane = blocked == 1
                    ? (firstBlocked + 1 + rng.Next(0, LaneCount - 1)) % LaneCount
                    : 3 - firstBlocked - secondBlocked; // 三条车道之和为 3，剩下的即安全车道
                PlaceCoinLine(coinIdx++, safeLane, z);
            }
        }

        private void PlaceCoinLine(int slot, int lane, float z)
        {
            if (slot >= coins.Count) return;
            GameObject go = coins[slot].gameObject;
            go.SetActive(true);
            float x = (lane - 1) * laneWidth;
            go.transform.localPosition = new Vector3(x, 1.1f, z);
        }

        private void PlaceObstacle(int slot, int lane, float z, ref System.Random rng)
        {
            if (slot >= obstacles.Count) return;
            Obstacle obs = obstacles[slot];
            GameObject go = obs.gameObject;
            go.SetActive(true);

            bool high = rng.NextDouble() < 0.5;
            obs.kind = high ? ObstacleKind.High : ObstacleKind.Low;
            float x = (lane - 1) * laneWidth;
            go.transform.localPosition = new Vector3(x, 0f, z);
            go.transform.localScale = Vector3.one; // 造型自带尺寸，槽根节点保持原尺度

            // 碰撞盒与判定口径严格分离于造型：Low 占 y 0~0.9，High 占 y 1.25~2.15
            BoxCollider col = go.GetComponent<BoxCollider>();
            col.size = new Vector3(laneWidth * 0.85f, 0.9f, 0.5f);
            col.center = high ? new Vector3(0f, 1.7f, 0f) : new Vector3(0f, 0.45f, 0f);

            // 从该类型的 3 种造型里随机显示一种，其余隐藏（对象池复用，不新建）
            GameObject[] variants = obstacleVariants[slot];
            int variantBase = high ? 3 : 0;
            int chosen = variantBase + rng.Next(0, ObstacleVisuals.LowVariants);
            for (int v = 0; v < variants.Length; v++)
            {
                variants[v].SetActive(v == chosen);
            }
        }

        /// <summary>回收段：隐藏所有金币与障碍，等待下一次 Build 复用。</summary>
        public void Reset()
        {
            for (int i = 0; i < coins.Count; i++) coins[i].gameObject.SetActive(false);
            for (int i = 0; i < obstacles.Count; i++) obstacles[i].gameObject.SetActive(false);
        }
    }
}
