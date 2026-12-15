using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 金币音效管理器：纯代码合成音效，不依赖任何外部音频资源，零导入零资源配置。
    /// 普通金币播放一声清脆的"叮"；特殊金币（放大发光、计5）播放更高亢的双音"叮叮"。
    /// 通过 [RuntimeInitializeOnLoadMethod] 自动挂载，DontDestroyOnLoad 跨场景保留。
    /// 拾取时调用 CoinAudio.Play(bool special) 即可。
    /// </summary>
    public class CoinAudio : MonoBehaviour
    {
        public static CoinAudio Instance { get; private set; }

        [Header("音量（0~1）")]
        [Range(0f, 1f)]
        public float volume = 0.7f;

        private AudioSource source;
        private AudioClip normalClip;   // 普通金币：单音"叮"
        private AudioClip specialClip;  // 特殊金币：上行双音"叮叮"

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (Instance != null) return;
            // 只在游戏场景创建，编辑空场景不打扰
            if (FindFirstObjectByType<GameFlow>() == null) return;
            GameObject go = new GameObject("CoinAudio");
            DontDestroyOnLoad(go);
            go.AddComponent<CoinAudio>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            source = gameObject.GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // 2D 音效，不随距离衰减

            // 运行时合成两种音效（采样率跟随设备，避免重采样）
            int sampleRate = AudioSettings.outputSampleRate;
            if (sampleRate <= 0) sampleRate = 44100;
            normalClip = MakeCoinClip("CoinDing_Normal", sampleRate, new float[] { 1046.5f }, 0.22f);
            specialClip = MakeCoinClip("CoinDing_Special", sampleRate, new float[] { 1318.5f, 1760f }, 0.36f);
        }

        /// <summary>播放拾取音效。special=false 普通金币单音，true 特殊金币双音。</summary>
        public static void Play(bool special = false)
        {
            CoinAudio self = Instance;
            if (self == null || self.source == null) return;
            AudioClip clip = special ? self.specialClip : self.normalClip;
            if (clip != null) self.source.PlayOneShot(clip, self.volume);
        }

        /// <summary>
        /// 合成"叮"声：一组音符顺序奏响，每个音符由基频 + 三次谐波叠加，
        /// 配快速起音、指数衰减包络，得到清脆的金属金币音。
        /// </summary>
        private static AudioClip MakeCoinClip(string name, int sampleRate, float[] freqs, float totalDuration)
        {
            int length = Mathf.Max(1, Mathf.CeilToInt(sampleRate * totalDuration));
            float[] data = new float[length];
            int notes = freqs.Length;
            float noteDur = totalDuration / notes;

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)sampleRate;
                int noteIndex = Mathf.Min(Mathf.FloorToInt(t / noteDur), notes - 1);
                float localT = t - noteIndex * noteDur; // 当前音符内的时间
                float f = freqs[noteIndex];

                // 基频 + 三次谐波，越高的泛音衰减越快，听感更"金属"
                float wave = Mathf.Sin(2f * Mathf.PI * f * localT)
                           + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 3f * localT);

                // 包络：2ms 快速起音防爆音 + 指数衰减
                float attack = Mathf.Clamp01(localT / 0.002f);
                float decay = Mathf.Exp(-6f * (localT / noteDur));
                float tail = Mathf.Clamp01((noteDur - localT) / 0.01f); // 音符尾部淡出

                data[i] = wave * attack * decay * tail * 0.45f;
            }

            AudioClip clip = AudioClip.Create(name, length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
