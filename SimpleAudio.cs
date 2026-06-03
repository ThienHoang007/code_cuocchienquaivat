// =============================================
// SimpleAudio — Minimal, Fast, Two Buses (Music/SFX), Fixed Limits & Random dB
// Author: ChatGPT
// Version: 1.0 (Unity 2021+)
// =============================================
// Yêu cầu của bạn:
// - Chỉ cần một phương thức nhận vào AudioClip và phát ngay.
// - Không biến thể, không cấu hình phức tạp.
// - Tối ưu performance, tránh spam: GIỚI HẠN CỨNG (global + per‑sound) & COOLDOWN CỨNG.
// - Random dB & pitch ở mức cố định (nhẹ) để đỡ nhàm.
// - Chỉ 2 mixer group: Music và SFX.
// 
// Cách dùng nhanh:
// 1) Tạo GameObject "SimpleAudio" trong scene boot, gắn component SimpleAudio và kéo thả 2 MixerGroup.
// 2) Gọi:
//      SimpleAudio.Instance.PlaySFX(mySfxClip);
//      SimpleAudio.Instance.PlayMusic(myMusicClip, loop: true);
// 3) Tuỳ chọn: SimpleAudio.Instance.PlaySFXAt(mySfxClip, worldPos);
//
// Bạn có thể đổi các hằng số ở phần CONFIG bên dưới để khớp game.
// =============================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class SimpleAudio : MonoBehaviour
{
    // ===== Singleton =====
    public static SimpleAudio Instance { get; private set; }

    // ===== Mixer Routing (gán trong Inspector) =====
    [Header("Mixer Groups")]
    public AudioMixerGroup musicGroup;
    public AudioMixerGroup sfxGroup;

    // ===== CONFIG — Hằng số cố định (đổi ở đây nếu muốn) =====
    [Header("Fixed Limits & Jitter (Constants)")]
    [Tooltip("Tổng số voice tối đa toàn hệ.")]
    public int MASTER_MAX_VOICES = 24;

    [Tooltip("Số voice tối đa cho SFX (0 = không giới hạn, vẫn bị MASTER_MAX_VOICES chặn).")]
    public int SFX_MAX_VOICES = 20;

    [Tooltip("Giới hạn số lượng cùng lúc cho MỖI sound (theo clip). 0 = không giới hạn.")]
    public int PER_SOUND_MAX_SIMUL = 6;

    [Tooltip("Khoảng cách thời gian tối thiểu giữa 2 lần phát cùng 1 sound (ms). 0 = không cooldown.")]
    public int PER_SOUND_COOLDOWN_MS = 0;

    [Tooltip("Âm lượng cơ sở cho SFX (dB). Gợi ý -8 dB.")]
    public float SFX_BASE_DB = -8f;

    [Tooltip("Random dB cho SFX, min..max (dB). Gợi ý: (-1.5, 1.5)")]
    public Vector2 SFX_JITTER_DB = new Vector2(-1.5f, 1.5f);

    [Tooltip("Random pitch cho SFX, min..max. Gợi ý: (0.98, 1.02)")]
    public Vector2 SFX_PITCH_RANGE = new Vector2(0.98f, 1.02f);

    [Tooltip("Cỡ pool AudioSource khởi tạo cho SFX.")]
    public int INITIAL_SFX_POOL = 16;
    [Tooltip("Trần mềm của pool. Nếu vượt, sẽ tái dùng source cũ không phát.")]
    public int MAX_SFX_POOL = 48;

    [Tooltip("Bật để log khi âm bị bỏ qua (do cooldown/limit/đầy kênh).")]
    public bool LOG_SKIPS = false;

    // ===== Nội bộ =====
    private readonly List<ActiveVoice> _active = new List<ActiveVoice>(64);
    private AudioSourcePool _pool;
    private Limiter _limiter;

    // Nhạc nền dùng 1 AudioSource riêng (đơn giản hoá)
    private AudioSource _musicSrc;

    private class ActiveVoice
    {
        public AudioSource src;
        public string key; // theo clip
        public float started;
    }

    // ===== Unity =====
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _pool = new AudioSourcePool(transform, INITIAL_SFX_POOL, MAX_SFX_POOL);
        _limiter = new Limiter();

        // Music source
        var go = new GameObject("MusicSource");
        go.transform.SetParent(transform, false);
        _musicSrc = go.AddComponent<AudioSource>();
        _musicSrc.loop = true;
        _musicSrc.playOnAwake = false;
        _musicSrc.spatialBlend = 0f; // 2D
        _musicSrc.outputAudioMixerGroup = musicGroup;
    }

    private void Update()
    {
        // Dọn các voice SFX đã kết thúc
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            var v = _active[i];
            if (!v.src || !v.src.isPlaying)
            {
                _limiter.OnEnd(v.key);
                _pool.Release(v.src);
                _active.RemoveAt(i);
            }
        }
    }

    // ===== API đơn giản =====
    /// <summary>
    /// Phát SFX 2D (đơn giản, fixed limits & random dB/pitch).
    /// </summary>
    public AudioSource PlaySFX(AudioClip clip)
    {
        return PlaySFXInternal(clip, null);
    }

    /// <summary>
    /// Phát SFX tại vị trí thế giới (nếu bạn dùng hiệu ứng vị trí). Vẫn 2D nếu bạn không đổi spatialBlend.
    /// </summary>
    public AudioSource PlaySFXAt(AudioClip clip, Vector3 worldPos)
    {
        return PlaySFXInternal(clip, worldPos);
    }

    /// <summary>
    /// Phát nhạc nền (mặc định loop). Nếu đang phát, sẽ đổi clip ngay (không crossfade cho đơn giản).
    /// </summary>
    public void PlayMusic(AudioClip musicClip, bool loop = true)
    {
        if (!musicClip) return;
        _musicSrc.Stop();
        _musicSrc.clip = musicClip;
        _musicSrc.loop = loop;
        _musicSrc.outputAudioMixerGroup = musicGroup;
        _musicSrc.volume = .35f; // dùng mixer để chỉnh tổng
        _musicSrc.Play();
    }

    public void StopMusic()
    {
        _musicSrc.Stop();
    }

    // ===== Core SFX =====
    private AudioSource PlaySFXInternal(AudioClip clip, Vector3? pos)
    {
        if (!clip) return null;

        // 1) Kiểm per‑sound cooldown & per‑sound simultaneous
        string key = clip.name;
        float now = Time.unscaledTime;
        if (!_limiter.TryRequest(key, PER_SOUND_COOLDOWN_MS, PER_SOUND_MAX_SIMUL, now))
        {
            if (LOG_SKIPS) Debug.Log($"[Audio] SKIP '{key}' — cooldown/simultaneous limit.");
            return null;
        }

        // 2) Kiểm capacity: master + SFX bus
        if (IsMasterFull())
        {
            if (LOG_SKIPS) Debug.Log($"[Audio] SKIP '{key}' — master voices full.");
            _limiter.Rollback(key);
            return null;
        }
        if (IsSfxBusFull())
        {
            if (LOG_SKIPS) Debug.Log($"[Audio] SKIP '{key}' — SFX bus full.");
            _limiter.Rollback(key);
            return null;
        }

        // 3) Lấy source từ pool
        var src = _pool.Get();
        SetupSfxSource(src);
        if (pos.HasValue) src.transform.position = pos.Value; else src.transform.localPosition = Vector3.zero;

        // 4) Random dB → linear & pitch
        float volDb = SFX_BASE_DB + Random.Range(SFX_JITTER_DB.x, SFX_JITTER_DB.y);
        src.volume = Mathf.Clamp01(DbToLinear(volDb));
        src.pitch  = Mathf.Clamp(Random.Range(SFX_PITCH_RANGE.x, SFX_PITCH_RANGE.y), 0.1f, 3f);

        // 5) Phát
        src.clip = clip;
        src.Play();

        // 6) Track
        _active.Add(new ActiveVoice { src = src, key = key, started = now });
        return src;
    }

    private void SetupSfxSource(AudioSource src)
    {
        src.outputAudioMixerGroup = sfxGroup;
        src.loop = false;
        src.playOnAwake = false;
        src.spatialBlend = 0f; // 2D mặc định; đổi nếu muốn hiệu ứng không gian
        src.dopplerLevel = 0f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 1f;
        src.maxDistance = 20f;
        src.bypassEffects = false;
        src.bypassListenerEffects = false;
        src.bypassReverbZones = false;
    }

    private bool IsMasterFull() => _active.Count >= Mathf.Max(1, MASTER_MAX_VOICES);

    private bool IsSfxBusFull()
    {
        if (SFX_MAX_VOICES <= 0) return false;
        int count = _active.Count; // vì chỉ track SFX ở đây, music là nguồn riêng
        return count >= SFX_MAX_VOICES;
    }

    public static float DbToLinear(float db) => Mathf.Pow(10f, db / 20f);

    // ===== Limiter nội bộ (rất đơn giản) =====
    private class Limiter
    {
        private class E { public int count; public float last; }
        private readonly Dictionary<string, E> map = new Dictionary<string, E>(128);

        public bool TryRequest(string key, int cooldownMs, int maxSimul, float now)
        {
            if (!map.TryGetValue(key, out var e)) { e = new E { count = 0, last = -999f }; map[key] = e; }

            // Cooldown
            float cd = cooldownMs > 0 ? cooldownMs / 1000f : 0f;
            if (cd > 0f && (now - e.last) < cd) return false;

            // Per-sound concurrent
            if (maxSimul > 0 && e.count >= maxSimul) return false;

            e.count++;
            e.last = now;
            return true;
        }

        public void Rollback(string key)
        {
            if (map.TryGetValue(key, out var e)) e.count = Mathf.Max(0, e.count - 1);
        }

        public void OnEnd(string key)
        {
            if (map.TryGetValue(key, out var e)) e.count = Mathf.Max(0, e.count - 1);
        }
    }
}

// =============================================
// AudioSourcePool — đơn giản & hiệu quả
// =============================================
public class AudioSourcePool
{
    private readonly Transform _parent;
    private readonly int _maxSize;
    private readonly List<AudioSource> _all = new List<AudioSource>(64);
    private readonly Stack<AudioSource> _free = new Stack<AudioSource>(64);

    public AudioSourcePool(Transform parent, int initial, int max)
    {
        _parent = parent;
        _maxSize = Mathf.Max(max, initial);
        for (int i = 0; i < initial; i++) _free.Push(Create());
    }

    public AudioSource Get()
    {
        if (_free.Count > 0)
        {
            var src = _free.Pop();
            src.gameObject.SetActive(true);
            return src;
        }
        if (_all.Count < _maxSize) return Create();

        // Reuse source không còn phát
        for (int i = 0; i < _all.Count; i++)
        {
            if (!_all[i].isPlaying)
            {
                var src = _all[i];
                src.gameObject.SetActive(true);
                return src;
            }
        }
        // Cuối cùng: vẫn tạo thêm (vượt trần mềm)
        return Create();
    }

    public void Release(AudioSource src)
    {
        if (!src) return;
        src.clip = null;
        src.gameObject.SetActive(false);
        _free.Push(src);
    }

    private AudioSource Create()
    {
        var go = new GameObject("SFXSource (pooled)");
        go.transform.SetParent(_parent, false);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        go.SetActive(false);
        _all.Add(src);
        return src;
    }
}
