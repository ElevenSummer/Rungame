using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 宁理学子人物造型（灰盒几何体版）。
    /// 自动安装到带 PlayerController 的角色上：隐藏原胶囊体渲染，挂低位几何人体（头/身/四肢/背包），
    /// 并按 PlayerController.State 播放跑步摆臂、跳跃收腿、滑铲下蹲的简易动画。
    /// 只负责视觉，不参与碰撞、不计成绩。真机阶段把子节点换成正式人物模型即可。
    /// </summary>
    public class StudentAvatar : MonoBehaviour
    {
        private Transform armL;
        private Transform armR;
        private Transform legL;
        private Transform legR;
        private Transform bodyRoot;
        private PlayerController player;
        private float animTime;

        private static Material matSkin;
        private static Material matShirt;
        private static Material matPants;
        private static Material matBag;
        private static Material matHair;

        private static Material MakeMat(Color c)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            return new Material(shader) { color = c };
        }

        private static void EnsureMaterials()
        {
            if (matSkin != null) return;
            matSkin = MakeMat(new Color(0.95f, 0.78f, 0.62f));
            matShirt = MakeMat(new Color(0.13f, 0.38f, 0.70f)); // 宁理蓝上衣
            matPants = MakeMat(new Color(0.18f, 0.22f, 0.32f));
            matBag = MakeMat(new Color(0.90f, 0.62f, 0.18f));   // 暖黄书包
            matHair = MakeMat(new Color(0.12f, 0.12f, 0.15f));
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

        /// <summary>场景加载后自动安装，无需在场景里手动摆人物。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;
            if (player.GetComponent<StudentAvatar>() != null) return;

            // 隐藏胶囊体外观（保留 CapsuleCollider/CharacterController 用于判定）
            MeshRenderer capsuleRenderer = player.GetComponent<MeshRenderer>();
            if (capsuleRenderer != null) capsuleRenderer.enabled = false;

            player.gameObject.AddComponent<StudentAvatar>();
        }

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            EnsureMaterials();
            BuildBody();
        }

        private void BuildBody()
        {
            bodyRoot = new GameObject("StudentBody").transform;
            bodyRoot.SetParent(transform, false);

            Part(PrimitiveType.Cube, "Torso", bodyRoot, new Vector3(0f, 0.15f, 0f), new Vector3(0.55f, 0.72f, 0.32f), matShirt);
            Part(PrimitiveType.Sphere, "Head", bodyRoot, new Vector3(0f, 0.78f, 0f), new Vector3(0.40f, 0.42f, 0.40f), matSkin);
            Part(PrimitiveType.Sphere, "Hair", bodyRoot, new Vector3(0f, 0.92f, -0.03f), new Vector3(0.42f, 0.24f, 0.42f), matHair);
            Part(PrimitiveType.Cube, "Backpack", bodyRoot, new Vector3(0f, 0.20f, -0.26f), new Vector3(0.42f, 0.52f, 0.20f), matBag);

            armL = Part(PrimitiveType.Cube, "ArmL", bodyRoot, new Vector3(-0.38f, 0.10f, 0f), new Vector3(0.14f, 0.62f, 0.14f), matShirt).transform;
            armR = Part(PrimitiveType.Cube, "ArmR", bodyRoot, new Vector3(0.38f, 0.10f, 0f), new Vector3(0.14f, 0.62f, 0.14f), matShirt).transform;
            legL = Part(PrimitiveType.Cube, "LegL", bodyRoot, new Vector3(-0.16f, -0.55f, 0f), new Vector3(0.18f, 0.70f, 0.18f), matPants).transform;
            legR = Part(PrimitiveType.Cube, "LegR", bodyRoot, new Vector3(0.16f, -0.55f, 0f), new Vector3(0.18f, 0.70f, 0.18f), matPants).transform;
        }

        private void Update()
        {
            if (bodyRoot == null) return;
            PlayerState state = player != null ? player.State : PlayerState.Run;
            animTime += Time.deltaTime * 11f;

            // 默认站姿基准
            float bodyY = 0f;
            float bodyTilt = 0f;
            float armSwingL = 0f, armSwingR = 0f;
            float legSwingL = 0f, legSwingR = 0f;

            switch (state)
            {
                case PlayerState.Run:
                    armSwingL = Mathf.Sin(animTime) * 38f;
                    armSwingR = -armSwingL;
                    legSwingL = -armSwingL * 0.8f;
                    legSwingR = -armSwingR * 0.8f;
                    bodyY = Mathf.Abs(Mathf.Sin(animTime)) * 0.05f;
                    break;
                case PlayerState.Jump:
                    armSwingL = -55f; armSwingR = -55f;
                    legSwingL = 42f; legSwingR = 42f;
                    break;
                case PlayerState.Slide:
                    bodyY = -0.45f;
                    bodyTilt = -70f;
                    armSwingL = -30f; armSwingR = -30f;
                    break;
                case PlayerState.Hit:
                    bodyTilt = 80f;
                    bodyY = -0.2f;
                    break;
            }

            bodyRoot.localPosition = new Vector3(0f, bodyY, 0f);
            bodyRoot.localRotation = Quaternion.Euler(bodyTilt, 0f, 0f);
            armL.localRotation = Quaternion.Euler(armSwingL, 0f, 0f);
            armR.localRotation = Quaternion.Euler(armSwingR, 0f, 0f);
            legL.localRotation = Quaternion.Euler(legSwingL, 0f, 0f);
            legR.localRotation = Quaternion.Euler(legSwingR, 0f, 0f);
        }
    }
}
