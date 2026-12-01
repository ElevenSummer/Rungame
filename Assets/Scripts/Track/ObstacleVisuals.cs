using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 「云端跑道」主题的障碍造型工厂。
    /// 每种造型由若干基础几何体组合，本地坐标已按障碍碰撞区布局：
    ///   Low（矮栏，需跳跃）：占 y 0~0.85，玩家跳起可越过；
    ///   High（高栏，需滑铲）：占 y 1.2~2.1，站立会撞、滑铲高度约 1m 可通过。
    /// 造型只负责视觉，碰撞统一由 Obstacle 槽上的 BoxCollider 处理。
    /// </summary>
    public static class ObstacleVisuals
    {
        public const int LowVariants = 3;
        public const int HighVariants = 3;

        private static Material matCloud;
        private static Material matCloudShade;
        private static Material matStone;
        private static Material matCrystal;
        private static Material matGold;
        private static Material matDark;

        private static void EnsureMaterials()
        {
            if (matCloud != null) return;
            matCloud = MakeMat(new Color(0.93f, 0.96f, 1f));       // 亮云白
            matCloudShade = MakeMat(new Color(0.70f, 0.79f, 0.93f)); // 云影蓝
            matStone = MakeMat(new Color(0.56f, 0.60f, 0.68f));    // 浮空石
            matCrystal = MakeMat(new Color(0.42f, 0.76f, 0.96f));  // 冰晶蓝
            matGold = MakeMat(new Color(1f, 0.82f, 0.35f));        // 暖金（呼应金币）
            matDark = MakeMat(new Color(0.34f, 0.40f, 0.52f));     // 深石边
        }

        private static Material MakeMat(Color c)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            return new Material(shader) { color = c };
        }

        private static GameObject Root(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject Part(PrimitiveType type, string name, Transform parent,
            Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Collider col = go.GetComponent<Collider>();
            if (col != null) col.enabled = false; // 视觉件不参与碰撞，立即禁用
            return go;
        }

        // ===== Low 造型（需跳跃） =====

        /// <summary>云团：几团白色云朵堆叠，蓬松低矮。</summary>
        public static GameObject MakeCloudPuff(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_CloudPuff", parent);
            Part(PrimitiveType.Sphere, "puff_l", root.transform, new Vector3(-0.42f, 0.34f, 0f), new Vector3(0.72f, 0.58f, 0.5f), matCloud);
            Part(PrimitiveType.Sphere, "puff_m", root.transform, new Vector3(0.05f, 0.46f, 0f), new Vector3(0.88f, 0.72f, 0.56f), matCloud);
            Part(PrimitiveType.Sphere, "puff_r", root.transform, new Vector3(0.5f, 0.3f, 0f), new Vector3(0.64f, 0.5f, 0.46f), matCloudShade);
            return root;
        }

        /// <summary>浮空石砖：一块带金边的悬浮石砖。</summary>
        public static GameObject MakeStoneBlock(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_StoneBlock", parent);
            Part(PrimitiveType.Cube, "brick", root.transform, new Vector3(0f, 0.42f, 0f), new Vector3(1.5f, 0.82f, 0.46f), matStone);
            Part(PrimitiveType.Cube, "gold_trim", root.transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.32f, 0.1f, 0.5f), matGold);
            return root;
        }

        /// <summary>水晶簇：三根高低不一的冰晶柱，带金尖。</summary>
        public static GameObject MakeCrystalCluster(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_CrystalCluster", parent);
            Part(PrimitiveType.Cylinder, "crystal_l", root.transform, new Vector3(-0.46f, 0.38f, 0f), new Vector3(0.26f, 0.38f, 0.26f), matCrystal);
            Part(PrimitiveType.Cylinder, "crystal_m", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.32f, 0.5f, 0.32f), matCrystal);
            Part(PrimitiveType.Cylinder, "crystal_r", root.transform, new Vector3(0.46f, 0.34f, 0f), new Vector3(0.23f, 0.34f, 0.23f), matGold);
            return root;
        }

        // ===== High 造型（需滑铲） =====

        /// <summary>云门：两侧云柱撑起一道拱梁，梁下可滑铲穿过。</summary>
        public static GameObject MakeCloudGate(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_CloudGate", parent);
            Part(PrimitiveType.Cube, "post_l", root.transform, new Vector3(-0.8f, 1f, 0f), new Vector3(0.18f, 2f, 0.42f), matCloudShade);
            Part(PrimitiveType.Cube, "post_r", root.transform, new Vector3(0.8f, 1f, 0f), new Vector3(0.18f, 2f, 0.42f), matCloudShade);
            Part(PrimitiveType.Cube, "beam", root.transform, new Vector3(0f, 1.68f, 0f), new Vector3(1.7f, 0.52f, 0.46f), matCloud);
            Part(PrimitiveType.Cube, "beam_trim", root.transform, new Vector3(0f, 1.94f, 0f), new Vector3(1.5f, 0.08f, 0.5f), matGold);
            return root;
        }

        /// <summary>浮空石板：悬在半空的石台，底部离地约 1.2m。</summary>
        public static GameObject MakeFloatingSlab(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_FloatingSlab", parent);
            Part(PrimitiveType.Cube, "slab", root.transform, new Vector3(0f, 1.62f, 0f), new Vector3(1.62f, 0.46f, 0.62f), matStone);
            Part(PrimitiveType.Cube, "slab_top", root.transform, new Vector3(0f, 1.88f, 0f), new Vector3(1.42f, 0.08f, 0.66f), matGold);
            return root;
        }

        /// <summary>云带：横向排开的几团云，悬空构成低矮的云梁。</summary>
        public static GameObject MakeCloudBand(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_CloudBand", parent);
            Part(PrimitiveType.Sphere, "band_l", root.transform, new Vector3(-0.52f, 1.62f, 0f), new Vector3(0.82f, 0.56f, 0.5f), matCloud);
            Part(PrimitiveType.Sphere, "band_m", root.transform, new Vector3(0.14f, 1.72f, 0f), new Vector3(0.94f, 0.62f, 0.56f), matCloud);
            Part(PrimitiveType.Sphere, "band_r", root.transform, new Vector3(0.7f, 1.56f, 0f), new Vector3(0.72f, 0.5f, 0.46f), matCloudShade);
            return root;
        }
    }
}
