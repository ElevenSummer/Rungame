using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 燕子伴飞（「燕子快跑」游戏名的视觉意象）。
    /// 一只低多边形燕子在宁理学子后上方伴飞，作为第三人称镜头的视觉伙伴；
    /// 不可操控、不参与碰撞、不计成绩——只是呼应游戏名与"第三视角"的吉祥物。
    /// 可挂任意物体；若场景未放置，则通过 AutoInstall 自动创建并跟随 Player。
    /// </summary>
    public class SwallowCompanion : MonoBehaviour
    {
        [Header("伴飞位置（相对角色）")]
        public Vector3 offset = new Vector3(1.1f, 2.6f, -0.8f);
        public float followDamping = 0.25f;
        public float bobAmplitude = 0.12f;
        public float bobSpeed = 2.4f;
        public float flapSpeed = 12f;

        private Transform target;
        private Transform wingL;
        private Transform wingR;
        private float time;
        private Vector3 vel;
        private float diveTimer; // 击掌俯冲动画剩余时间

        /// <summary>击掌时调用：燕子短暂俯冲到角色右前方"迎击"，随后飞回伴飞位。</summary>
        public void PlayHighFive()
        {
            diveTimer = 0.6f;
        }

        private static Material matBody;
        private static Material matWing;
        private static Material matBeak;

        private static Material MakeMat(Color c)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            return new Material(shader) { color = c };
        }

        private static void EnsureMaterials()
        {
            if (matBody != null) return;
            matBody = MakeMat(new Color(0.16f, 0.20f, 0.28f)); // 燕子深蓝黑
            matWing = MakeMat(new Color(0.30f, 0.36f, 0.46f));
            matBeak = MakeMat(new Color(0.98f, 0.66f, 0.18f)); // 橙喙
        }

        private static GameObject Part(PrimitiveType type, string name, Transform parent,
            Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Collider col = go.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            return go;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (FindFirstObjectByType<SwallowCompanion>() != null) return;
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;
            GameObject go = new GameObject("SwallowCompanion");
            go.transform.SetParent(player.transform, false);
            go.AddComponent<SwallowCompanion>();
        }

        private void Awake()
        {
            EnsureMaterials();
            target = transform.parent != null ? transform.parent : FindFirstObjectByType<PlayerController>()?.transform;
            BuildSwallow();
            if (target != null) transform.position = target.position + offset;
        }

        private void BuildSwallow()
        {
            Part(PrimitiveType.Sphere, "Body", transform, Vector3.zero, new Vector3(0.42f, 0.28f, 0.62f), matBody);
            Part(PrimitiveType.Sphere, "Head", transform, new Vector3(0f, 0.12f, 0.30f), new Vector3(0.28f, 0.28f, 0.28f), matBody);
            Part(PrimitiveType.Cube, "Beak", transform, new Vector3(0f, 0.08f, 0.50f), new Vector3(0.10f, 0.08f, 0.22f), matBeak);
            // 叉尾
            Part(PrimitiveType.Cube, "TailL", transform, new Vector3(-0.10f, 0.02f, -0.42f), new Vector3(0.10f, 0.04f, 0.40f), matBody, new Vector3(0f, 18f, 0f));
            Part(PrimitiveType.Cube, "TailR", transform, new Vector3(0.10f, 0.02f, -0.42f), new Vector3(0.10f, 0.04f, 0.40f), matBody, new Vector3(0f, -18f, 0f));
            // 翅膀：枢轴放在肩部，绕自身 Z 轴扇动
            GameObject wl = new GameObject("WingPivotL");
            wl.transform.SetParent(transform, false);
            wl.transform.localPosition = new Vector3(-0.18f, 0.10f, 0f);
            Part(PrimitiveType.Cube, "WingL", wl.transform, new Vector3(-0.42f, 0f, 0f), new Vector3(0.90f, 0.05f, 0.34f), matWing);
            wingL = wl.transform;

            GameObject wr = new GameObject("WingPivotR");
            wr.transform.SetParent(transform, false);
            wr.transform.localPosition = new Vector3(0.18f, 0.10f, 0f);
            Part(PrimitiveType.Cube, "WingR", wr.transform, new Vector3(0.42f, 0f, 0f), new Vector3(0.90f, 0.05f, 0.34f), matWing);
            wingR = wr.transform;
        }

        private void LateUpdate()
        {
            time += Time.deltaTime;

            if (target != null)
            {
                Vector3 desired = target.position + offset
                    + Vector3.up * (Mathf.Sin(time * bobSpeed) * bobAmplitude);

                // 击掌俯冲：短暂飞到角色右前方（手可及处）迎击，再 SmoothDamp 飞回
                if (diveTimer > 0f)
                {
                    diveTimer -= Time.deltaTime;
                    desired = target.position + new Vector3(0.9f, 1.3f, 0.6f);
                }

                Vector3 pos = Vector3.SmoothDamp(transform.position, desired, ref vel, followDamping);
                transform.position = pos;
                // 朝向前进方向（+Z），略微跟随目标横移倾斜
                float bank = (target.position.x - transform.position.x) * -12f;
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(bank, -18f, 18f));
            }

            float flap = Mathf.Sin(time * flapSpeed) * 32f;
            if (wingL != null) wingL.localRotation = Quaternion.Euler(0f, 0f, flap);
            if (wingR != null) wingR.localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
    }
}
