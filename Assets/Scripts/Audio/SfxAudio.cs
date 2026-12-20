using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 通用音效：纯代码合成"相机快门"声（打卡用），不依赖外部资源。
    /// 自动挂载 + DontDestroyOnLoad。调用 SfxAudio.PlayShutter() 即可。
    /// </summary>
    public class SfxAudio : MonoBehaviour
    {
        public static SfxAudio Instance { get; private set; }

        [Range(0f, 1f)]
        public float volume = 0.8f;

        private AudioSource source;
        private AudioClip shutterClip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (Instance != null) return;
            if (FindFirstObjectByType<GameFlow>() == null) return;
            GameObject go = new GameObject("SfxAudio");
            DontDestroyOnLoad(go);
            go.AddComponent<SfxAudio>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            source = gameObject.GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            int sr = AudioSettings.outputSampleRate;
            if (sr <= 0) sr = 44100;
            shutterClip = MakeShutter(sr);
        }

        public void PlayShutter()
        {
            if (source != null && shutterClip != null) source.PlayOneShot(shutterClip, volume);
        }

        /// <summary>快门声：两声极短的带通噪声"咔嚓"，模拟相机快门。</summary>
        private static AudioClip MakeShutter(int sampleRate)
        {
            float duration = 0.12f;
            int length = Mathf.Max(1, Mathf.CeilToInt(sampleRate * duration));
            float[] data = new float[length];
            System.Random rng = new System.Random(7);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)sampleRate;
                // 两段脉冲：0~0.02s 与 0.06~0.08s
                float a = (t < 0.02f) ? 1f : (t >= 0.06f && t < 0.08f ? 0.8f : 0f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float env = Mathf.Exp(-t * 30f);
                data[i] = noise * a * env * 0.5f;
            }
            AudioClip clip = AudioClip.Create("ShutterClick", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
