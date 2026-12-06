using System.Collections.Generic;
using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 浙大宁理校园背景：沿赛道两侧循环摆放迷你地标建筑与行道树。
    /// 地标包括图书信息中心（象牙塔）、可珍讲堂、石麟大楼、风雨操场、食堂、
    /// 教学楼、求是之门、启新之钟——均来自真实校园，作为「燕子快跑」的背景环境。
    /// 纯装饰、不参与碰撞；对象池循环复用，玩家前进时把落后的一组搬到前方重新布置。
    /// 自动挂载：检测到场景中有 PlayerController 时创建，旧场景 Play 也能看到校园。
    /// </summary>
    public class CampusScenery : MonoBehaviour
    {
        private const int LandmarkKinds = 8;
        private const int SlotSpacing = 24;
        private const int PoolSize = 12;

        private readonly List<Transform[]> slots = new List<Transform[]>(); // 每组 [左,右]
        private PlayerController player;
        private System.Random rng;
        private float farthestZ;
        private Transform grassLeft;
        private Transform grassRight;

        private static Material matGrass;
        private static Material matWall;
        private static Material matBlue;
        private static Material matGlass;
        private static Material matGold;
        private static Material matTrunk;
        private static Material matLeaf;
        private static Material matRoad;

        private static Material MakeMat(Color c)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            return new Material(shader) { color = c };
        }

        private static void EnsureMaterials()
        {
            if (matGrass != null) return;
            matGrass = MakeMat(new Color(0.42f, 0.66f, 0.40f));
            matWall = MakeMat(new Color(0.93f, 0.92f, 0.88f));
            matBlue = MakeMat(new Color(0.14f, 0.38f, 0.70f)); // 宁理蓝
            matGlass = MakeMat(new Color(0.52f, 0.74f, 0.88f));
            matGold = MakeMat(new Color(0.96f, 0.78f, 0.28f));
            matTrunk = MakeMat(new Color(0.45f, 0.32f, 0.22f));
            matLeaf = MakeMat(new Color(0.30f, 0.58f, 0.34f));
            matRoad = MakeMat(new Color(0.80f, 0.80f, 0.80f));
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

            // 赛道两侧草地（纯装饰，跟随玩家移动的长条）
            BuildGroundStrips();

            for (int i = 0; i < PoolSize; i++) CreateSlot(farthestZ);
        }

        private void BuildGroundStrips()
        {
            float sideX = 14f;
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = s < 0 ? "GrassLeft" : "GrassRight";
                strip.transform.SetParent(transform, false);
                strip.transform.localScale = new Vector3(24f, 0.1f, 900f);
                strip.transform.localPosition = new Vector3(s * sideX, -0.15f, 400f);
                strip.GetComponent<Renderer>().sharedMaterial = matGrass;
                Collider col = strip.GetComponent<Collider>();
                if (col != null) col.enabled = false;
                if (s < 0) grassLeft = strip.transform; else grassRight = strip.transform;
            }
        }

        private void CreateSlot(float z)
        {
            Transform left = NewSide("LandmarkL_" + slots.Count, -1, z);
            Transform right = NewSide("LandmarkR_" + slots.Count, 1, z);
            slots.Add(new[] { left, right });
            farthestZ += SlotSpacing;
        }

        private Transform NewSide(string name, int side, float z)
        {
            GameObject anchor = new GameObject(name);
            anchor.transform.SetParent(transform, false);
            anchor.transform.localPosition = new Vector3(side * 11f, 0f, z);

            // 预建 8 种地标造型，默认全隐藏，布置时只显示一种
            GameObject[] variants = new GameObject[LandmarkKinds];
            for (int k = 0; k < LandmarkKinds; k++)
            {
                variants[k] = BuildLandmark(k, anchor.transform);
                variants[k].SetActive(false);
            }
            PickLandmark(anchor.transform, rng.Next(0, LandmarkKinds));
            return anchor.transform;
        }

        private void PickLandmark(Transform anchor, int kind)
        {
            for (int i = 0; i < anchor.childCount; i++)
            {
                Transform child = anchor.GetChild(i);
                if (child.name.StartsWith("LM_")) child.gameObject.SetActive(false);
            }
            GameObject target = FindChild(anchor, "LM_" + kind);
            if (target != null) target.SetActive(true);
        }

        private static GameObject FindChild(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
                if (parent.GetChild(i).name == name) return parent.GetChild(i).gameObject;
            return null;
        }

        private GameObject BuildLandmark(int kind, Transform parent)
        {
            GameObject root = new GameObject("LM_" + kind);
            root.transform.SetParent(parent, false);
            root.transform.localRotation = Quaternion.Euler(0f, kind % 2 == 0 ? 18f : -18f, 0f);

            switch (kind)
            {
                case 0: // 图书信息中心：象牙塔造型（台阶底座 + 塔身 + 尖顶）
                    Part(PrimitiveType.Cube, "base", root.transform, new Vector3(0f, 1f, 0f), new Vector3(7f, 2f, 6f), matWall);
                    Part(PrimitiveType.Cube, "tower", root.transform, new Vector3(0f, 4f, 0f), new Vector3(3f, 4f, 3f), matBlue);
                    Part(PrimitiveType.Cube, "crown", root.transform, new Vector3(0f, 6.4f, 0f), new Vector3(3.6f, 0.4f, 3.6f), matGold);
                    break;
                case 1: // 可珍讲堂：主楼 + 圆顶
                    Part(PrimitiveType.Cube, "hall", root.transform, new Vector3(0f, 1.8f, 0f), new Vector3(8f, 3.6f, 6f), matWall);
                    Part(PrimitiveType.Sphere, "dome", root.transform, new Vector3(0f, 3.8f, 0f), new Vector3(4f, 2f, 4f), matBlue);
                    break;
                case 2: // 石麟大楼：多层教学楼
                    Part(PrimitiveType.Cube, "wing1", root.transform, new Vector3(0f, 2.5f, 0f), new Vector3(6f, 5f, 5f), matWall);
                    Part(PrimitiveType.Cube, "wing2", root.transform, new Vector3(0f, 5.5f, 0f), new Vector3(4f, 1f, 3.5f), matBlue);
                    for (int f = 0; f < 3; f++)
                        Part(PrimitiveType.Cube, "glass" + f, root.transform, new Vector3(0f, 1.2f + f * 1.4f, 2.55f), new Vector3(5f, 0.8f, 0.1f), matGlass);
                    break;
                case 3: // 风雨操场：拱顶体育馆
                    Part(PrimitiveType.Cube, "gym", root.transform, new Vector3(0f, 1.6f, 0f), new Vector3(9f, 3.2f, 7f), matWall);
                    Part(PrimitiveType.Sphere, "roof", root.transform, new Vector3(0f, 3.3f, 0f), new Vector3(9f, 2.4f, 7f), matBlue);
                    break;
                case 4: // 食堂：低矮宽楼 + 金色屋檐
                    Part(PrimitiveType.Cube, "canteen", root.transform, new Vector3(0f, 1.4f, 0f), new Vector3(8f, 2.8f, 5f), matWall);
                    Part(PrimitiveType.Cube, "eave", root.transform, new Vector3(0f, 2.9f, 0f), new Vector3(8.4f, 0.3f, 5.4f), matGold);
                    break;
                case 5: // 教学楼 SN 区：L 形组合
                    Part(PrimitiveType.Cube, "blkA", root.transform, new Vector3(-1.5f, 2.2f, 0f), new Vector3(4f, 4.4f, 5f), matWall);
                    Part(PrimitiveType.Cube, "blkB", root.transform, new Vector3(2f, 2.2f, 1.5f), new Vector3(4f, 4.4f, 3f), matWall);
                    Part(PrimitiveType.Cube, "top", root.transform, new Vector3(-1.5f, 4.5f, 0f), new Vector3(4.2f, 0.3f, 5.2f), matBlue);
                    break;
                case 6: // 求是之门：两根门柱 + 横梁
                    Part(PrimitiveType.Cube, "postL", root.transform, new Vector3(-2.4f, 2.4f, 0f), new Vector3(0.8f, 4.8f, 0.8f), matWall);
                    Part(PrimitiveType.Cube, "postR", root.transform, new Vector3(2.4f, 2.4f, 0f), new Vector3(0.8f, 4.8f, 0.8f), matWall);
                    Part(PrimitiveType.Cube, "beam", root.transform, new Vector3(0f, 4.4f, 0f), new Vector3(6f, 0.8f, 1f), matBlue);
                    Part(PrimitiveType.Cube, "plaque", root.transform, new Vector3(0f, 4.4f, 0.55f), new Vector3(3.2f, 0.5f, 0.1f), matGold);
                    break;
                default: // 启新之钟：钟楼
                    Part(PrimitiveType.Cube, "shaft", root.transform, new Vector3(0f, 3f, 0f), new Vector3(2.4f, 6f, 2.4f), matWall);
                    Part(PrimitiveType.Cube, "clock", root.transform, new Vector3(0f, 5.2f, 1.25f), new Vector3(1.2f, 1.2f, 0.1f), matGold);
                    Part(PrimitiveType.Cube, "spire", root.transform, new Vector3(0f, 6.6f, 0f), new Vector3(2.8f, 1.2f, 2.8f), matBlue);
                    break;
            }

            // 每个地标旁配一棵行道树，增加校园绿意
            Part(PrimitiveType.Cylinder, "treeTrunk", root.transform, new Vector3(3.4f, 1f, 2f), new Vector3(0.3f, 1f, 0.3f), matTrunk);
            Part(PrimitiveType.Sphere, "treeCrown", root.transform, new Vector3(3.4f, 2.8f, 2f), new Vector3(2f, 2f, 2f), matLeaf);
            return root;
        }

        private void Update()
        {
            if (player == null) return;
            float playerZ = player.transform.position.z;

            // 草地跟随玩家，保证无限跑酷时两侧始终有绿化带
            if (grassLeft != null) grassLeft.localPosition = new Vector3(-14f, -0.15f, playerZ + 400f);
            if (grassRight != null) grassRight.localPosition = new Vector3(14f, -0.15f, playerZ + 400f);

            for (int i = 0; i < slots.Count; i++)
            {
                Transform[] pair = slots[i];
                if (pair[0].position.z + SlotSpacing < playerZ - 30f)
                {
                    float z = farthestZ;
                    PickLandmark(pair[0], rng.Next(0, LandmarkKinds));
                    PickLandmark(pair[1], rng.Next(0, LandmarkKinds));
                    pair[0].localPosition = new Vector3(-11f, 0f, z);
                    pair[1].localPosition = new Vector3(11f, 0f, z);
                    farthestZ += SlotSpacing;
                }
            }
        }
    }
}
