using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 「燕子快跑 · 浙大宁波理工学院」校园主题障碍造型工厂。
    /// 18 种造型分三类，本地坐标按障碍碰撞区布局：
    ///   Low（矮栏，需跳跃）：占 y 0~0.9 —— 快递箱堆 / 路障锥 / 自行车 / 图书馆书车 / 宿舍行李箱 / 校园花坛
    ///   High（高栏，需滑铲）：占 y 1.25~2.15 —— 校训横幅 / 图书馆门洞 / 晾晒杆 / 羽毛球网 / 图书馆闸机 / 宿舍道闸
    ///   Move（需变道）：占 y 0~2 —— 背书学生 / 老师 / 骑车同学 / 抱书同学 / 宿管阿姨 / 快递三轮车
    /// 造型只负责视觉，碰撞统一由 Obstacle 槽上的 BoxCollider 处理。
    /// </summary>
    public static class ObstacleVisuals
    {
        public const int LowVariants = 6;
        public const int HighVariants = 6;
        public const int MoveVariants = 6;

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
        private static Material matNet;        // 羽毛球网/网格白
        private static Material matGreen;      // 植物绿
        private static Material matWood;       // 木/纸箱棕
        private static Material matLeather;    // 行李箱皮革
        private static Material matCart;       // 金属推车
        private static Material matRed;        // 道闸红
        private static Material matYellow;     // 道闸黄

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
            matNet = MakeMat(new Color(0.92f, 0.94f, 0.92f));
            matGreen = MakeMat(new Color(0.26f, 0.50f, 0.30f));
            matWood = MakeMat(new Color(0.55f, 0.36f, 0.22f));
            matLeather = MakeMat(new Color(0.28f, 0.22f, 0.20f));
            matCart = MakeMat(new Color(0.80f, 0.82f, 0.84f));
            matRed = MakeMat(new Color(0.78f, 0.20f, 0.18f));
            matYellow = MakeMat(new Color(0.95f, 0.75f, 0.20f));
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

        /// <summary>图书馆书车：还书处的移动书车，需跳过。</summary>
        public static GameObject MakeBookCart(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_BookCart", parent);
            Part(PrimitiveType.Cube, "base", root.transform, new Vector3(0f, 0.42f, 0f), new Vector3(1.15f, 0.10f, 0.46f), matCart);
            Part(PrimitiveType.Cube, "shelf_low", root.transform, new Vector3(0f, 0.22f, 0f), new Vector3(1.10f, 0.06f, 0.42f), matMetal);
            Part(PrimitiveType.Cube, "shelf_high", root.transform, new Vector3(0f, 0.64f, 0f), new Vector3(1.10f, 0.06f, 0.42f), matMetal);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.36f + i * 0.24f;
                Part(PrimitiveType.Cube, "book" + i, root.transform, new Vector3(x, 0.78f, 0f),
                    new Vector3(0.16f, 0.26f, 0.32f), i % 2 == 0 ? matBook : matNingboBlue);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                GameObject wheel = Part(PrimitiveType.Cylinder, "wheel" + i, root.transform,
                    new Vector3(i * 0.42f, 0.10f, 0f), new Vector3(0.18f, 0.04f, 0.18f), matMetal);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            return root;
        }

        /// <summary>宿舍行李箱：开学季宿舍楼下的拉杆箱堆，需跳过。</summary>
        public static GameObject MakeLuggageStack(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_LuggageStack", parent);
            Part(PrimitiveType.Cube, "case_big", root.transform, new Vector3(-0.28f, 0.32f, 0f), new Vector3(0.62f, 0.64f, 0.42f), matLeather);
            Part(PrimitiveType.Cube, "case_small", root.transform, new Vector3(0.34f, 0.24f, 0f), new Vector3(0.48f, 0.48f, 0.38f), matNingboBlue);
            Part(PrimitiveType.Cube, "strap_big", root.transform, new Vector3(-0.28f, 0.32f, 0.22f), new Vector3(0.10f, 0.66f, 0.03f), matMetal);
            Part(PrimitiveType.Cube, "strap_small", root.transform, new Vector3(0.34f, 0.24f, 0.20f), new Vector3(0.08f, 0.50f, 0.03f), matMetal);
            Part(PrimitiveType.Cube, "handle", root.transform, new Vector3(-0.28f, 0.70f, 0f), new Vector3(0.30f, 0.08f, 0.08f), matMetal);
            return root;
        }

        /// <summary>校园花坛：宿舍/教学楼前的低矮花坛，需跳过。</summary>
        public static GameObject MakePlanter(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_Planter", parent);
            Part(PrimitiveType.Cube, "trough", root.transform, new Vector3(0f, 0.28f, 0f), new Vector3(1.30f, 0.56f, 0.44f), matBox);
            Part(PrimitiveType.Cube, "soil", root.transform, new Vector3(0f, 0.58f, 0f), new Vector3(1.18f, 0.06f, 0.36f), matWood);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.45f + i * 0.30f;
                Part(PrimitiveType.Sphere, "bush" + i, root.transform, new Vector3(x, 0.74f, 0f),
                    new Vector3(0.34f, 0.36f, 0.32f), matGreen);
                if (i % 2 == 0)
                    Part(PrimitiveType.Sphere, "flower" + i, root.transform, new Vector3(x, 0.92f, 0f),
                        new Vector3(0.12f, 0.12f, 0.12f), matRed);
            }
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

        /// <summary>羽毛球网：体育馆/操场边常见的球网，从网下滑铲穿过。</summary>
        public static GameObject MakeBadmintonNet(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_BadmintonNet", parent);
            Part(PrimitiveType.Cylinder, "post_l", root.transform, new Vector3(-0.88f, 0.85f, 0f), new Vector3(0.09f, 0.85f, 0.09f), matMetal);
            Part(PrimitiveType.Cylinder, "post_r", root.transform, new Vector3(0.88f, 0.85f, 0f), new Vector3(0.09f, 0.85f, 0.09f), matMetal);
            Part(PrimitiveType.Cube, "net", root.transform, new Vector3(0f, 1.52f, 0f), new Vector3(1.72f, 0.54f, 0.03f), matNet);
            Part(PrimitiveType.Cube, "tape", root.transform, new Vector3(0f, 1.82f, 0f), new Vector3(1.78f, 0.07f, 0.06f), matNingboBlue);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.68f + i * 0.34f;
                Part(PrimitiveType.Cube, "mesh" + i, root.transform, new Vector3(x, 1.52f, 0.02f),
                    new Vector3(0.02f, 0.54f, 0.01f), matCart);
            }
            return root;
        }

        /// <summary>图书馆闸机：图书信息中心入口的门禁横杆，需滑铲。</summary>
        public static GameObject MakeLibraryGate(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_LibraryGate", parent);
            Part(PrimitiveType.Cube, "pedestal_l", root.transform, new Vector3(-0.78f, 0.55f, 0f), new Vector3(0.34f, 1.1f, 0.46f), matWall);
            Part(PrimitiveType.Cube, "pedestal_r", root.transform, new Vector3(0.78f, 0.55f, 0f), new Vector3(0.34f, 1.1f, 0.46f), matWall);
            Part(PrimitiveType.Cube, "reader_l", root.transform, new Vector3(-0.78f, 1.05f, 0.24f), new Vector3(0.22f, 0.10f, 0.04f), matNingboBlue);
            Part(PrimitiveType.Cube, "reader_r", root.transform, new Vector3(0.78f, 1.05f, 0.24f), new Vector3(0.22f, 0.10f, 0.04f), matNingboBlue);
            Part(PrimitiveType.Cube, "bar", root.transform, new Vector3(0f, 1.62f, 0f), new Vector3(1.70f, 0.14f, 0.12f), matNingboBlue);
            Part(PrimitiveType.Cube, "bar_stripe", root.transform, new Vector3(0f, 1.62f, 0.07f), new Vector3(1.50f, 0.05f, 0.02f), matGold);
            return root;
        }

        /// <summary>宿舍道闸：宿舍区车辆入口的红黄栏杆，需滑铲穿过。</summary>
        public static GameObject MakeDormBarrier(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_DormBarrier", parent);
            Part(PrimitiveType.Cube, "booth", root.transform, new Vector3(-0.92f, 0.75f, 0f), new Vector3(0.48f, 1.5f, 0.46f), matWall);
            Part(PrimitiveType.Cube, "booth_window", root.transform, new Vector3(-0.92f, 1.0f, 0.24f), new Vector3(0.30f, 0.34f, 0.03f), matCart);
            Part(PrimitiveType.Cylinder, "hinge", root.transform, new Vector3(0.82f, 0.9f, 0f), new Vector3(0.20f, 0.9f, 0.20f), matMetal);
            for (int i = 0; i < 4; i++)
            {
                Part(PrimitiveType.Cube, "arm" + i, root.transform, new Vector3(-0.50f + i * 0.40f, 1.72f, 0f),
                    new Vector3(0.38f, 0.13f, 0.10f), i % 2 == 0 ? matRed : matYellow);
            }
            Part(PrimitiveType.Cube, "base", root.transform, new Vector3(0.82f, 0.12f, 0f), new Vector3(0.42f, 0.24f, 0.42f), matMetal);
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

        /// <summary>抱书同学：图书馆门口常见，抱着一摞书走过。</summary>
        public static GameObject MakeBookWorm(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_BookWorm", parent);
            Part(PrimitiveType.Sphere, "head", root.transform, new Vector3(0f, 1.68f, 0f), new Vector3(0.34f, 0.38f, 0.34f), matSkin);
            Part(PrimitiveType.Cube, "body", root.transform, new Vector3(0f, 1.08f, 0f), new Vector3(0.54f, 0.70f, 0.34f), matCloth);
            for (int i = 0; i < 3; i++)
                Part(PrimitiveType.Cube, "stack" + i, root.transform, new Vector3(0f, 1.05f + i * 0.12f, 0.26f),
                    new Vector3(0.42f, 0.10f, 0.30f), i % 2 == 0 ? matBook : matNingboBlue);
            Part(PrimitiveType.Cube, "leg_l", root.transform, new Vector3(-0.14f, 0.40f, 0f), new Vector3(0.18f, 0.80f, 0.22f), matPants);
            Part(PrimitiveType.Cube, "leg_r", root.transform, new Vector3(0.14f, 0.40f, 0f), new Vector3(0.18f, 0.80f, 0.22f), matPants);
            return root;
        }

        /// <summary>宿管阿姨：宿舍楼下扫地/巡逻的工作人员，需变道躲避。</summary>
        public static GameObject MakeDormStaff(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_DormStaff", parent);
            Part(PrimitiveType.Sphere, "head", root.transform, new Vector3(0f, 1.64f, 0f), new Vector3(0.34f, 0.36f, 0.34f), matSkin);
            Part(PrimitiveType.Cube, "body", root.transform, new Vector3(0f, 1.06f, 0f), new Vector3(0.56f, 0.72f, 0.36f), matNingboBlue);
            Part(PrimitiveType.Cube, "apron", root.transform, new Vector3(0f, 0.92f, 0.20f), new Vector3(0.44f, 0.52f, 0.04f), matBook);
            Part(PrimitiveType.Cube, "leg_l", root.transform, new Vector3(-0.14f, 0.38f, 0f), new Vector3(0.18f, 0.76f, 0.22f), matPants);
            Part(PrimitiveType.Cube, "leg_r", root.transform, new Vector3(0.14f, 0.38f, 0f), new Vector3(0.18f, 0.76f, 0.22f), matPants);
            Part(PrimitiveType.Cylinder, "broom", root.transform, new Vector3(0.42f, 0.70f, 0f), new Vector3(0.05f, 0.70f, 0.05f), matWood);
            Part(PrimitiveType.Cube, "broom_head", root.transform, new Vector3(0.42f, 0.10f, 0f), new Vector3(0.30f, 0.14f, 0.12f), matYellow);
            return root;
        }

        /// <summary>快递三轮车：菜鸟驿站门口常见，需变道躲避。</summary>
        public static GameObject MakeDeliveryTricycle(Transform parent)
        {
            EnsureMaterials();
            GameObject root = Root("V_DeliveryTricycle", parent);
            GameObject w1 = Part(PrimitiveType.Cylinder, "wheel_front", root.transform, new Vector3(-0.52f, 0.30f, 0f), new Vector3(0.56f, 0.05f, 0.56f), matMetal);
            w1.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (int i = -1; i <= 1; i += 2)
            {
                GameObject w = Part(PrimitiveType.Cylinder, "wheel_rear" + i, root.transform,
                    new Vector3(0.40f, 0.28f, i * 0.20f), new Vector3(0.50f, 0.05f, 0.50f), matMetal);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            Part(PrimitiveType.Cube, "cargo", root.transform, new Vector3(0.32f, 0.68f, 0f), new Vector3(0.82f, 0.70f, 0.52f), matNingboBlue);
            Part(PrimitiveType.Cube, "cargo_lid", root.transform, new Vector3(0.32f, 1.06f, 0f), new Vector3(0.86f, 0.08f, 0.56f), matYellow);
            Part(PrimitiveType.Cube, "seat", root.transform, new Vector3(-0.10f, 0.70f, 0f), new Vector3(0.26f, 0.12f, 0.26f), matLeather);
            Part(PrimitiveType.Sphere, "head", root.transform, new Vector3(-0.18f, 1.24f, 0f), new Vector3(0.30f, 0.32f, 0.30f), matSkin);
            Part(PrimitiveType.Cube, "body", root.transform, new Vector3(-0.16f, 0.94f, 0f), new Vector3(0.34f, 0.48f, 0.28f), matCloth);
            return root;
        }
    }
}
