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
        // 每个障碍槽对应的 18 种校园主题造型：Low/High/Move 各 6 种，按顺序排布
        private readonly List<GameObject[]> obstacleVariants = new List<GameObject[]>();

        // 材质缓存（共享，避免每段新建材质）
        private static Material matGround;
        private static Material matLaneLine;
        private static Material matCoin;
        private static Material matCoinGlow; // 特殊金币：放大发光的金色自发光材质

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
            matGround = NewMat(new Color(0.78f, 0.80f, 0.82f)); // 校园柏油路面（灰）
            matLaneLine = NewMat(new Color(0.98f, 0.94f, 0.70f)); // 校园跑道黄线
            matCoin = NewMat(new Color(1f, 0.82f, 0.18f));

            // 特殊金币材质：HDR 自发光金色，配合 URP Bloom 会有明显光晕
            matCoinGlow = NewMat(new Color(1f, 0.95f, 0.55f));
            matCoinGlow.EnableKeyword("_EMISSION");
            matCoinGlow.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.12f) * 2.4f);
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

                // 预建 18 种「浙大宁理校园」主题造型，全部默认隐藏（对象池复用，不新建）
                int variantCount = ObstacleVisuals.LowVariants + ObstacleVisuals.HighVariants + ObstacleVisuals.MoveVariants;
                GameObject[] variants = new GameObject[variantCount];

                // Low 0-5：矮栏，需跳跃
                variants[0] = ObstacleVisuals.MakeParcelStack(go.transform);
                variants[1] = ObstacleVisuals.MakeTrafficCones(go.transform);
                variants[2] = ObstacleVisuals.MakeBicycle(go.transform);
                variants[3] = ObstacleVisuals.MakeBookCart(go.transform);
                variants[4] = ObstacleVisuals.MakeLuggageStack(go.transform);
                variants[5] = ObstacleVisuals.MakePlanter(go.transform);

                // High 6-11：高栏，需滑铲
                variants[6] = ObstacleVisuals.MakeMottoBanner(go.transform);
                variants[7] = ObstacleVisuals.MakeLibraryArch(go.transform);
                variants[8] = ObstacleVisuals.MakeDryingRack(go.transform);
                variants[9] = ObstacleVisuals.MakeBadmintonNet(go.transform);
                variants[10] = ObstacleVisuals.MakeLibraryGate(go.transform);
                variants[11] = ObstacleVisuals.MakeDormBarrier(go.transform);

                // Move 12-17：需变道
                variants[12] = ObstacleVisuals.MakeStudentWalker(go.transform);
                variants[13] = ObstacleVisuals.MakeTeacherWalker(go.transform);
                variants[14] = ObstacleVisuals.MakeBikeRider(go.transform);
                variants[15] = ObstacleVisuals.MakeBookWorm(go.transform);
                variants[16] = ObstacleVisuals.MakeDormStaff(go.transform);
                variants[17] = ObstacleVisuals.MakeDeliveryTricycle(go.transform);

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

            // 每段随机挑一枚金币作为「大金币」：放大 + 发光 + 计 5 个，其余仍是普通金币（计 1 个）
            int specialCoinIndex = rng.Next(0, rows);

            for (int row = 0; row < rows; row++)
            {
                float z = rowSpacing * (row + 0.5f);
                int safeLane; // 该行保证无障碍的车道
                bool special = (coinIdx == specialCoinIndex); // 本行金币是否为特殊大金币

                // 第 0 行永远是纯金币热身行
                bool placeObstacle = row > 0 && rng.NextDouble() < (0.35 + difficulty * 0.55);
                if (!placeObstacle)
                {
                    safeLane = rng.Next(0, LaneCount);
                    PlaceCoinLine(coinIdx++, safeLane, z, special);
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
                PlaceCoinLine(coinIdx++, safeLane, z, special);
            }
        }

        private void PlaceCoinLine(int slot, int lane, float z, bool special)
        {
            if (slot >= coins.Count) return;
            Coin coin = coins[slot];
            GameObject go = coin.gameObject;
            go.SetActive(true);
            float x = (lane - 1) * laneWidth;
            go.transform.localPosition = new Vector3(x, 1.1f, z);
            coin.Configure(special, matCoin, matCoinGlow);
        }

        private void PlaceObstacle(int slot, int lane, float z, ref System.Random rng)
        {
            if (slot >= obstacles.Count) return;
            Obstacle obs = obstacles[slot];
            GameObject go = obs.gameObject;
            go.SetActive(true);

            float x = (lane - 1) * laneWidth;
            go.transform.localPosition = new Vector3(x, 0f, z);
            go.transform.localScale = Vector3.one; // 造型自带尺寸，槽根节点保持原尺度

            // 三选一：Low 校园物品(需跳) / High 校门设施(需滑) / Move 行走师生(需变道)
            // 行走师生随难度提升出现概率略增，但始终只占一条车道、保留无伤通路
            double roll = rng.NextDouble();
            double moveChance = 0.18 + 0.12 * (rng.NextDouble()); // 18%~30%
            ObstacleKind kind;
            int variantBase;
            int variantCount;
            if (roll < moveChance)
            {
                kind = ObstacleKind.Move;
                variantBase = ObstacleVisuals.LowVariants + ObstacleVisuals.HighVariants;
                variantCount = ObstacleVisuals.MoveVariants;
            }
            else if (roll < moveChance + 0.35)
            {
                kind = ObstacleKind.High;
                variantBase = ObstacleVisuals.LowVariants;
                variantCount = ObstacleVisuals.HighVariants;
            }
            else
            {
                kind = ObstacleKind.Low;
                variantBase = 0;
                variantCount = ObstacleVisuals.LowVariants;
            }

            obs.kind = kind;
            BoxCollider col = go.GetComponent<BoxCollider>();

            if (kind == ObstacleKind.Move)
            {
                // 行走师生：碰撞盒占满 y 0~2，跳/滑都躲不掉，只能变道
                col.size = new Vector3(laneWidth * 0.85f, 2f, 0.5f);
                col.center = new Vector3(0f, 1f, 0f);
                obs.wander = true;
                obs.baseLocalZ = z;
                obs.wanderSpeed = 0.9f + (float)rng.NextDouble() * 0.6f;
            }
            else
            {
                // 碰撞盒与判定口径严格分离于造型：Low 占 y 0~0.9，High 占 y 1.25~2.15
                col.size = new Vector3(laneWidth * 0.85f, 0.9f, 0.5f);
                col.center = kind == ObstacleKind.High ? new Vector3(0f, 1.7f, 0f) : new Vector3(0f, 0.45f, 0f);
                obs.wander = false;
            }

            // 从该类型的 6 种造型里随机显示一种，其余隐藏（对象池复用，不新建）
            GameObject[] variants = obstacleVariants[slot];
            int chosen = variantBase + rng.Next(0, variantCount);
            for (int v = 0; v < variants.Length; v++)
            {
                variants[v].SetActive(v == chosen);
            }
        }

        /// <summary>回收段：隐藏所有金币与障碍，并把金币复位成普通状态，等待下一次 Build 复用。</summary>
        public void Reset()
        {
            for (int i = 0; i < coins.Count; i++)
            {
                coins[i].gameObject.SetActive(false);
                coins[i].Configure(false, matCoin, matCoinGlow); // 复位成普通金币，避免残留发光/大尺寸
            }
            for (int i = 0; i < obstacles.Count; i++) obstacles[i].gameObject.SetActive(false);
        }
    }
}
