using System.Collections.Generic;
using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 浙大宁理校园背景：沿赛道两侧铺设人行道、路缘、绿化带与行道树，
    /// 并循环摆放真实校园地标（图书信息中心、可珍讲堂、石麟大楼、风雨操场、食堂、
    /// 教学楼 SN 区、求是之门、启新之钟）。全部为程序化几何体，纯装饰、不参与碰撞。
    /// 自动挂载：检测到场景中有 PlayerController 时创建，旧场景 Play 也能看到校园。
    /// </summary>
    public class CampusScenery : MonoBehaviour
    {
        private const int LandmarkKinds = 8;
        private const int SlotSpacing = 24;
        private const int PoolSize = 12;

        // 赛道半宽约 3.5m；人行道、树木、建筑依次向外排布
        private const float CurbX = 3.7f;
        private const float SidewalkX = 5.2f;
        private const float TreeX = 8.2f;
        private const float LampX = 6.8f;
        private const float BenchX = 7.3f;
        private const float BuildingX = 13f;
        private const float GrassX = 16f;

        private class SidePair
        {
            public Transform left;
            public Transform right;
        }

        private readonly List<SidePair> slots = new List<SidePair>();
        private readonly List<Transform> followTargets = new List<Transform>();
        private PlayerController player;
        private System.Random rng;
        private float farthestZ;

        // 材质缓存（共享，避免每段新建材质）
        private static Material matGrass;
        private static Material matPavement;
        private static Material matCurb;
        private static Material matWall;
        private static Material matStone;
        private static Material matBrick;
        private static Material matBlue;
        private static Material matGlass;
        private static Material matWindowDark;
        private static Material matGold;
        private static Material matTrunk;
        private static Material matLeaf;
        private static Material matLeafLight;
        private static Material matHedge;
        private static Material matMetal;
        private static Material matWarmLight;
        private static Material matBench;

        private static Material MakeMat(Color c, float smoothness = 0f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material m = new Material(shader) { color = c };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        /// <summary>程序化生成细微噪声纹理，让草地和路面不再是纯色块。</summary>
        private static Texture2D MakeNoiseTexture(Color baseColor, float variation, int size = 64)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.17f, y * 0.17f);
                    float k = 1f - variation * 0.5f + n * variation;
                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(baseColor.r * k),
                        Mathf.Clamp01(baseColor.g * k),
                        Mathf.Clamp01(baseColor.b * k));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        private static void EnsureMaterials()
        {
            if (matGrass != null) return;

            matGrass = MakeMat(new Color(0.44f, 0.64f, 0.38f));
            matGrass.mainTexture = MakeNoiseTexture(new Color(0.44f, 0.64f, 0.38f), 0.28f);
            matGrass.mainTextureScale = new Vector2(3f, 70f);

            matPavement = MakeMat(new Color(0.78f, 0.78f, 0.76f));
            matPavement.mainTexture = MakeNoiseTexture(new Color(0.78f, 0.78f, 0.76f), 0.12f);
            matPavement.mainTextureScale = new Vector2(1f, 55f);

            matCurb = MakeMat(new Color(0.62f, 0.62f, 0.60f));
            matWall = MakeMat(new Color(0.93f, 0.92f, 0.88f));
            matStone = MakeMat(new Color(0.82f, 0.80f, 0.74f));
            matBrick = MakeMat(new Color(0.62f, 0.34f, 0.28f));
            matBlue = MakeMat(new Color(0.14f, 0.38f, 0.70f)); // 宁理蓝
            matGlass = MakeMat(new Color(0.46f, 0.70f, 0.86f), 0.75f);
            matWindowDark = MakeMat(new Color(0.18f, 0.28f, 0.36f), 0.6f);
            matGold = MakeMat(new Color(0.92f, 0.76f, 0.32f));
            matTrunk = MakeMat(new Color(0.38f, 0.28f, 0.20f));
            matLeaf = MakeMat(new Color(0.22f, 0.48f, 0.28f));
            matLeafLight = MakeMat(new Color(0.34f, 0.60f, 0.36f));
            matHedge = MakeMat(new Color(0.26f, 0.52f, 0.30f));
            matMetal = MakeMat(new Color(0.42f, 0.45f, 0.48f), 0.45f);
            matBench = MakeMat(new Color(0.46f, 0.33f, 0.22f));

            matWarmLight = MakeMat(new Color(1f, 0.86f, 0.55f));
            matWarmLight.EnableKeyword("_EMISSION");
            matWarmLight.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.32f) * 1.6f);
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
            if (col != null) col.enabled = false;
            return go;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (FindFirstObjectByType<CampusScenery>() != null) return;
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null) return; // 只在游戏场景创建，编辑空场景不打扰
            new GameObject("CampusScenery").AddComponent<CampusScenery>();
        }

        private void Start()
        {
            EnsureMaterials();
            rng = new System.Random(20261206);
            player = FindFirstObjectByType<PlayerController>();

            BuildGround();
            for (int i = 0; i < PoolSize; i++) CreateSlot(farthestZ);
        }

        /// <summary>沿赛道两侧铺设草地、人行道、路缘与绿篱，并跟随玩家循环。</summary>
        private void BuildGround()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                string suffix = s < 0 ? "Left" : "Right";

                GameObject grass = GameObject.CreatePrimitive(PrimitiveType.Cube);
                grass.name = "Grass" + suffix;
                grass.transform.SetParent(transform, false);
                grass.transform.localScale = new Vector3(24f, 0.1f, 900f);
                grass.transform.localPosition = new Vector3(s * GrassX, -0.15f, 400f);
                grass.GetComponent<Renderer>().sharedMaterial = matGrass;
                DisableCollider(grass);

                GameObject pavement = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pavement.name = "Sidewalk" + suffix;
                pavement.transform.SetParent(transform, false);
                pavement.transform.localScale = new Vector3(4.2f, 0.16f, 900f);
                pavement.transform.localPosition = new Vector3(s * SidewalkX, -0.09f, 400f);
                pavement.GetComponent<Renderer>().sharedMaterial = matPavement;
                DisableCollider(pavement);

                GameObject curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                curb.name = "Curb" + suffix;
                curb.transform.SetParent(transform, false);
                curb.transform.localScale = new Vector3(0.34f, 0.18f, 900f);
                curb.transform.localPosition = new Vector3(s * CurbX, -0.02f, 400f);
                curb.GetComponent<Renderer>().sharedMaterial = matCurb;
                DisableCollider(curb);

                GameObject hedge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hedge.name = "Hedge" + suffix;
                hedge.transform.SetParent(transform, false);
                hedge.transform.localScale = new Vector3(0.9f, 0.55f, 900f);
                hedge.transform.localPosition = new Vector3(s * (SidewalkX + 2.5f), 0.22f, 400f);
                hedge.GetComponent<Renderer>().sharedMaterial = matHedge;
                DisableCollider(hedge);

                followTargets.Add(grass.transform);
                followTargets.Add(pavement.transform);
                followTargets.Add(curb.transform);
                followTargets.Add(hedge.transform);
            }
        }

        private static void DisableCollider(GameObject go)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }

        private void CreateSlot(float z)
        {
            Transform left = NewSide("LandmarkL_" + slots.Count, -1, z);
            Transform right = NewSide("LandmarkR_" + slots.Count, 1, z);
            slots.Add(new SidePair { left = left, right = right });
            farthestZ += SlotSpacing;
        }

        private Transform NewSide(string name, int side, float z)
        {
            GameObject anchor = new GameObject(name);
            anchor.transform.SetParent(transform, false);
            anchor.transform.localPosition = new Vector3(side * BuildingX, 0f, z);

            // 预建 8 种地标造型，默认全隐藏，布置时只显示一种
            for (int k = 0; k < LandmarkKinds; k++)
            {
                GameObject variant = BuildLandmark(k, anchor.transform, side);
                variant.SetActive(false);
            }
            PickLandmark(anchor.transform, rng.Next(0, LandmarkKinds));

            // 行道树、路灯、长椅、自行车架等街道设施
            BuildStreetDetails(anchor.transform, side);
            return anchor.transform;
        }

        private void PickLandmark(Transform anchor, int kind)
        {
            // 把当前地标类型写进 anchor 名字（如 LandmarkL_3#2），供打卡系统读取
            string baseName = anchor.name;
            int hash = baseName.IndexOf('#');
            if (hash >= 0) baseName = baseName.Substring(0, hash);
            anchor.name = baseName + "#" + kind;

            for (int i = 0; i < anchor.childCount; i++)
            {
                Transform child = anchor.GetChild(i);
                if (child.name.StartsWith("LM_")) child.gameObject.SetActive(false);
            }
            for (int i = 0; i < anchor.childCount; i++)
            {
                Transform child = anchor.GetChild(i);
                if (child.name == "LM_" + kind)
                {
                    child.gameObject.SetActive(true);
                    return;
                }
            }
        }

        private void BuildStreetDetails(Transform anchor, int side)
        {
            // 香樟行道树：每组 3 棵，沿赛道方向间隔约 8m
            for (int i = 0; i < 3; i++)
            {
                float z = -8f + i * 8f + (float)(rng.NextDouble() - 0.5) * 1.6f;
                BuildTree(anchor, side, z, i);
            }
            BuildLamp(anchor, side, 0f);
            BuildBench(anchor, side, 6f);
            BuildBikeRack(anchor, side, 11f);
            BuildShrubs(anchor, side, -4f);
        }

        private void BuildTree(Transform anchor, int side, float z, int index)
        {
            GameObject root = new GameObject("CamphorTree_" + index);
            root.transform.SetParent(anchor, false);
            root.transform.localPosition = new Vector3(side * (TreeX - BuildingX), 0f, z);

            float h = 1.9f + (float)rng.NextDouble() * 0.7f;
            Part(PrimitiveType.Cylinder, "Trunk", root.transform,
                new Vector3(0f, h * 0.5f, 0f), new Vector3(0.3f, h * 0.5f, 0.3f), matTrunk);

            Material leafA = index % 2 == 0 ? matLeaf : matLeafLight;
            Part(PrimitiveType.Sphere, "CrownA", root.transform,
                new Vector3(0f, h + 1.0f, 0f), new Vector3(2.4f, 1.9f, 2.4f), leafA);
            Part(PrimitiveType.Sphere, "CrownB", root.transform,
                new Vector3(-0.65f, h + 1.45f, 0.35f), new Vector3(1.7f, 1.5f, 1.7f), matLeaf);
            Part(PrimitiveType.Sphere, "CrownC", root.transform,
                new Vector3(0.7f, h + 1.25f, -0.4f), new Vector3(1.6f, 1.4f, 1.6f), matLeafLight);
        }

        private void BuildLamp(Transform anchor, int side, float z)
        {
            GameObject root = new GameObject("CampusLamp");
            root.transform.SetParent(anchor, false);
            root.transform.localPosition = new Vector3(side * (LampX - BuildingX), 0f, z);

            Part(PrimitiveType.Cylinder, "Base", root.transform,
                new Vector3(0f, 0.15f, 0f), new Vector3(0.34f, 0.15f, 0.34f), matMetal);
            Part(PrimitiveType.Cylinder, "Pole", root.transform,
                new Vector3(0f, 2.2f, 0f), new Vector3(0.13f, 2.05f, 0.13f), matMetal);
            Part(PrimitiveType.Cube, "Arm", root.transform,
                new Vector3(-side * 0.5f, 4.15f, 0f), new Vector3(1.0f, 0.09f, 0.09f), matMetal);
            Part(PrimitiveType.Cube, "Head", root.transform,
                new Vector3(-side * 0.95f, 4.05f, 0f), new Vector3(0.55f, 0.18f, 0.34f), matWarmLight);
        }

        private void BuildBench(Transform anchor, int side, float z)
        {
            GameObject root = new GameObject("Bench");
            root.transform.SetParent(anchor, false);
            root.transform.localPosition = new Vector3(side * (BenchX - BuildingX), 0f, z);
            root.transform.localRotation = Quaternion.Euler(0f, side > 0 ? -90f : 90f, 0f);

            Part(PrimitiveType.Cube, "Seat", root.transform,
                new Vector3(0f, 0.48f, 0f), new Vector3(1.7f, 0.12f, 0.5f), matBench);
            Part(PrimitiveType.Cube, "Back", root.transform,
                new Vector3(0f, 0.82f, -0.22f), new Vector3(1.7f, 0.58f, 0.1f), matBench);
            Part(PrimitiveType.Cube, "LegL", root.transform,
                new Vector3(-0.68f, 0.24f, 0f), new Vector3(0.1f, 0.48f, 0.42f), matMetal);
            Part(PrimitiveType.Cube, "LegR", root.transform,
                new Vector3(0.68f, 0.24f, 0f), new Vector3(0.1f, 0.48f, 0.42f), matMetal);
        }

        private void BuildBikeRack(Transform anchor, int side, float z)
        {
            GameObject root = new GameObject("BikeRack");
            root.transform.SetParent(anchor, false);
            root.transform.localPosition = new Vector3(side * (6.6f - BuildingX), 0f, z);
            for (int i = -1; i <= 1; i++)
            {
                Part(PrimitiveType.Cylinder, "Post" + i, root.transform,
                    new Vector3(0f, 0.5f, i * 0.65f), new Vector3(0.09f, 0.5f, 0.09f), matMetal);
            }
            Part(PrimitiveType.Cube, "Bar", root.transform,
                new Vector3(0f, 1f, 0f), new Vector3(0.09f, 0.09f, 1.4f), matMetal);
        }

        private void BuildShrubs(Transform anchor, int side, float z)
        {
            GameObject root = new GameObject("Shrubs");
            root.transform.SetParent(anchor, false);
            root.transform.localPosition = new Vector3(side * (SidewalkX + 2.5f - BuildingX), 0f, z);
            for (int i = 0; i < 4; i++)
            {
                float dz = -1.2f + i * 0.8f;
                Part(PrimitiveType.Sphere, "Shrub" + i, root.transform,
                    new Vector3(0f, 0.38f, dz), new Vector3(0.85f, 0.72f, 0.85f),
                    i % 2 == 0 ? matHedge : matLeaf);
            }
        }

        /// <summary>在朝向赛道的一面生成成排窗户，增强教学楼/图书馆的真实感。</summary>
        private static void AddWindowGrid(Transform root, float frontX, float spanZ, int cols, int rows,
            float yBottom, float rowHeight, Material glass)
        {
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float z = (c - (cols - 1) * 0.5f) * (spanZ / cols);
                    float y = yBottom + r * rowHeight;
                    Part(PrimitiveType.Cube, "Window", root,
                        new Vector3(frontX, y, z),
                        new Vector3(0.07f, rowHeight * 0.58f, spanZ / cols * 0.72f), glass);
                }
            }
        }

        private GameObject BuildLandmark(int kind, Transform parent, int side)
        {
            GameObject root = new GameObject("LM_" + kind);
            root.transform.SetParent(parent, false);
            // 建筑正立面朝向赛道，略微转角更自然
            root.transform.localRotation = Quaternion.Euler(0f, side > 0 ? -12f : 12f, 0f);

            // 朝向赛道的一侧：右侧建筑 local -x，左侧建筑 local +x
            float frontSign = side > 0 ? -1f : 1f;

            switch (kind)
            {
                case 0: // 图书信息中心：台阶底座 + 主楼 + 玻璃幕墙 + 金色塔冠
                    Part(PrimitiveType.Cube, "Plaza", root.transform, new Vector3(0f, 0.25f, 0f), new Vector3(9f, 0.5f, 8f), matStone);
                    Part(PrimitiveType.Cube, "Tower", root.transform, new Vector3(0f, 4f, 0f), new Vector3(4.6f, 7f, 5.2f), matWall);
                    AddWindowGrid(root.transform, frontSign * 2.36f, 4.6f, 4, 4, 1.6f, 1.45f, matGlass);
                    Part(PrimitiveType.Cube, "Entrance", root.transform, new Vector3(frontSign * 2.5f, 1.15f, 0f), new Vector3(0.35f, 2.3f, 2.2f), matWindowDark);
                    Part(PrimitiveType.Cube, "Cornice", root.transform, new Vector3(0f, 7.6f, 0f), new Vector3(5f, 0.35f, 5.6f), matGold);
                    Part(PrimitiveType.Cube, "Spire", root.transform, new Vector3(0f, 8.5f, 0f), new Vector3(1.6f, 1.4f, 1.6f), matBlue);
                    break;

                case 1: // 可珍讲堂：宽体报告厅 + 立柱 + 蓝色穹顶
                    Part(PrimitiveType.Cube, "Hall", root.transform, new Vector3(0f, 2f, 0f), new Vector3(8.5f, 4f, 6.5f), matWall);
                    Part(PrimitiveType.Sphere, "Dome", root.transform, new Vector3(0f, 4.2f, 0f), new Vector3(7.5f, 2.2f, 5.5f), matBlue);
                    for (int c = -2; c <= 2; c++)
                        Part(PrimitiveType.Cylinder, "Column" + c, root.transform,
                            new Vector3(frontSign * 4.35f, 1.8f, c * 1.2f), new Vector3(0.3f, 1.8f, 0.3f), matStone);
                    Part(PrimitiveType.Cube, "Canopy", root.transform, new Vector3(frontSign * 4.5f, 3.6f, 0f), new Vector3(0.9f, 0.25f, 6.2f), matBlue);
                    AddWindowGrid(root.transform, frontSign * 4.32f, 5.8f, 5, 2, 1.2f, 1.45f, matWindowDark);
                    break;

                case 2: // 石麟大楼：主楼 + 裙房 + 窗格 + 屋顶蓝带
                    Part(PrimitiveType.Cube, "Podium", root.transform, new Vector3(0f, 1.2f, 0f), new Vector3(8.5f, 2.4f, 6f), matStone);
                    Part(PrimitiveType.Cube, "Main", root.transform, new Vector3(0f, 4.3f, 0f), new Vector3(6.2f, 6f, 5.2f), matWall);
                    AddWindowGrid(root.transform, frontSign * 3.16f, 4.8f, 4, 4, 2.6f, 1.3f, matGlass);
                    AddWindowGrid(root.transform, frontSign * 4.32f, 5.2f, 4, 1, 1.1f, 1.3f, matWindowDark);
                    Part(PrimitiveType.Cube, "RoofBand", root.transform, new Vector3(0f, 7.4f, 0f), new Vector3(6.5f, 0.35f, 5.5f), matBlue);
                    break;

                case 3: // 风雨操场：体育馆 + 拱形屋顶 + 高窗
                    Part(PrimitiveType.Cube, "Gym", root.transform, new Vector3(0f, 1.8f, 0f), new Vector3(9.5f, 3.6f, 7.5f), matWall);
                    Part(PrimitiveType.Sphere, "Roof", root.transform, new Vector3(0f, 3.6f, 0f), new Vector3(9.5f, 2.6f, 7.5f), matBlue);
                    Part(PrimitiveType.Cube, "BrickBase", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(9.7f, 1f, 7.7f), matBrick);
                    AddWindowGrid(root.transform, frontSign * 4.82f, 6.6f, 6, 1, 2.1f, 1.0f, matWindowDark);
                    Part(PrimitiveType.Cube, "Door", root.transform, new Vector3(frontSign * 4.85f, 0.9f, 0f), new Vector3(0.3f, 1.8f, 2.2f), matGlass);
                    break;

                case 4: // 食堂：低矮宽楼 + 金色屋檐 +  Logo 牌
                    Part(PrimitiveType.Cube, "Canteen", root.transform, new Vector3(0f, 1.7f, 0f), new Vector3(9f, 3.4f, 6f), matWall);
                    Part(PrimitiveType.Cube, "Eave", root.transform, new Vector3(0f, 3.55f, 0f), new Vector3(9.6f, 0.35f, 6.6f), matGold);
                    AddWindowGrid(root.transform, frontSign * 4.56f, 5.2f, 5, 2, 1.2f, 1.2f, matGlass);
                    Part(PrimitiveType.Cube, "Sign", root.transform, new Vector3(frontSign * 4.62f, 3.05f, 0f), new Vector3(0.25f, 0.55f, 3.2f), matBlue);
                    break;

                case 5: // 教学楼 SN 区：L 形组合 + 连续窗带
                    Part(PrimitiveType.Cube, "BlockA", root.transform, new Vector3(-1.4f, 2.6f, 0f), new Vector3(4.6f, 5.2f, 6f), matWall);
                    Part(PrimitiveType.Cube, "BlockB", root.transform, new Vector3(2.2f, 2.6f, 1.8f), new Vector3(4.2f, 5.2f, 3.6f), matWall);
                    AddWindowGrid(root.transform, frontSign * 2.36f, 5.4f, 4, 3, 1.2f, 1.5f, matGlass);
                    Part(PrimitiveType.Cube, "RoofTrim", root.transform, new Vector3(-1.4f, 5.4f, 0f), new Vector3(4.8f, 0.3f, 6.2f), matBlue);
                    break;

                case 6: // 求是之门：门柱 + 横梁 + 金色校牌
                    Part(PrimitiveType.Cube, "PillarL", root.transform, new Vector3(0f, 2.5f, -2.6f), new Vector3(1f, 5f, 1f), matStone);
                    Part(PrimitiveType.Cube, "PillarR", root.transform, new Vector3(0f, 2.5f, 2.6f), new Vector3(1f, 5f, 1f), matStone);
                    Part(PrimitiveType.Cube, "Beam", root.transform, new Vector3(0f, 4.6f, 0f), new Vector3(1.1f, 0.9f, 6.4f), matWall);
                    Part(PrimitiveType.Cube, "Plaque", root.transform, new Vector3(frontSign * 0.58f, 4.6f, 0f), new Vector3(0.16f, 0.6f, 3.4f), matGold);
                    Part(PrimitiveType.Cube, "GateBase", root.transform, new Vector3(0f, 0.15f, 0f), new Vector3(1.6f, 0.3f, 7f), matBrick);
                    break;

                default: // 启新之钟：钟楼 + 钟面 + 尖顶
                    Part(PrimitiveType.Cube, "Shaft", root.transform, new Vector3(0f, 3.2f, 0f), new Vector3(2.8f, 6.4f, 2.8f), matWall);
                    Part(PrimitiveType.Cube, "ClockBase", root.transform, new Vector3(0f, 5.4f, 0f), new Vector3(3.2f, 2.2f, 3.2f), matStone);
                    GameObject clock = Part(PrimitiveType.Cylinder, "ClockFace", root.transform,
                        new Vector3(frontSign * 1.66f, 5.4f, 0f), new Vector3(1.1f, 0.08f, 1.1f), matGold);
                    clock.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Part(PrimitiveType.Cube, "Spire", root.transform, new Vector3(0f, 7.4f, 0f), new Vector3(3.4f, 1.6f, 3.4f), matBlue);
                    AddWindowGrid(root.transform, frontSign * 1.44f, 2.0f, 2, 2, 1.2f, 1.4f, matWindowDark);
                    break;
            }

            return root;
        }

        private void Update()
        {
            if (player == null) return;
            float playerZ = player.transform.position.z;

            // 地面条带始终跟随玩家，保证无限跑酷时两侧校园环境连续
            for (int i = 0; i < followTargets.Count; i++)
            {
                Transform t = followTargets[i];
                Vector3 p = t.localPosition;
                p.z = playerZ + 400f;
                t.localPosition = p;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                SidePair pair = slots[i];
                if (pair.left.position.z + SlotSpacing < playerZ - 30f)
                {
                    float z = farthestZ;
                    PickLandmark(pair.left, rng.Next(0, LandmarkKinds));
                    PickLandmark(pair.right, rng.Next(0, LandmarkKinds));
                    pair.left.localPosition = new Vector3(-BuildingX, 0f, z);
                    pair.right.localPosition = new Vector3(BuildingX, 0f, z);
                    farthestZ += SlotSpacing;
                }
            }
        }
    }
}
