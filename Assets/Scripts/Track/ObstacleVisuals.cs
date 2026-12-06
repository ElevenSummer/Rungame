using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 「燕子快跑 · 浙大宁波理工学院」校园主题障碍造型工厂。
    /// 9 种造型分三类，本地坐标按障碍碰撞区布局：
    ///   Low（矮栏，需跳跃）：占 y 0~0.9，跳起可越过 —— 快递箱堆 / 路障锥 / 自行车
    ///   High（高栏，需滑铲）：占 y 1.25~2.15，站立会撞、滑铲可过 —— 校训横幅 / 图书馆门洞 / 晾晒杆
    ///   Move（行走师生，需变道）：占 y 0~2 —— 背书学生 / 老师 / 骑车同学
    /// 造型只负责视觉，碰撞统一由 Obstacle 槽上的 BoxCollider 处理。
    /// </summary>
    public static class ObstacleVisuals
    {
        public const int LowVariants = 3;
        public const int HighVariants = 3;
        public const int MoveVariants = 3;

        private static Material matBox;        // 快递纸箱棕
        private static Material matTape;       // 封箱胶带米白
        private static Material matCone;       // 路障橙
        private static Material matMetal;      // 金属灰
        private static Material matNingboBlue; // 宁理蓝（校色）
        private static Material matWall;       // 建筑白墙
        private static Material matGold;       // 校徽金
        private static Material matCloth;      // 衣服蓝
        private static Material matSkin;       // 肤色
        private static Material matPants;      // 裤深蓝
        private static Material matBook;       // 书本白

        private static void EnsureMaterials()
        {
            if (matBox != null) return;
            matBox = MakeMat(new Color(0.72f, 0.52f, 0.32f));
            matTape = MakeMat(new Color(0.93f, 0.88f, 0.72f));
            matCone = MakeMat(new Color(0.95f, 0.42f, 0.16f));
            matMetal = MakeMat(new Color(0.55f, 0.58f, 0.62f));
            matNingboBlue = MakeMat(new Color(0.12f, 0.36f, 0.68f));
            matWall = MakeMat(new Color(0.92f, 0.92f, 0.88f));
            matGold = MakeMat(new Color(0.98f, 0.80f, 0.24f));
            matCloth = MakeMat(new Color(0.28f, 0.50f, 0.80f));
            matSkin = MakeMat(new Color(0.95f, 0.78f, 0.62f));
            matPants = MakeMat(new Color(0.20f, 0.26f, 0.40f));
            matBook = MakeMat(new Color(0.96f, 0.96f, 0.92f));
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

        // ===== Low 造型（校园物品，需跳跃） =====

        /// <summary>快递箱堆：菜鸟驿站常见的纸箱堆叠。</summary>
        public static GameObject MakeParcelStack(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_ParcelStack", parent);
            Part(PrimitiveType.Cube, "box_l", root.transform, new Vector3(-0.34f, 0.24f, 0f), new Vector3(0.64f, 0.48f, 0.46f), matBox);
            Part(PrimitiveType.Cube, "box_r", root.transform, new Vector3(0.30f, 0.32f, 0f), new Vector3(0.60f, 0.64f, 0.44f), matBox);
            Part(PrimitiveType.Cube, "tape_l", root.transform, new Vector3(-0.34f, 0.49f, 0f), new Vector3(0.12f, 0.03f, 0.47f), matTape);
            Part(PrimitiveType.Cube, "tape_r", root.transform, new Vector3(0.30f, 0.65f, 0f), new Vector3(0.12f, 0.03f, 0.45f), matTape);
            return root;
        }

        /// <summary>路障锥：校内施工/活动常见的一对反光锥。</summary>
        public static GameObject MakeTrafficCones(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_TrafficCones", parent);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.42f : 0.42f;
                Part(PrimitiveType.Cube, "base_" + i, root.transform, new Vector3(x, 0.05f, 0f), new Vector3(0.44f, 0.1f, 0.44f), matMetal);
                Part(PrimitiveType.Cylinder, "cone_" + i, root.transform, new Vector3(x, 0.38f, 0f), new Vector3(0.26f, 0.58f, 0.26f), matCone);
                Part(PrimitiveType.Cylinder, "stripe_" + i, root.transform, new Vector3(x, 0.40f, 0f), new Vector3(0.19f, 0.06f, 0.19f), matTape);
            }
            return root;
        }

        /// <summary>自行车：玉泉路旁常见的单车，抽象成车轮+车架。</summary>
        public static GameObject MakeBicycle(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_Bicycle", parent);
            GameObject w1 = Part(PrimitiveType.Cylinder, "wheel_f", root.transform, new Vector3(-0.46f, 0.38f, 0f), new Vector3(0.70f, 0.05f, 0.70f), matMetal);
            w1.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            GameObject w2 = Part(PrimitiveType.Cylinder, "wheel_b", root.transform, new Vector3(0.46f, 0.38f, 0f), new Vector3(0.70f, 0.05f, 0.70f), matMetal);
            w2.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Part(PrimitiveType.Cube, "frame", root.transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.92f, 0.08f, 0.10f), matNingboBlue);
            Part(PrimitiveType.Cube, "bar", root.transform, new Vector3(-0.34f, 0.72f, 0f), new Vector3(0.12f, 0.52f, 0.10f), matMetal);
            return root;
        }

        // ===== High 造型（校门/设施，需滑铲） =====

        /// <summary>校训横幅：两根宁理蓝立柱撑起"明德弘毅 开物启新"横幅。</summary>
        public static GameObject MakeMottoBanner(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_MottoBanner", parent);
            Part(PrimitiveType.Cube, "post_l", root.transform, new Vector3(-0.82f, 1.0f, 0f), new Vector3(0.16f, 2f, 0.40f), matNingboBlue);
            Part(PrimitiveType.Cube, "post_r", root.transform, new Vector3(0.82f, 1.0f, 0f), new Vector3(0.16f, 2f, 0.40f), matNingboBlue);
            Part(PrimitiveType.Cube, "banner", root.transform, new Vector3(0f, 1.68f, 0f), new Vector3(1.62f, 0.48f, 0.14f), matGold);
            Part(PrimitiveType.Cube, "banner_edge", root.transform, new Vector3(0f, 1.68f, -0.08f), new Vector3(1.40f, 0.30f, 0.04f), matWall);
            return root;
        }

        /// <summary>图书馆门洞：图书信息中心的石质门洞横梁。</summary>
        public static GameObject MakeLibraryArch(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_LibraryArch", parent);
            Part(PrimitiveType.Cube, "pillar_l", root.transform, new Vector3(-0.84f, 1.0f, 0f), new Vector3(0.28f, 2f, 0.5f), matWall);
            Part(PrimitiveType.Cube, "pillar_r", root.transform, new Vector3(0.84f, 1.0f, 0f), new Vector3(0.28f, 2f, 0.5f), matWall);
            Part(PrimitiveType.Cube, "lintel", root.transform, new Vector3(0f, 1.76f, 0f), new Vector3(1.96f, 0.46f, 0.56f), matWall);
            Part(PrimitiveType.Cube, "lintel_trim", root.transform, new Vector3(0f, 1.99f, 0f), new Vector3(2.0f, 0.08f, 0.6f), matGold);
            return root;
        }

        /// <summary>晾晒杆：宿舍区常见的晾衣杆，横杆下可滑铲穿过。</summary>
        public static GameObject MakeDryingRack(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_DryingRack", parent);
            Part(PrimitiveType.Cylinder, "pole_l", root.transform, new Vector3(-0.86f, 1.0f, 0f), new Vector3(0.08f, 1.0f, 0.08f), matMetal);
            Part(PrimitiveType.Cylinder, "pole_r", root.transform, new Vector3(0.86f, 1.0f, 0f), new Vector3(0.08f, 1.0f, 0.08f), matMetal);
            Part(PrimitiveType.Cylinder, "bar", root.transform, new Vector3(0f, 1.72f, 0f), new Vector3(0.07f, 0.9f, 0.07f), matMetal);
            Part(PrimitiveType.Cube, "cloth_1", root.transform, new Vector3(-0.42f, 1.40f, 0f), new Vector3(0.34f, 0.5f, 0.06f), matCloth);
            Part(PrimitiveType.Cube, "cloth_2", root.transform, new Vector3(0.38f, 1.36f, 0f), new Vector3(0.30f, 0.56f, 0.06f), matBook);
            return root;
        }

        // ===== Move 造型（行走师生，需变道躲避） =====

        /// <summary>背书包的宁理学子。</summary>
        public static GameObject MakeStudentWalker(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_StudentWalker", parent);
            Part(PrimitiveType.Sphere, "head", root.transform, new Vector3(0f, 1.68f, 0f), new Vector3(0.36f, 0.40f, 0.36f), matSkin);
            Part(PrimitiveType.Cube, "body", root.transform, new Vector3(0f, 1.10f, 0f), new Vector3(0.56f, 0.72f, 0.34f), matCloth);
            Part(PrimitiveType.Cube, "bag", root.transform, new Vector3(0f, 1.14f, -0.28f), new Vector3(0.44f, 0.52f, 0.24f), matNingboBlue);
            Part(PrimitiveType.Cube, "leg_l", root.transform, new Vector3(-0.15f, 0.42f, 0f), new Vector3(0.20f, 0.84f, 0.24f), matPants);
            Part(PrimitiveType.Cube, "leg_r", root.transform, new Vector3(0.15f, 0.42f, 0f), new Vector3(0.20f, 0.84f, 0.24f), matPants);
            return root;
        }

        /// <summary>手持课本的老师。</summary>
        public static GameObject MakeTeacherWalker(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_TeacherWalker", parent);
            Part(PrimitiveType.Sphere, "head", root.transform, new Vector3(0f, 1.70f, 0f), new Vector3(0.36f, 0.40f, 0.36f), matSkin);
            Part(PrimitiveType.Cube, "body", root.transform, new Vector3(0f, 1.10f, 0f), new Vector3(0.58f, 0.74f, 0.34f), matWall);
            Part(PrimitiveType.Cube, "scarf", root.transform, new Vector3(0f, 1.44f, 0.18f), new Vector3(0.30f, 0.10f, 0.06f), matNingboBlue);
            Part(PrimitiveType.Cube, "book", root.transform, new Vector3(0.36f, 1.12f, 0.12f), new Vector3(0.30f, 0.38f, 0.08f), matBook);
            Part(PrimitiveType.Cube, "leg_l", root.transform, new Vector3(-0.15f, 0.42f, 0f), new Vector3(0.20f, 0.84f, 0.24f), matPants);
            Part(PrimitiveType.Cube, "leg_r", root.transform, new Vector3(0.15f, 0.42f, 0f), new Vector3(0.20f, 0.84f, 0.24f), matPants);
            return root;
        }

        /// <summary>骑车同学：踩着单车穿过校园路。</summary>
        public static GameObject MakeBikeRider(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_BikeRider", parent);
            GameObject w1 = Part(PrimitiveType.Cylinder, "wheel_f", root.transform, new Vector3(-0.44f, 0.34f, 0f), new Vector3(0.66f, 0.05f, 0.66f), matMetal);
            w1.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            GameObject w2 = Part(PrimitiveType.Cylinder, "wheel_b", root.transform, new Vector3(0.44f, 0.34f, 0f), new Vector3(0.66f, 0.05f, 0.66f), matMetal);
            w2.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Part(PrimitiveType.Cube, "frame", root.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.88f, 0.07f, 0.10f), matNingboBlue);
            Part(PrimitiveType.Sphere, "head", root.transform, new Vector3(-0.10f, 1.18f, 0f), new Vector3(0.32f, 0.34f, 0.32f), matSkin);
            Part(PrimitiveType.Cube, "body", root.transform, new Vector3(0f, 0.84f, 0f), new Vector3(0.40f, 0.60f, 0.30f), matCloth);
            return root;
        }
    }
}
