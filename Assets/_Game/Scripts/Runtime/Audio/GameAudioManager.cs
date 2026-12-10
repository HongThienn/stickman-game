using System.Collections.Generic;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Quản lý âm thanh phản hồi gameplay (SFX) bằng AudioSource pool.
    /// Tự tổng hợp các hiệu ứng âm thanh gọn nhẹ bằng sóng thủ tục nếu chưa gán file WAV/OGG trong Inspector,
    /// giúp phản hồi đầy đủ mà không phụ thuộc asset ngoài.
    /// </summary>
    public class GameAudioManager : MonoBehaviour
    {
        private const string MutePrefKey = "StickmanRPG_AudioMuted";
        private const string MasterVolPrefKey = "StickmanRPG_MasterVol";
        private const string SfxVolPrefKey = "StickmanRPG_SfxVol";
        private const string MusicVolPrefKey = "StickmanRPG_MusicVol";
        private const int SampleRate = 22050;
        private const int PoolSize = 8;

        public static GameAudioManager Instance { get; private set; }

        [Header("Nhạc nền tùy chọn (Để trống nếu chưa có asset nhạc)")]
        public AudioClip BackgroundMusicOverride;

        [Header("Override Clips Tùy Chọn (Gán WAV/OGG nếu có)")]
        public AudioClip SwingLightOverride;
        public AudioClip SwingHeavyOverride;
        public AudioClip HitNormalOverride;
        public AudioClip HitCritOverride;
        public AudioClip ParryOverride;
        public AudioClip DodgeOverride;
        public AudioClip SkillOverride;
        public AudioClip PlayerHurtOverride;
        public AudioClip PickupOverride;
        public AudioClip LevelUpOverride;
        public AudioClip QuestCompleteOverride;
        public AudioClip UiClickOverride;
        public AudioClip UiDeniedOverride;
        public AudioClip PortalOverride;
        public AudioClip BossRoarOverride;
        public AudioClip VictoryOverride;
        public AudioClip DefeatOverride;

        public bool IsMuted { get; private set; }
        public float MasterVolume { get; private set; } = 0.75f;
        public float SfxVolume { get; private set; } = 0.85f;
        public float MusicVolume { get; private set; } = 0.60f;
        public bool HasMusicClip => BackgroundMusicOverride != null;

        private readonly List<AudioSource> _sources = new List<AudioSource>();
        private AudioSource _musicSource;
        private int _nextSourceIndex;

        private AudioClip _swingLight, _swingHeavy, _hitNormal, _hitCrit, _parry, _dodge;
        private AudioClip _skill, _playerHurt, _pickup, _levelUp, _questComplete;
        private AudioClip _uiClick, _uiDenied, _portal, _bossRoar, _victory, _defeat;

        public static GameAudioManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            Instance = FindFirstObjectByType<GameAudioManager>();
            if (Instance != null)
            {
                if (Application.isPlaying) DontDestroyOnLoad(Instance.gameObject);
                return Instance;
            }

            var go = new GameObject("GameAudioManager");
            Instance = go.AddComponent<GameAudioManager>();
            if (Application.isPlaying) DontDestroyOnLoad(go);
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);

            IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolPrefKey, 0.75f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolPrefKey, 0.85f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolPrefKey, 0.60f));
            BuildSourcePool();
            BuildProceduralClips();
            SyncMusicSource();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void BuildSourcePool()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.ignoreListenerPause = true;
                _sources.Add(src);
            }

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.ignoreListenerPause = true;
        }

        private void BuildProceduralClips()
        {
            _swingLight = CreateSweepClip("SFX_SwingLight", 0.13f, 520f, 190f, 0.35f, 0.35f);
            _swingHeavy = CreateSweepClip("SFX_SwingHeavy", 0.22f, 340f, 95f, 0.48f, 0.40f);
            _hitNormal = CreateSweepClip("SFX_HitNormal", 0.10f, 240f, 75f, 0.55f, 0.45f);
            _hitCrit = CreateSweepClip("SFX_HitCrit", 0.17f, 680f, 140f, 0.65f, 0.35f);
            _parry = CreateArpeggioClip("SFX_Parry", new[] { 987.8f, 1318.5f, 1760f }, 0.055f, 0.55f);
            _dodge = CreateSweepClip("SFX_Dodge", 0.16f, 360f, 740f, 0.30f, 0.45f);
            _skill = CreateSweepClip("SFX_Skill", 0.28f, 320f, 880f, 0.45f, 0.25f);
            _playerHurt = CreateSweepClip("SFX_Hurt", 0.18f, 180f, 68f, 0.55f, 0.30f);
            _pickup = CreateArpeggioClip("SFX_Pickup", new[] { 659.3f, 880f }, 0.06f, 0.40f);
            _levelUp = CreateArpeggioClip("SFX_LevelUp", new[] { 523.3f, 659.3f, 784.0f, 1046.5f }, 0.09f, 0.48f);
            _questComplete = CreateArpeggioClip("SFX_QuestDone", new[] { 587.3f, 740.0f, 880f, 1174.7f }, 0.08f, 0.46f);
            _uiClick = CreateSweepClip("SFX_UiClick", 0.045f, 720f, 920f, 0.25f, 0.0f);
            _uiDenied = CreateSweepClip("SFX_UiDenied", 0.11f, 220f, 150f, 0.32f, 0.05f);
            _portal = CreateSweepClip("SFX_Portal", 0.36f, 240f, 620f, 0.42f, 0.15f);
            _bossRoar = CreateSweepClip("SFX_BossRoar", 0.52f, 145f, 58f, 0.65f, 0.35f);
            _victory = CreateArpeggioClip("SFX_Victory", new[] { 523.3f, 659.3f, 784.0f, 1046.5f, 1318.5f }, 0.11f, 0.52f);
            _defeat = CreateArpeggioClip("SFX_Defeat", new[] { 392.0f, 329.6f, 261.6f, 196.0f }, 0.14f, 0.45f);
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(MutePrefKey, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            SyncMusicSource();
            if (!IsMuted) PlayUiClick();
        }

        public void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterVolPrefKey, MasterVolume);
            PlayerPrefs.Save();
            SyncMusicSource();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxVolPrefKey, SfxVolume);
            PlayerPrefs.Save();
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicVolPrefKey, MusicVolume);
            PlayerPrefs.Save();
            SyncMusicSource();
        }

        private void SyncMusicSource()
        {
            if (_musicSource == null) return;
            _musicSource.mute = IsMuted;
            _musicSource.volume = Mathf.Clamp01(MasterVolume * MusicVolume);
            if (BackgroundMusicOverride != null)
            {
                if (_musicSource.clip != BackgroundMusicOverride)
                {
                    _musicSource.clip = BackgroundMusicOverride;
                    _musicSource.Play();
                }
            }
        }

        public void PlaySwing(bool heavy) => PlayClip(heavy ? (SwingHeavyOverride ?? _swingHeavy) : (SwingLightOverride ?? _swingLight), heavy ? 0.85f : 0.7f, Random.Range(0.95f, 1.06f));
        public void PlayHit(bool crit) => PlayClip(crit ? (HitCritOverride ?? _hitCrit) : (HitNormalOverride ?? _hitNormal), crit ? 0.95f : 0.8f, Random.Range(0.94f, 1.08f));
        public void PlayParry() => PlayClip(ParryOverride ?? _parry, 1.0f, 1.0f);
        public void PlayDodge() => PlayClip(DodgeOverride ?? _dodge, 0.75f, Random.Range(0.96f, 1.05f));
        public void PlaySkill(ElementType element)
        {
            float pitch = element switch
            {
                ElementType.Phong => 1.18f,
                ElementType.Quang => 1.12f,
                ElementType.Am => 0.78f,
                ElementType.Tho => 0.74f,
                _ => 1.0f
            };
            PlayClip(SkillOverride ?? _skill, 0.9f, pitch);
        }
        public void PlayPlayerHurt() => PlayClip(PlayerHurtOverride ?? _playerHurt, 0.9f, 1.0f);
        public void PlayPickup() => PlayClip(PickupOverride ?? _pickup, 0.75f, Random.Range(0.97f, 1.05f));
        public void PlayLevelUp() => PlayClip(LevelUpOverride ?? _levelUp, 0.95f, 1.0f);
        public void PlayQuestComplete() => PlayClip(QuestCompleteOverride ?? _questComplete, 0.92f, 1.0f);
        public void PlayUiClick() => PlayClip(UiClickOverride ?? _uiClick, 0.55f, 1.0f);
        public void PlayUiDenied() => PlayClip(UiDeniedOverride ?? _uiDenied, 0.65f, 1.0f);
        public void PlayPortal() => PlayClip(PortalOverride ?? _portal, 0.85f, 1.0f);
        public void PlayBossRoar() => PlayClip(BossRoarOverride ?? _bossRoar, 1.0f, 1.0f);
        public void PlayVictory() => PlayClip(VictoryOverride ?? _victory, 1.0f, 1.0f);
        public void PlayDefeat() => PlayClip(DefeatOverride ?? _defeat, 0.9f, 1.0f);

        private void PlayClip(AudioClip clip, float volumeScale, float pitch)
        {
            if (IsMuted || clip == null || _sources.Count == 0) return;
            var src = _sources[_nextSourceIndex];
            _nextSourceIndex = (_nextSourceIndex + 1) % _sources.Count;
            src.pitch = pitch;
            src.volume = Mathf.Clamp01(MasterVolume * SfxVolume * volumeScale);
            src.PlayOneShot(clip);
        }

        private static AudioClip CreateSweepClip(string clipName, float duration, float fStart, float fEnd, float amp, float noiseMix)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[len];
            float phase = 0f;
            var rng = new System.Random(clipName.GetHashCode());

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float tone = Mathf.Sin(phase);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float env = Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.4f);

                data[i] = Mathf.Clamp((tone * (1f - noiseMix) + noise * noiseMix) * env * amp, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create(clipName, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string clipName, float[] notesHz, float noteLenSec, float amp)
        {
            int perNote = Mathf.Max(64, Mathf.RoundToInt(SampleRate * noteLenSec));
            int total = perNote * notesHz.Length;
            var data = new float[total];

            for (int n = 0; n < notesHz.Length; n++)
            {
                float freq = notesHz[n];
                float phase = 0f;
                for (int i = 0; i < perNote; i++)
                {
                    float t = (float)i / perNote;
                    phase += 2f * Mathf.PI * freq / SampleRate;
                    float wave = Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2f) * 0.3f;
                    float env = Mathf.Sin(Mathf.Min(1f, t * 10f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.1f);
                    data[n * perNote + i] = Mathf.Clamp(wave * env * amp, -0.95f, 0.95f);
                }
            }

            var clip = AudioClip.Create(clipName, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
